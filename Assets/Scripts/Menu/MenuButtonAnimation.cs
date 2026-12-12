
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class MenuButtonAnimation : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Animation Settings")]
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float clickScale = 0.95f;
    [SerializeField] private float animationSpeed = 12f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Coroutine animationRoutine;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;

        Image buttonImage = GetComponent<Image>();

        if (buttonImage != null)
        {
            buttonImage.alphaHitTestMinimumThreshold = 0.1f;
        }
    }
    private void Update()
    {
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * animationSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = originalScale * clickScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = originalScale * hoverScale;
    }
}
