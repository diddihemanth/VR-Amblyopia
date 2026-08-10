using UnityEngine;
using UnityEngine.UI;

public class VRSimpleKeyboard : MonoBehaviour
{
    public InputField targetInput;
    private GameObject rootCanvas;

    void Start()
    {
        BuildKeyboard();
        Hide();
    }

    public void Show(InputField input)
    {
        targetInput = input;
        if (rootCanvas != null)
        {
            rootCanvas.SetActive(true);
            
            // Position
            if (Camera.main != null)
            {
                Vector3 forward = Camera.main.transform.forward;
                forward.y = 0;
                rootCanvas.transform.position = Camera.main.transform.position + forward.normalized * 0.7f + Vector3.down * 0.3f;
                rootCanvas.transform.LookAt(Camera.main.transform);
                rootCanvas.transform.Rotate(0, 180, 0);
            }
        }
    }

    public void Hide()
    {
        if (rootCanvas != null)
            rootCanvas.SetActive(false);
    }

    void BuildKeyboard()
    {
        // Spawning slightly further out so it sits comfortably like a real desk
        rootCanvas = VRUIHelper.CreateWorldCanvas("CustomVRKeyboard", 0.65f, new Vector2(800, 400)).gameObject;
        
        // DO NOT parent to 'this.transform'. Nested canvases can cause scale/overlap issues!
        
        Camera cam = Camera.main;
        if (cam != null)
        {
            // Move it 35cm below the camera (chest/waist level) so it clears the bottom of the tall details menu
            Vector3 pos = rootCanvas.transform.position;
            pos.y = cam.transform.position.y - 0.35f;
            
            // Prevent the keyboard from spawning underneath the floor if tracking origin is floor-level
            if (pos.y < 0.2f) pos.y = 0.5f;

            rootCanvas.transform.position = pos;
            
            // Tilt the keyboard up by 45 degrees so it faces the user's hands
            Vector3 rot = rootCanvas.transform.eulerAngles;
            rot.x = 45f; 
            rootCanvas.transform.eulerAngles = rot;
        }

        GameObject bg = VRUIHelper.CreatePanel(rootCanvas.transform, new Vector2(780, 380));
        bg.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        // Build keys
        string[] rows = {
            "1234567890",
            "QWERTYUIOP",
            "ASDFGHJKL",
            "ZXCVBNM"
        };

        float startY = 120;
        for (int i = 0; i < rows.Length; i++)
        {
            string row = rows[i];
            float startX = -((row.Length - 1) * 60f) / 2f;
            
            for (int j = 0; j < row.Length; j++)
            {
                char c = row[j];
                Image btnImg;
                var btn = VRUIHelper.CreateButton(bg.transform, c.ToString(), new Vector2(startX + j * 60f, startY - i * 60f), new Vector2(50, 50), () => TypeKey(c.ToString()), out btnImg);
                btnImg.color = new Color(0.2f, 0.2f, 0.3f);
            }
        }

        // Special keys
        Image spaceImg, backImg, closeImg;
        VRUIHelper.CreateButton(bg.transform, "SPACE", new Vector2(-100, -120), new Vector2(250, 50), () => TypeKey(" "), out spaceImg);
        spaceImg.color = new Color(0.2f, 0.2f, 0.3f);

        VRUIHelper.CreateButton(bg.transform, "BACKSPACE", new Vector2(100, -120), new Vector2(130, 50), Backspace, out backImg);
        backImg.color = new Color(0.6f, 0.2f, 0.2f);
        
        VRUIHelper.CreateButton(bg.transform, "CLOSE", new Vector2(260, -120), new Vector2(120, 50), Hide, out closeImg);
        closeImg.color = new Color(0.3f, 0.3f, 0.3f);
    }

    void TypeKey(string key)
    {
        if (targetInput != null)
        {
            targetInput.text += key;
        }
    }

    void Backspace()
    {
        if (targetInput != null && targetInput.text.Length > 0)
        {
            targetInput.text = targetInput.text.Substring(0, targetInput.text.Length - 1);
        }
    }
}
