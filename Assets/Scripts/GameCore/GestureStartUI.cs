using UnityEngine;
using UnityEngine.UI;
using System;

public class GestureStartUI : MonoBehaviour
{
    private GameObject rootCanvas;
    private Action onComplete;
    private Text instructions;
    
    private bool isComplete = false;
    private float clapCooldown = 3.0f; // 3 seconds startup delay

    public void Show(string instructionText, Action onCompleteCallback)
    {
        this.onComplete = onCompleteCallback;

        // Create a simple floating text board
        Canvas canvas = VRUIHelper.CreateWorldCanvas("GestureStartCanvas", 1.5f, new Vector2(800f, 200f));
        rootCanvas = canvas.gameObject;

        GameObject panel = VRUIHelper.CreatePanel(canvas.transform, new Vector2(800f, 200f));
        
        instructions = VRUIHelper.CreateText(panel.transform, instructionText, 40, Vector2.zero, new Vector2(800f, 200f), TextAnchor.MiddleCenter, FontStyle.Bold);
        instructions.color = Color.yellow;
    }

    void Update()
    {
        if (isComplete) return;

        if (clapCooldown > 0)
        {
            clapCooldown -= Time.deltaTime;
            return;
        }

        // Temporary PC Start
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TriggerStart();
            return;
        }

        Vector3 leftHand = OVRInput.GetLocalControllerPosition(OVRInput.Controller.LHand);
        Vector3 rightHand = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RHand);

        // Check if both hands are tracked
        if (leftHand != Vector3.zero && rightHand != Vector3.zero)
        {
            float dist = Vector3.Distance(leftHand, rightHand);
            
            // If hands are closer than 15cm but > 2cm (prevent origin glitches), they clapped!
            if (dist < 0.15f && dist > 0.02f)
            {
                TriggerStart();
                return;
            }
        }
        
        // Fallback for controllers
        Vector3 leftCtrl = OVRInput.GetLocalControllerPosition(OVRInput.Controller.LTouch);
        Vector3 rightCtrl = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
        
        if (leftCtrl != Vector3.zero && rightCtrl != Vector3.zero)
        {
            float dist = Vector3.Distance(leftCtrl, rightCtrl);
            if (dist < 0.20f && dist > 0.02f)
            {
                TriggerStart();
            }
        }
    }

    void OnGUI()
    {
        if (!isComplete)
        {
            GUI.skin.button.fontSize = 24;
            if (GUI.Button(new Rect(Screen.width / 2 - 150, Screen.height - 150, 300, 80), "START TEST (No VR)"))
            {
                TriggerStart();
            }
        }
    }

    void TriggerStart()
    {
        if (isComplete) return;
        
        isComplete = true;
        StartCoroutine(CountdownRoutine());
    }

    System.Collections.IEnumerator CountdownRoutine()
    {
        instructions.color = Color.green;
        
        instructions.text = "3";
        yield return new WaitForSeconds(1f);
        
        instructions.text = "2";
        yield return new WaitForSeconds(1f);
        
        instructions.text = "1";
        yield return new WaitForSeconds(1f);
        
        instructions.text = "GO!";
        yield return new WaitForSeconds(0.5f);
        
        FinishAndStart();
    }

    void FinishAndStart()
    {
        if (rootCanvas != null) Destroy(rootCanvas);
        onComplete?.Invoke();
        Destroy(this);
    }
}
