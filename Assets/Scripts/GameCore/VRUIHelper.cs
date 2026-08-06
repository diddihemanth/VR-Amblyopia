using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class VRUIHelper
{
    const float DefaultCanvasWidth = 800f;
    const float DefaultCanvasHeight = 600f;
    const float WorldScale = 0.002f;

    public static Font GetDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
        Debug.Log("[UI] Added missing EventSystem to the scene.");
    }

    public static Canvas CreateWorldCanvas(string name, float distance = 2f, Vector2? panelSize = null)
    {
        EnsureEventSystem();

        Vector2 size = panelSize ?? new Vector2(DefaultCanvasWidth, DefaultCanvasHeight);

        GameObject canvasObj = new GameObject(name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        // No CanvasScaler needed for World Space Canvas to avoid font scaling bugs

        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform rect = canvasObj.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * WorldScale;

        Transform anchor = GetUIAnchor();
        canvasObj.transform.SetParent(anchor, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0f, distance);
        canvasObj.transform.localRotation = Quaternion.identity;

        canvasObj.AddComponent<VRUICanvasFollow>();
        return canvas;
    }

    static Transform GetUIAnchor()
    {
        Camera cam = Camera.main;
        if (cam != null)
            return cam.transform;

        GameObject fallback = new GameObject("UIAnchor");
        return fallback.transform;
    }

    public static GameObject CreatePanel(Transform parent, Vector2 size, Color? color = null)
    {
        GameObject panelObj = new GameObject("Panel");
        panelObj.transform.SetParent(parent, false);

        RectTransform panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = size;

        Image img = panelObj.AddComponent<Image>();
        img.color = color ?? new Color(0.08f, 0.09f, 0.16f, 0.95f);
        return panelObj;
    }

    public static Text CreateText(Transform parent, string text, int fontSize, Vector2 pos, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent, false);

        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Text label = textObj.AddComponent<Text>();
        label.font = GetDefaultFont();
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.color = Color.white;
        label.alignment = alignment;
        label.text = text;
        return label;
    }

    public static InputField CreateInputField(Transform parent, string name, Vector2 pos, Vector2 size, string placeholderText)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = new Color(0.15f, 0.16f, 0.22f, 1f);

        InputField inputField = obj.AddComponent<InputField>();
        inputField.targetGraphic = img;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(obj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 5);
        textRect.offsetMax = new Vector2(-10, -5);

        Text text = textObj.AddComponent<Text>();
        text.font = GetDefaultFont();
        text.fontSize = 22;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;
        inputField.textComponent = text;

        GameObject placeholderObj = new GameObject("Placeholder");
        placeholderObj.transform.SetParent(obj.transform, false);
        RectTransform placeholderRect = placeholderObj.AddComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(10, 5);
        placeholderRect.offsetMax = new Vector2(-10, -5);

        Text placeholder = placeholderObj.AddComponent<Text>();
        placeholder.font = text.font;
        placeholder.fontSize = 22;
        placeholder.color = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        placeholder.alignment = TextAnchor.MiddleLeft;
        placeholder.text = placeholderText;
        inputField.placeholder = placeholder;

        return inputField;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, out Image buttonImage)
    {
        GameObject btnObj = new GameObject(label.Replace(" ", "") + "Button");
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        buttonImage = btnObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.2f, 0.25f, 1f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        Text btnText = CreateText(btnObj.transform, label, 20, Vector2.zero, size, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform btnTextRect = btnText.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = Vector2.zero;

        return btn;
    }
}

public class VRUICanvasFollow : MonoBehaviour
{
    public float distance = 2f;
    public float verticalOffset = 0f;

    Transform cam;

    void LateUpdate()
    {
        if (cam == null)
        {
            Camera main = Camera.main;
            if (main != null)
                cam = main.transform;
            if (cam == null)
                return;
        }

        if (transform.parent != cam)
            transform.SetParent(cam, false);

        transform.localPosition = new Vector3(0f, verticalOffset, distance);
        transform.localRotation = Quaternion.identity;
    }
}
