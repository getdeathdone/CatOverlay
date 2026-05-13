using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class AnimalWalker : MonoBehaviour
{
    [SerializeField] private float speed = 130f;
    [SerializeField] private float groundPadding = 32f;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private float direction = 1f;
    private float bobTime;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = rectTransform.parent as RectTransform;
    }

    private void Update()
    {
        if (parentRect == null)
        {
            return;
        }

        bobTime += Time.unscaledDeltaTime * 7f;
        var position = rectTransform.anchoredPosition;
        position.x += direction * speed * Time.unscaledDeltaTime;
        position.y = groundPadding + Mathf.Sin(bobTime) * 6f;

        float halfParent = parentRect.rect.width * 0.5f;
        float halfWidth = rectTransform.rect.width * 0.5f;

        if (position.x > halfParent + halfWidth)
        {
            direction = -1f;
            position.x = halfParent + halfWidth;
        }
        else if (position.x < -halfParent - halfWidth)
        {
            direction = 1f;
            position.x = -halfParent - halfWidth;
        }

        rectTransform.localScale = new Vector3(-direction, 1f, 1f);
        rectTransform.anchoredPosition = position;
    }

    public void Configure(float pixelsPerSecond, float bottomPadding)
    {
        speed = pixelsPerSecond;
        groundPadding = bottomPadding;
    }

    public void SetBottomPadding(float bottomPadding)
    {
        groundPadding = bottomPadding;
    }
}
