using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class AnimalSpriteAnimator : MonoBehaviour
{
    [SerializeField] private float framesPerSecond = 10f;

    private Image image;
    private Sprite[] walkFrames;
    private Sprite dragFrame;
    private float timer;
    private int frameIndex;
    private bool dragging;

    private void Awake()
    {
        image = GetComponent<Image>();
        CreateFrames();
    }

    private void OnEnable()
    {
        if (image == null)
        {
            image = GetComponent<Image>();
        }

        if (walkFrames == null || walkFrames.Length == 0)
        {
            CreateFrames();
        }
    }

    private void Update()
    {
        if (dragging || walkFrames == null || walkFrames.Length == 0)
        {
            return;
        }

        timer += Time.unscaledDeltaTime;
        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        if (timer < frameDuration)
        {
            return;
        }

        timer -= frameDuration;
        frameIndex = (frameIndex + 1) % walkFrames.Length;
        image.sprite = walkFrames[frameIndex];
    }

    public void SetDragging(bool isDragging)
    {
        dragging = isDragging;
        image.sprite = dragging ? dragFrame : walkFrames[frameIndex];
    }

    private void CreateFrames()
    {
        walkFrames = new[]
        {
            CreateAnimalSprite(0, 0, -2, 3),
            CreateAnimalSprite(1, 3, 1, 0),
            CreateAnimalSprite(2, 5, 3, -2),
            CreateAnimalSprite(3, 2, 0, -4),
            CreateAnimalSprite(4, -2, -3, -1),
            CreateAnimalSprite(5, -4, -1, 2),
            CreateAnimalSprite(6, -2, 2, 4),
            CreateAnimalSprite(7, 1, 4, 1)
        };
        dragFrame = CreateAnimalSprite(8, 0, 0, 5);
        image.sprite = walkFrames[0];
    }

    private Sprite CreateAnimalSprite(int frame, int legSwingA, int legSwingB, int tailLift)
    {
        const int width = 128;
        const int height = 84;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        var clear = new Color32(0, 0, 0, 0);
        var fur = new Color32(245, 174, 73, 255);
        var furDark = new Color32(184, 105, 45, 255);
        var white = new Color32(255, 245, 222, 255);
        var eye = new Color32(33, 34, 38, 255);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }

        FillEllipse(texture, 58, 36 + Mathf.RoundToInt(Mathf.Sin(frame * 0.8f) * 1.5f), 42, 25, fur);
        FillEllipse(texture, 34, 52, 23, 22, fur);
        FillTriangle(texture, new Vector2Int(18, 66), new Vector2Int(28, 82), new Vector2Int(38, 66), furDark);
        FillTriangle(texture, new Vector2Int(34, 68), new Vector2Int(48, 82), new Vector2Int(52, 62), furDark);
        FillEllipse(texture, 110, 47 + tailLift, 16, 10, furDark);
        FillEllipse(texture, 101, 54 + tailLift, 20, 8, furDark);
        FillEllipse(texture, 32, 44, 9, 7, white);
        FillEllipse(texture, 43, 44, 9, 7, white);
        FillEllipse(texture, 32, 44, 3, 4, eye);
        FillEllipse(texture, 43, 44, 3, 4, eye);
        FillEllipse(texture, 38, 36, 5, 3, furDark);

        FillRect(texture, 35 + legSwingA, 9, 9, 19, furDark);
        FillRect(texture, 73 + legSwingB, 9, 9, 19, furDark);
        FillEllipse(texture, 38 + legSwingA, 7, 11, 5, furDark);
        FillEllipse(texture, 76 + legSwingB, 7, 11, 5, furDark);

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f);
    }

    private static void FillRect(Texture2D texture, int startX, int startY, int width, int height, Color32 color)
    {
        for (int y = startY; y < startY + height; y++)
        {
            for (int x = startX; x < startX + width; x++)
            {
                if (x >= 0 && x < texture.width && y >= 0 && y < texture.height)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }
    }

    private static void FillEllipse(Texture2D texture, int centerX, int centerY, int radiusX, int radiusY, Color32 color)
    {
        for (int y = centerY - radiusY; y <= centerY + radiusY; y++)
        {
            for (int x = centerX - radiusX; x <= centerX + radiusX; x++)
            {
                float normalizedX = (x - centerX) / (float)radiusX;
                float normalizedY = (y - centerY) / (float)radiusY;
                if (normalizedX * normalizedX + normalizedY * normalizedY <= 1f && x >= 0 && x < texture.width && y >= 0 && y < texture.height)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }
    }

    private static void FillTriangle(Texture2D texture, Vector2Int a, Vector2Int b, Vector2Int c, Color32 color)
    {
        int minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
        int maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
        int minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
        int maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var p = new Vector2Int(x, y);
                if (PointInTriangle(p, a, b, c) && x >= 0 && x < texture.width && y >= 0 && y < texture.height)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }
    }

    private static bool PointInTriangle(Vector2Int p, Vector2Int a, Vector2Int b, Vector2Int c)
    {
        float area = Edge(a, b, c);
        if (Mathf.Approximately(area, 0f))
        {
            return false;
        }

        float s = Edge(a, b, p) / area;
        float t = Edge(b, c, p) / area;
        float u = Edge(c, a, p) / area;
        return s >= 0f && t >= 0f && u >= 0f;
    }

    private static float Edge(Vector2Int a, Vector2Int b, Vector2Int c)
    {
        return (c.x - a.x) * (b.y - a.y) - (c.y - a.y) * (b.x - a.x);
    }
}
