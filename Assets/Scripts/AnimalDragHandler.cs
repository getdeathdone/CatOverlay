using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public sealed class AnimalDragHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private RectTransform rectTransform;
    private RectTransform parentRect;
    private AnimalWalker walker;
    private AnimalSpriteAnimator animator;
    private Vector2 pointerOffset;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = rectTransform.parent as RectTransform;
        walker = GetComponent<AnimalWalker>();
        animator = GetComponent<AnimalSpriteAnimator>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (parentRect == null)
        {
            return;
        }

        if (walker != null)
        {
            walker.enabled = false;
        }

        if (animator != null)
        {
            animator.SetDragging(true);
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            eventData.position,
            eventData.pressEventCamera,
            out var localPointerPosition);

        pointerOffset = rectTransform.anchoredPosition - localPointerPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (parentRect == null)
        {
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect,
            eventData.position,
            eventData.pressEventCamera,
            out var localPointerPosition);

        rectTransform.anchoredPosition = ClampToParent(localPointerPosition + pointerOffset);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (walker != null)
        {
            walker.SetBottomPadding(rectTransform.anchoredPosition.y);
            walker.enabled = true;
        }

        if (animator != null)
        {
            animator.SetDragging(false);
        }
    }

    private Vector2 ClampToParent(Vector2 position)
    {
        float halfParentWidth = parentRect.rect.width * 0.5f;
        float halfParentHeight = parentRect.rect.height * 0.5f;
        float halfWidth = rectTransform.rect.width * 0.5f;
        float height = rectTransform.rect.height;

        position.x = Mathf.Clamp(position.x, -halfParentWidth + halfWidth, halfParentWidth - halfWidth);
        position.y = Mathf.Clamp(position.y, 0f, halfParentHeight * 2f - height);
        return position;
    }
}
