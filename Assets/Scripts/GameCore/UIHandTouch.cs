using UnityEngine;
using UnityEngine.UI;

public class UIHandTouch : MonoBehaviour
{
    public Selectable selectable; // Can be a Button or InputField
    private RectTransform rect;
    private float cooldown = 0f;
    private Color originalColor;
    private Image img;

    void Start()
    {
        rect = GetComponent<RectTransform>();
        img = GetComponent<Image>();
        if (img != null) originalColor = img.color;
    }

    void Update()
    {
        if (cooldown > 0) 
        {
            cooldown -= Time.deltaTime;
            return;
        }

        CheckHand(OVRInput.Controller.LHand);
        CheckHand(OVRInput.Controller.RHand);
        CheckHand(OVRInput.Controller.LTouch);
        CheckHand(OVRInput.Controller.RTouch);
    }

    void CheckHand(OVRInput.Controller hand)
    {
        Vector3 handPos = Vector3.zero;
        
        Vector3 rawPos = OVRInput.GetLocalControllerPosition(hand);
        if (rawPos != Vector3.zero)
        {
            var rig = Object.FindFirstObjectByType<OVRCameraRig>();
            if (rig != null && rig.trackingSpace != null)
                handPos = rig.trackingSpace.TransformPoint(rawPos);
            else
                handPos = rawPos;
        }
        else
        {
            return;
        }

        Vector3 localPos = rect.InverseTransformPoint(handPos);
        
        // Increased Z tolerance to 200 (approx 20cm in world space when scaled by 0.001)
        if (rect.rect.Contains(localPos) && Mathf.Abs(localPos.z) < 200f)
        {
            if (selectable != null)
            {
                if (selectable is Button btn)
                {
                    btn.onClick.Invoke();
                }
                else if (selectable is InputField input)
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(input.gameObject);
                }
            }
            
            cooldown = 0.5f; 
            
            if (img != null)
            {
                img.color = new Color(0.2f, 0.8f, 0.2f);
                Invoke("ResetColor", 0.3f);
            }
        }
    }

    void ResetColor()
    {
        if (img != null) img.color = originalColor;
    }
}
