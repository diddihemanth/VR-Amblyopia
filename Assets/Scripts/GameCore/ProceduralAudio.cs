using UnityEngine;

public class ProceduralAudio : MonoBehaviour
{
    public static ProceduralAudio Instance;

    private AudioSource audioSource;
    private AudioClip catchClip;
    private AudioClip dropClip;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Setup AudioSource with explicit 2D properties
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0f; // 100% 2D stereo (ignores distance/position)
            audioSource.volume = 1f;
            audioSource.playOnAwake = false;

            GenerateProceduralClips();
            EnsureAudioListener();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        EnsureAudioListener();
    }

    void EnsureAudioListener()
    {
        // Ensure there is an active AudioListener in the scene so sounds can be heard
        AudioListener listener = FindFirstObjectByType<AudioListener>();
        if (listener == null)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.gameObject.AddComponent<AudioListener>();
                Debug.Log("[Audio] Added missing AudioListener to Main Camera.");
            }
            else
            {
                gameObject.AddComponent<AudioListener>();
                Debug.Log("[Audio] Added fallback AudioListener to ProceduralAudio object.");
            }
        }
    }

    void GenerateProceduralClips()
    {
        // Catch: 880Hz chime, 0.35s duration, smoother decay (6f instead of 12f)
        catchClip = CreateSineWaveClip(880f, 0.35f, 6f);
        
        // Drop: Sweep from 440Hz down to 150Hz over 0.4 seconds for a clear swoosh sound
        dropClip = CreateDropSweepClip(440f, 150f, 0.4f);
    }

    public void PlayCatch()
    {
        if (audioSource != null && catchClip != null)
        {
            audioSource.PlayOneShot(catchClip);
        }
    }

    public void PlayDrop()
    {
        if (audioSource != null && dropClip != null)
        {
            audioSource.PlayOneShot(dropClip);
        }
    }

    AudioClip CreateSineWaveClip(float frequency, float duration, float decaySpeed)
    {
        int sampleRate = 44100;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-decaySpeed * t);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("CatchSynth", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateDropSweepClip(float startFreq, float endFreq, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = t / duration;
            float phase = 2f * Mathf.PI * (startFreq * t + 0.5f * (endFreq - startFreq) * t * t / duration);
            float envelope = 1f - progress;
            samples[i] = Mathf.Sin(phase) * envelope * 0.3f;
        }

        AudioClip clip = AudioClip.Create("DropSweep", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
