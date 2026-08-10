using UnityEngine;
using UnityEngine.UI;
using System;

public class DoctorSetupUI : MonoBehaviour
{
    private Action<PatientSignInResult> onComplete;
    
    // VR UI
    private PatientSignInUI vrUI;
    
    // PC UI
    private GameObject pcCanvasRoot;
    private InputField pcIdInput;
    private InputField pcNameInput;
    private InputField pcAgeInput;

    public static void Launch(string defaultId, string defaultName, int defaultAge, Action<PatientSignInResult> callback)
    {
        GameObject go = new GameObject("DoctorSetupManager");
        var manager = go.AddComponent<DoctorSetupUI>();
        manager.onComplete = callback;
        manager.BuildDualInterface(defaultId, defaultName, defaultAge);
    }

    void BuildDualInterface(string id, string name, int age)
    {
        // We no longer build the VR interface, as the user prefers to enter details exclusively on the PC screen.
        
        // 2. Build PC Interface (Screen Space Overlay)
        BuildPCInterface(id, name, age);
    }

    void BuildPCInterface(string id, string name, int age)
    {
        VRUIHelper.EnsureEventSystem();

        GameObject canvasObj = new GameObject("PCDocCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<GraphicRaycaster>();
        pcCanvasRoot = canvasObj;

        // Semi-transparent background
        GameObject bgObj = new GameObject("BG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        var bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.8f);

        // Panel
        GameObject panelObj = new GameObject("Panel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        var panelRect = panelObj.AddComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(600, 400);
        var panelImg = panelObj.AddComponent<Image>();
        panelImg.color = new Color(0.1f, 0.15f, 0.2f, 1f);

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelObj.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 150);
        titleRect.sizeDelta = new Vector2(500, 50);
        var titleText = titleObj.AddComponent<Text>();
        titleText.font = VRUIHelper.GetDefaultFont();
        titleText.text = "DOCTOR CONSOLE (PC)";
        titleText.fontSize = 30;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;

        // Inputs
        pcIdInput = CreatePCInput(panelObj.transform, "Patient ID", id, new Vector2(0, 70));
        pcNameInput = CreatePCInput(panelObj.transform, "Patient Name", name, new Vector2(0, 0));
        pcAgeInput = CreatePCInput(panelObj.transform, "Patient Age", age.ToString(), new Vector2(0, -70));

        // Submit Button
        GameObject btnObj = new GameObject("SubmitBtn");
        btnObj.transform.SetParent(panelObj.transform, false);
        var btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.anchoredPosition = new Vector2(0, -150);
        btnRect.sizeDelta = new Vector2(400, 50);
        var btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.2f, 1f);
        var btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(OnPCSubmit);

        GameObject btnTxtObj = new GameObject("Text");
        btnTxtObj.transform.SetParent(btnObj.transform, false);
        var btnTxtRect = btnTxtObj.AddComponent<RectTransform>();
        btnTxtRect.anchorMin = Vector2.zero; btnTxtRect.anchorMax = Vector2.one;
        btnTxtRect.offsetMin = Vector2.zero; btnTxtRect.offsetMax = Vector2.zero;
        var btnText = btnTxtObj.AddComponent<Text>();
        btnText.font = VRUIHelper.GetDefaultFont();
        btnText.text = "LOCK DETAILS & PREPARE PATIENT";
        btnText.fontSize = 20;
        btnText.alignment = TextAnchor.MiddleCenter;
        btnText.color = Color.white;
    }

    InputField CreatePCInput(Transform parent, string label, string val, Vector2 pos)
    {
        GameObject row = new GameObject("Row_" + label);
        row.transform.SetParent(parent, false);
        var rowRect = row.AddComponent<RectTransform>();
        rowRect.anchoredPosition = pos;
        rowRect.sizeDelta = new Vector2(500, 40);

        GameObject lblObj = new GameObject("Label");
        lblObj.transform.SetParent(row.transform, false);
        var lblRect = lblObj.AddComponent<RectTransform>();
        lblRect.anchoredPosition = new Vector2(-150, 0);
        lblRect.sizeDelta = new Vector2(200, 40);
        var lblTxt = lblObj.AddComponent<Text>();
        lblTxt.font = VRUIHelper.GetDefaultFont();
        lblTxt.text = label + ":";
        lblTxt.fontSize = 20;
        lblTxt.alignment = TextAnchor.MiddleRight;
        lblTxt.color = Color.white;

        GameObject inputObj = new GameObject("Input");
        inputObj.transform.SetParent(row.transform, false);
        var inputRect = inputObj.AddComponent<RectTransform>();
        inputRect.anchoredPosition = new Vector2(100, 0);
        inputRect.sizeDelta = new Vector2(300, 40);
        var inputImg = inputObj.AddComponent<Image>();
        inputImg.color = Color.white;
        
        var input = inputObj.AddComponent<InputField>();
        input.targetGraphic = inputImg;
        
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(inputObj.transform, false);
        var textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(5, 5); textRect.offsetMax = new Vector2(-5, -5);
        var textTxt = textObj.AddComponent<Text>();
        textTxt.font = VRUIHelper.GetDefaultFont();
        textTxt.fontSize = 20;
        textTxt.color = Color.black;
        input.textComponent = textTxt;
        input.text = val;

        return input;
    }

    void OnVRSubmit(PatientSignInResult result)
    {
        Finish(result);
    }

    void OnPCSubmit()
    {
        int age = 8;
        int.TryParse(pcAgeInput.text, out age);

        PatientSignInResult res = new PatientSignInResult
        {
            patientID = pcIdInput.text,
            patientName = pcNameInput.text,
            patientAge = age,
            selectedEye = "both"
        };
        Finish(res);
    }

    private bool isFinished = false;

    void Finish(PatientSignInResult result)
    {
        if (isFinished) return;
        isFinished = true;

        if (vrUI != null)
        {
            vrUI.Destroy();
            vrUI = null;
        }

        if (pcCanvasRoot != null)
        {
            Destroy(pcCanvasRoot);
            pcCanvasRoot = null;
        }

        onComplete?.Invoke(result);
        Destroy(gameObject);
    }
}
