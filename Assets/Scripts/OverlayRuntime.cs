using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class OverlayRuntime : MonoBehaviour
{
    private WindowsOverlay overlay;
    private Canvas controlsCanvas;
    private Text statusText;
    private bool hotkeyWasDown;

    private void Awake()
    {
        EnsureSceneBuilt();

        if (Application.isPlaying)
        {
            StartOverlayRuntime();
        }
    }

    private void OnEnable()
    {
        EnsureSceneBuilt();

        if (Application.isPlaying && overlay == null)
        {
            StartOverlayRuntime();
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || overlay == null)
        {
            return;
        }

        bool hotkeyDown = overlay.IsHotkeyPressed();
        if (hotkeyDown && !hotkeyWasDown)
        {
            SetSetupMode();
        }

        hotkeyWasDown = hotkeyDown;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void StartOverlayRuntime()
    {
        EnsureSceneBuilt();

        overlay = GetComponent<WindowsOverlay>();
        if (overlay == null)
        {
            overlay = gameObject.AddComponent<WindowsOverlay>();
        }

        overlay.Initialize();
        SetSetupMode();
    }

    private void EnsureSceneBuilt()
    {
        CreateCamera();
        CreateEventSystem();
        CreateAnimalLayer();
        CreateControls();
        WireStartButton();
    }

    private void CreateCamera()
    {
        if (GameObject.Find("Transparent Overlay Camera") != null)
        {
            return;
        }

        var cameraObject = new GameObject("Transparent Overlay Camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.depth = -10;

        if (Application.isPlaying)
        {
            Object.DontDestroyOnLoad(cameraObject);
        }
    }

    private void CreateEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        var eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();

        if (Application.isPlaying)
        {
            Object.DontDestroyOnLoad(eventSystem);
        }
    }

    private void CreateAnimalLayer()
    {
        var canvas = CreateCanvas("Animal Layer", 0);
        if (canvas.transform.Find("Test Cat") != null)
        {
            return;
        }

        var animal = new GameObject("Test Cat");
        animal.transform.SetParent(canvas.transform, false);

        var image = animal.AddComponent<Image>();
        image.sprite = CreateAnimalSprite();
        image.raycastTarget = false;

        var rect = animal.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(128f, 84f);
        rect.anchoredPosition = new Vector2(-420f, 34f);

        animal.AddComponent<AnimalWalker>().Configure(155f, 34f);
    }

    private void CreateControls()
    {
        controlsCanvas = CreateCanvas("Overlay Controls", 10);
        if (controlsCanvas.transform.Find("Panel") != null)
        {
            statusText = FindStatusText();
            return;
        }

        var panel = new GameObject("Panel");
        panel.transform.SetParent(controlsCanvas.transform, false);
        var panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.05f, 0.07f, 0.09f, 0.88f);

        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(460f, 190f);

        var title = CreateText(panel.transform, "Title", "Animal Overlay Test", 26, FontStyle.Bold);
        var titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(24f, -64f);
        titleRect.offsetMax = new Vector2(-24f, -18f);

        statusText = CreateText(panel.transform, "Status", "Press the button: the window becomes transparent, stays above other windows, and mouse clicks pass through it.", 16, FontStyle.Normal);
        var statusRect = statusText.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0f, 1f);
        statusRect.anchorMax = new Vector2(1f, 1f);
        statusRect.pivot = new Vector2(0.5f, 1f);
        statusRect.offsetMin = new Vector2(24f, -118f);
        statusRect.offsetMax = new Vector2(-24f, -70f);

        CreateButton(panel.transform, "StartButton", "Start overlay", new Vector2(0f, -54f), EnterWorkMode);
    }

    private Canvas CreateCanvas(string name, int sortingOrder)
    {
        var existing = GameObject.Find(name);
        if (existing != null && existing.TryGetComponent(out Canvas existingCanvas))
        {
            return existingCanvas;
        }

        var canvasObject = new GameObject(name);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        if (Application.isPlaying)
        {
            Object.DontDestroyOnLoad(canvasObject);
        }

        return canvas;
    }

    private Text CreateText(Transform parent, string name, string value, int size, FontStyle style)
    {
        var textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        var text = textObject.AddComponent<Text>();
        text.text = value;
        text.font = GetBuiltInFont();
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private Font GetBuiltInFont()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            return font;
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private void CreateButton(Transform parent, string name, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick)
    {
        var buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);

        var image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.12f, 0.58f, 0.42f, 1f);

        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(240f, 46f);
        rect.anchoredPosition = anchoredPosition;

        var text = CreateText(buttonObject.transform, "Label", label, 18, FontStyle.Bold);
        var textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private void WireStartButton()
    {
        var startButtonObject = GameObject.Find("StartButton");
        if (startButtonObject == null || !startButtonObject.TryGetComponent(out Button button))
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(EnterWorkMode);
    }

    private Text FindStatusText()
    {
        var statusObject = GameObject.Find("Status");
        return statusObject != null ? statusObject.GetComponent<Text>() : null;
    }

    private Sprite CreateAnimalSprite()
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

        FillEllipse(texture, 58, 36, 42, 25, fur);
        FillEllipse(texture, 34, 52, 23, 22, fur);
        FillTriangle(texture, new Vector2Int(18, 66), new Vector2Int(28, 82), new Vector2Int(38, 66), furDark);
        FillTriangle(texture, new Vector2Int(34, 68), new Vector2Int(48, 82), new Vector2Int(52, 62), furDark);
        FillEllipse(texture, 101, 47, 16, 10, furDark);
        FillEllipse(texture, 109, 54, 20, 8, furDark);
        FillEllipse(texture, 32, 44, 9, 7, white);
        FillEllipse(texture, 43, 44, 9, 7, white);
        FillEllipse(texture, 32, 44, 3, 4, eye);
        FillEllipse(texture, 43, 44, 3, 4, eye);
        FillEllipse(texture, 38, 36, 5, 3, furDark);
        FillRect(texture, 35, 9, 9, 19, furDark);
        FillRect(texture, 73, 9, 9, 19, furDark);
        FillEllipse(texture, 38, 7, 11, 5, furDark);
        FillEllipse(texture, 76, 7, 11, 5, furDark);

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f);
    }

    private void EnterWorkMode()
    {
        if (controlsCanvas != null)
        {
            controlsCanvas.enabled = false;
        }

        if (overlay != null)
        {
            overlay.SetTopMost(true);
            overlay.SetClickThrough(true);
        }
    }

    private void SetSetupMode()
    {
        if (controlsCanvas != null)
        {
            controlsCanvas.enabled = true;
        }

        overlay.SetTopMost(true);
        overlay.SetClickThrough(false);

        if (statusText != null)
        {
            statusText.text = "Test mode: the button enables click-through. Press Ctrl + Alt + O to show this panel again. Press Esc to quit.";
        }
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
