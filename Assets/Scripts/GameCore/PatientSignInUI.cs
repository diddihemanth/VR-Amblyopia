using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PatientSignInResult
{
    public string patientID;
    public string patientName;
    public int patientAge;
    public string selectedEye;
}

public class PatientSignInUI
{
    public GameObject Root { get; private set; }
    public InputField IdInput { get; private set; }
    public InputField NameInput { get; private set; }
    public InputField AgeInput { get; private set; }
    public Text WarningText { get; private set; }
    public Text InfoText { get; private set; }

    string selectedEye = "both";
    Image btnLeftImg;
    Image btnRightImg;
    Image btnBothImg;
    Action<PatientSignInResult> onSubmit;

    public static PatientSignInUI Create(
        string title,
        string startButtonLabel,
        bool showEyeSelection,
        string defaultPatientId,
        string defaultPatientName,
        int defaultAge,
        string defaultEye,
        Action<PatientSignInResult> submitCallback,
        bool showBaselineRequiredHint = false,
        string baselineSceneName = "BaselineScene")
    {
        var ui = new PatientSignInUI();
        ui.onSubmit = submitCallback;
        ui.selectedEye = defaultEye;
        ui.Build(title, startButtonLabel, showEyeSelection, defaultPatientId, defaultPatientName, defaultAge,
            showBaselineRequiredHint, baselineSceneName);
        return ui;
    }

    void Build(string title, string startButtonLabel, bool showEyeSelection, string defaultPatientId,
        string defaultPatientName, int defaultAge, bool showBaselineRequiredHint, string baselineSceneName)
    {
        float panelHeight = showEyeSelection ? 420f : showBaselineRequiredHint ? 380f : 320f;
        Canvas canvas = VRUIHelper.CreateWorldCanvas("SignInCanvas", 0.6f, new Vector2(800f, panelHeight + 80f));
        Root = canvas.gameObject;

        GameObject panelObj = VRUIHelper.CreatePanel(canvas.transform, new Vector2(620f, panelHeight));
        Transform panel = panelObj.transform;

        float titleY = showEyeSelection ? 170f : showBaselineRequiredHint ? 130f : 120f;
        VRUIHelper.CreateText(panel, title, 28, new Vector2(0f, titleY), new Vector2(580f, 50f), TextAnchor.MiddleCenter, FontStyle.Bold);

        IdInput = VRUIHelper.CreateInputField(panel, "IDInput", new Vector2(0f, titleY - 60f), new Vector2(420f, 44f), "Enter Patient ID (e.g. PT002)...");
        IdInput.text = defaultPatientId;

        NameInput = VRUIHelper.CreateInputField(panel, "NameInput", new Vector2(0f, titleY - 110f), new Vector2(420f, 44f), "Enter Child's Name...");
        NameInput.text = defaultPatientName;

        AgeInput = VRUIHelper.CreateInputField(panel, "AgeInput", new Vector2(0f, titleY - 160f), new Vector2(420f, 44f), "Enter Child's Age...");
        AgeInput.text = defaultAge.ToString();

        float infoY = showEyeSelection ? -35f : -30f;
        float warningY = showEyeSelection ? -115f : showBaselineRequiredHint ? -100f : -95f;
        float startY = showEyeSelection ? -155f : showBaselineRequiredHint ? -150f : -145f;

        if (showBaselineRequiredHint)
        {
            InfoText = VRUIHelper.CreateText(panel,
                "Baseline test (recommended clinically). Therapy auto-selects the weaker eye from your saved baseline, with adaptive contrast and ~60% weaker-eye stick bias.",
                15, new Vector2(0f, infoY), new Vector2(520f, 56f), TextAnchor.MiddleCenter);
            InfoText.color = new Color(0.7f, 0.85f, 1f);
        }

        WarningText = VRUIHelper.CreateText(panel, "", 18, new Vector2(0f, warningY), new Vector2(420f, 40f), TextAnchor.MiddleCenter);
        WarningText.color = Color.red;

        if (showEyeSelection)
        {
            VRUIHelper.CreateText(panel, "SELECT TARGET EYE TO TRAIN:", 18, new Vector2(0f, -35f), new Vector2(420f, 30f), TextAnchor.MiddleCenter, FontStyle.Bold);

            GameObject buttonsPanel = new GameObject("ButtonsPanel");
            buttonsPanel.transform.SetParent(panel, false);
            RectTransform bpRect = buttonsPanel.AddComponent<RectTransform>();
            bpRect.anchoredPosition = new Vector2(0f, -75f);
            bpRect.sizeDelta = new Vector2(420f, 44f);

            VRUIHelper.CreateButton(buttonsPanel.transform, "Left Eye", new Vector2(-130f, 0f), new Vector2(120f, 40f), () => SelectEye("left"), out btnLeftImg);
            VRUIHelper.CreateButton(buttonsPanel.transform, "Right Eye", new Vector2(0f, 0f), new Vector2(120f, 40f), () => SelectEye("right"), out btnRightImg);
            VRUIHelper.CreateButton(buttonsPanel.transform, "Both Eyes", new Vector2(130f, 0f), new Vector2(120f, 40f), () => SelectEye("both"), out btnBothImg);
            SelectEye(selectedEye);
        }

        Image startBtnImg;
        VRUIHelper.CreateButton(panel, startButtonLabel, new Vector2(0f, startY), new Vector2(240f, 48f), OnStartClicked, out startBtnImg);
        startBtnImg.color = new Color(0.2f, 0.6f, 0.2f, 1f);

        if (showBaselineRequiredHint && !string.IsNullOrEmpty(baselineSceneName))
        {
            Image baselineBtnImg;
            VRUIHelper.CreateButton(panel, "GO TO BASELINE TEST", new Vector2(0f, startY - 58f), new Vector2(280f, 44f),
                () => SceneManager.LoadScene(baselineSceneName), out baselineBtnImg);
            baselineBtnImg.color = new Color(0.25f, 0.35f, 0.75f, 1f);
        }
    }

    void SelectEye(string eye)
    {
        selectedEye = eye;

        Color selectedColor = new Color(0.3f, 0.45f, 0.9f, 1f);
        Color unselectedColor = new Color(0.2f, 0.2f, 0.25f, 1f);

        if (btnLeftImg != null) btnLeftImg.color = eye == "left" ? selectedColor : unselectedColor;
        if (btnRightImg != null) btnRightImg.color = eye == "right" ? selectedColor : unselectedColor;
        if (btnBothImg != null) btnBothImg.color = eye == "both" || eye == "unknown" ? selectedColor : unselectedColor;
    }

    public void ShowWarning(string message)
    {
        if (WarningText != null)
            WarningText.text = message;
    }

    public void ShowInfo(string message)
    {
        if (InfoText != null)
            InfoText.text = message;
    }

    void OnStartClicked()
    {
        if (IdInput == null || NameInput == null || AgeInput == null)
            return;

        string idStr = IdInput.text.Trim();
        string nameStr = NameInput.text.Trim();
        string ageStr = AgeInput.text.Trim();

        if (string.IsNullOrEmpty(idStr) || string.IsNullOrEmpty(nameStr) || string.IsNullOrEmpty(ageStr))
        {
            ShowWarning("Please fill all fields!");
            return;
        }

        if (!int.TryParse(ageStr, out int ageVal))
        {
            ShowWarning("Age must be a valid number!");
            return;
        }

        ShowWarning("");

        onSubmit?.Invoke(new PatientSignInResult
        {
            patientID = idStr,
            patientName = nameStr,
            patientAge = ageVal,
            selectedEye = selectedEye
        });
    }

    public void Destroy()
    {
        if (Root != null)
            UnityEngine.Object.Destroy(Root);
    }
}
