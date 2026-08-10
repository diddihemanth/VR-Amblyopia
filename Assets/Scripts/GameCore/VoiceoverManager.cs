using UnityEngine;
using System.Collections.Generic;

public class VoiceoverManager : MonoBehaviour
{
    public static VoiceoverManager Instance { get; private set; }

    private AudioSource audioSource;
    private Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D sound so it is perfectly clear in the headset
            audioSource.volume = 1f;
            LoadClips();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void LoadClips()
    {
        AudioClip[] loadedClips = Resources.LoadAll<AudioClip>("Audio/Voiceovers");
        foreach (var clip in loadedClips)
        {
            clips[clip.name.ToLower()] = clip;
        }
        Debug.Log($"[VoiceoverManager] Loaded {clips.Count} voiceovers.");
    }

    public void Play(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return;
        
        string key = clipName.ToLower();
        if (clips.ContainsKey(key))
        {
            audioSource.Stop();
            audioSource.clip = clips[key];
            audioSource.Play();
        }
        else
        {
            Debug.LogWarning($"[VoiceoverManager] Clip not found: {clipName}");
        }
    }

    public float GetClipLength(string clipName)
    {
        string key = clipName.ToLower();
        if (clips.ContainsKey(key))
        {
            return clips[key].length;
        }
        return 0f;
    }
}
