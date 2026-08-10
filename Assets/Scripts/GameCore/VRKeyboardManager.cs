using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VRKeyboardManager : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private InputField inputField;
    private static VRSimpleKeyboard keyboardInstance;

    void Awake()
    {
        inputField = GetComponent<InputField>();
    }

    public void OnSelect(BaseEventData eventData)
    {
        ShowKeyboard();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        // Don't auto hide on deselect because clicking keys on the keyboard might deselect the input field!
    }

    void ShowKeyboard()
    {
        if (keyboardInstance == null)
        {
            var go = new GameObject("VRSimpleKeyboard_Instance");
            keyboardInstance = go.AddComponent<VRSimpleKeyboard>();
        }

        keyboardInstance.Show(inputField);
    }
}
