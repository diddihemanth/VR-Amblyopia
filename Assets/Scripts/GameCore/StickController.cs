using UnityEngine;

public class StickController : MonoBehaviour
{
    public enum GameMode { Therapy, Baseline }
    public enum EyeTarget { Both, LeftEye, RightEye }

    [HideInInspector] public float depthValue;
    [HideInInspector] public float spawnTime;
    [HideInInspector] public bool isHanging = true;
    [HideInInspector] public float hangDuration = 999f;

    public GameMode mode = GameMode.Therapy;
    public EyeTarget targetEye = EyeTarget.Both;
    public float fallSpeed = 4f;
    public static float ringY = 0.8f;

    public bool caught;
    public bool isDistractor = false;
    bool dropped;
    float hangTimer;
    Renderer rend;
    StickPool pool;
    bool releaseScheduled;

    public void ConfigurePool(StickPool stickPool)
    {
        pool = stickPool;
    }

    public void ResetState(GameMode gameMode)
    {
        mode = gameMode;
        caught = false;
        isDistractor = false;
        dropped = false;
        hangTimer = 0f;
        releaseScheduled = false;
        isHanging = true;
        hangDuration = 999f;
        spawnTime = 0f;

        if (rend == null)
            rend = GetComponent<Renderer>();
        ApplyColor();
    }

    void Start()
    {
        if (rend == null)
            rend = GetComponent<Renderer>();
        ApplyColor();
    }

    public void RefreshColor()
    {
        ApplyColor();
    }

    void ApplyColor()
    {
        if (rend == null)
            return;

        if (isDistractor)
        {
            // Distractors are bright red to indicate danger
            rend.material.color = Color.red;
            return;
        }

        if (mode == GameMode.Baseline)
        {
            switch (targetEye)
            {
                case EyeTarget.RightEye:
                    rend.material.color = new Color(1f, 0.15f, 0.15f);
                    break;
                case EyeTarget.LeftEye:
                    rend.material.color = new Color(0.15f, 0.9f, 0.9f);
                    break;
                default:
                    rend.material.color = Color.white;
                    break;
            }
            return;
        }

        float contrast = 1.0f;
        if (SessionManager.Instance != null)
        {
            string weak = (SessionManager.Instance.eyeAffected ?? "").ToLower();
            if (weak == "left" && (targetEye == EyeTarget.RightEye || targetEye == EyeTarget.Both))
                contrast = SessionManager.Instance.dominantEyeContrast;
            else if (weak == "right" && (targetEye == EyeTarget.LeftEye || targetEye == EyeTarget.Both))
                contrast = SessionManager.Instance.dominantEyeContrast;
        }

        switch (targetEye)
        {
            case EyeTarget.RightEye:
                rend.material.color = new Color(1f * contrast, 0.2f * contrast, 0.2f * contrast);
                break;
            case EyeTarget.LeftEye:
                rend.material.color = new Color(0.2f * contrast, 0.8f * contrast, 1f * contrast);
                break;
            default:
                rend.material.color = new Color(0.2f * contrast, 1f * contrast, 0.4f * contrast);
                break;
        }
    }

    void Update()
    {
        if (caught)
            return;

        if (mode == GameMode.Therapy &&
            SessionManager.Instance != null &&
            !SessionManager.Instance.isSessionStarted)
            return;

        if (!isHanging)
        {
            transform.position += Vector3.down * fallSpeed * Time.deltaTime;
            transform.Rotate(Vector3.forward * 30f * Time.deltaTime);
            
            if (transform.position.y < ringY && !dropped)
            {
                dropped = true;
                if (!caught)
                {
                    if (mode == GameMode.Baseline)
                        BaselineTestManager.Instance?.RecordMiss(targetEye);
                    else
                        SessionManager.Instance?.RecordMiss();
                        
                    ScheduleRelease(1.0f);
                }
            }
        }
        else
        {
            if (hangDuration > 0f && hangDuration < 100f)
            {
                hangTimer += Time.deltaTime;
                if (hangTimer >= hangDuration)
                {
                    isHanging = false;
                    spawnTime = Time.time;
                    ProceduralAudio.Instance?.PlayDrop();
                }
            }
        }
    }

    void OnMouseDown()
    {
        CatchStick(null);
    }

    void OnTriggerEnter(Collider other)
    {
        if (caught || isHanging) return;
        if (other.attachedRigidbody == null) return;
        
        // When the player's VR hand or controller collides with the stick, catch it!
        CatchStick(null);
    }

    public void CatchStick(UnityEngine.XR.XRNode? catchingHand = null)
    {
        if (caught || isHanging)
            return;

        caught = true;

        float rt = Time.time - spawnTime;
        float depthErr = Mathf.Abs(transform.position.z - depthValue);

        if (mode == GameMode.Baseline)
            BaselineTestManager.Instance?.RecordCatch(targetEye, rt, depthErr, depthValue, transform.position, catchingHand);
        else
            SessionManager.Instance?.RecordCatch(rt, depthErr, depthValue, transform.position, catchingHand, isDistractor);

        if (rend != null)
            rend.material.color = Color.white;

        ScheduleRelease(0.08f);
    }

    public void CancelPendingRelease()
    {
        releaseScheduled = false;
        CancelInvoke(nameof(ReleaseNow));
    }

    void ScheduleRelease(float delay)
    {
        releaseScheduled = true;
        Invoke(nameof(ReleaseNow), delay);
    }

    void ReleaseNow()
    {
        if (!releaseScheduled && pool == null)
        {
            Destroy(gameObject);
            return;
        }

        releaseScheduled = false;
        if (pool != null)
            pool.Return(this);
        else
            Destroy(gameObject);
    }
}
