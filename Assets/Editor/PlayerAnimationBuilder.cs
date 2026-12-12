// PUT THIS FILE IN:  Assets/Editor/PlayerAnimationBuilder.cs   (the folder must be named exactly "Editor")

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// One-click builder for THREE separate sprite strips.
///
/// How to use:
///   1. Name your PNGs so the file name contains "idle", "walk" and "jump"
///      (e.g. Player_Idle.png, Player_Walk.png, Player_Jump.png). Upper/lower case doesn't matter.
///   2. Slice each one in the Sprite Editor (Grid By Cell Size 512 x 512).
///   3. Select all three PNGs together in the Project window (Ctrl/Shift + click).
///   4. Tools > 2D Platformer > Build Player Animations From Selected Strips
///
/// Expected frames (each strip is one row, left to right):
///   Idle: 4 frames
///   Walk: 8 frames
///   Jump: 8 frames (anticipation, takeoff, rise, apex, early fall, fall, land squash, recovery)
/// </summary>
public static class PlayerAnimationBuilder
{
    private const string OutputFolder = "Assets/Animations/Player";

    [MenuItem("Tools/2D Platformer/Build Player Animations From Selected Strips")]
    public static void Build()
    {
        // ---- 1. Find the three textures among the selected assets ----
        List<Texture2D> textures = Selection.objects
            .Select(o => o is Sprite sp ? sp.texture : o as Texture2D)
            .Where(t => t != null)
            .Distinct()
            .ToList();

        Texture2D idleTex = FindByName(textures, "idle");
        Texture2D walkTex = FindByName(textures, "walk");
        Texture2D jumpTex = FindByName(textures, "jump");

        if (idleTex == null || walkTex == null || jumpTex == null)
        {
            Debug.LogError("Select all three PNGs together in the Project window, and make sure their file names contain " +
                           "'idle', 'walk' and 'jump'. Found: " +
                           (textures.Count == 0 ? "nothing selected" : string.Join(", ", textures.Select(t => t.name))));
            return;
        }

        List<Sprite> idle = LoadStrip(idleTex);
        List<Sprite> walk = LoadStrip(walkTex);
        List<Sprite> jump = LoadStrip(jumpTex);

        if (idle.Count != 4 || walk.Count != 8 || jump.Count != 8)
        {
            Debug.LogError("Expected Idle = 4, Walk = 8, Jump = 8 sprites, but found Idle = " + idle.Count +
                           ", Walk = " + walk.Count + ", Jump = " + jump.Count + ". " +
                           "Check the slicing (Grid By Cell Size 512 x 512, Keep Empty Rects OFF) and press Apply in the Sprite Editor.");
            return;
        }

        Directory.CreateDirectory(OutputFolder);
        AssetDatabase.Refresh();

        // ---- 2. Make the clips ----
        AnimationClip idleClip = MakeClip("Player_Idle", idle, 6f, true);
        AnimationClip walkClip = MakeClip("Player_Walk", walk, 12f, true);
        AnimationClip takeoffClip = MakeClip("Player_Takeoff", jump.GetRange(1, 1), 12f, false);
        AnimationClip riseClip = MakeClip("Player_Rise", jump.GetRange(2, 1), 12f, true);
        AnimationClip apexClip = MakeClip("Player_Apex", jump.GetRange(3, 1), 12f, true);
        AnimationClip fallClip = MakeClip("Player_Fall", jump.GetRange(4, 2), 8f, true);
        AnimationClip landClip = MakeClip("Player_Land", jump.GetRange(6, 2), 16f, false);

        // ---- 3. Make the Animator Controller ----
        string controllerPath = OutputFolder + "/PlayerAnimator.controller";
        AssetDatabase.DeleteAsset(controllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AnimSpeed",
            type = AnimatorControllerParameterType.Float,
            defaultFloat = 1f
        });

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleS = AddState(sm, "Idle", idleClip, 300, 0);   // first state = default state
        AnimatorState walkS = AddState(sm, "Walk", walkClip, 300, 100);
        AnimatorState takeoffS = AddState(sm, "Takeoff", takeoffClip, 600, 0);
        AnimatorState riseS = AddState(sm, "Rise", riseClip, 600, 100);
        AnimatorState apexS = AddState(sm, "Apex", apexClip, 600, 200);
        AnimatorState fallS = AddState(sm, "Fall", fallClip, 600, 300);
        AnimatorState landS = AddState(sm, "Land", landClip, 300, 300);

        // Walk animation speed follows the real movement speed (acceleration / deceleration look).
        walkS.speedParameterActive = true;
        walkS.speedParameter = "AnimSpeed";

        // Idle <-> Walk
        Link(idleS, walkS).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        Link(walkS, idleS).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // Walking / standing off a ledge -> Fall
        AnimatorStateTransition idleFall = Link(idleS, fallS);
        idleFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        idleFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

        AnimatorStateTransition walkFall = Link(walkS, fallS);
        walkFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        walkFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

        // Jump pressed (from ANY state) -> Takeoff
        AnimatorStateTransition anyToTakeoff = sm.AddAnyStateTransition(takeoffS);
        anyToTakeoff.hasExitTime = false;
        anyToTakeoff.hasFixedDuration = true;
        anyToTakeoff.duration = 0f;
        anyToTakeoff.canTransitionToSelf = false;
        anyToTakeoff.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        // Takeoff -> Rise (after the takeoff frame has shown once)
        Link(takeoffS, riseS, 1f);

        // Rise -> Apex -> Fall (driven by vertical speed)
        Link(riseS, apexS).AddCondition(AnimatorConditionMode.Less, 2f, "VelocityY");
        Link(apexS, fallS).AddCondition(AnimatorConditionMode.Less, -2f, "VelocityY");
        Link(apexS, riseS).AddCondition(AnimatorConditionMode.Greater, 2f, "VelocityY");

        // Touching the ground -> Land
        AnimatorStateTransition riseLand = Link(riseS, landS);
        riseLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        riseLand.AddCondition(AnimatorConditionMode.Less, 0.1f, "VelocityY");
        Link(apexS, landS).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        Link(fallS, landS).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        // Land -> Walk (halfway through the squash, if moving) / Land -> Idle (when finished)
        Link(landS, walkS, 0.5f).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        Link(landS, idleS, 1f);

        // Land -> Fall (walked off a ledge during the landing squash)
        AnimatorStateTransition landFall = Link(landS, fallS);
        landFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        landFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = controller;
        EditorGUIUtility.PingObject(controller);
        Debug.Log("Player animations built in " + OutputFolder + ". Now assign PlayerAnimator to the Animator on your 'Visual' object.");
    }

    // ------------------------------------------------------------------------------------

    private static Texture2D FindByName(List<Texture2D> textures, string keyword)
    {
        return textures.FirstOrDefault(t => t.name.ToLowerInvariant().Contains(keyword));
    }

    /// <summary>All sprites sliced from one strip texture, ordered left to right.</summary>
    private static List<Sprite> LoadStrip(Texture2D texture)
    {
        string path = AssetDatabase.GetAssetPath(texture);
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(s => s.rect.x)
            .ToList();
    }

    private static AnimationClip MakeClip(string name, List<Sprite> frames, float fps, bool loop)
    {
        AnimationClip clip = new AnimationClip { frameRate = fps, name = name };

        // Key the 'Sprite' property of the SpriteRenderer on the same object as the Animator.
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

        // One keyframe per sprite, plus one extra at the end so the LAST frame is shown for a full frame duration.
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Count + 1];
        for (int i = 0; i < frames.Count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        }
        keys[frames.Count] = new ObjectReferenceKeyframe
        {
            time = frames.Count / fps,
            value = frames[frames.Count - 1]
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = OutputFolder + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion motion, float x, float y)
    {
        AnimatorState state = sm.AddState(name, new Vector3(x, y, 0f));
        state.motion = motion;
        return state;
    }

    /// <summary>Creates a transition with no blending (sprites can't blend). Pass an exitTime to wait for the clip to play.</summary>
    private static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float? exitTime = null)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = exitTime.HasValue;
        if (exitTime.HasValue) t.exitTime = exitTime.Value;
        t.hasFixedDuration = true;
        t.duration = 0f;
        return t;
    }
}