using UnityEngine;
// Procedural sound: no audio files needed. Engine = looping sawtooth-ish clip, pitch follows RPM.
public class SoundManager : MonoBehaviour
{
    AudioSource engine, sfx; readonly System.Collections.Generic.Dictionary<int,AudioClip> toneCache = new System.Collections.Generic.Dictionary<int,AudioClip>();
    public static SoundManager Instance;
    void Awake()
    {
        Instance = this;
        engine = gameObject.AddComponent<AudioSource>(); sfx = gameObject.AddComponent<AudioSource>();
        engine.clip = MakeTone(90f, 1f, true); engine.loop = true; engine.volume = 0.18f; engine.Play();
    }
    AudioClip MakeTone(float freq, float seconds, bool rough)
    {
        int key = Mathf.RoundToInt(freq) * 10 + (rough ? 1 : 0) + Mathf.RoundToInt(seconds * 100f) * 100000;
        if (toneCache.TryGetValue(key, out var cached)) return cached;
        int rate = 44100; var clip = AudioClip.Create("tone", (int)(rate * seconds), 1, rate, false);
        var data = new float[clip.samples];
        for (int i = 0; i < data.Length; i++) { float t = (float)i / rate; float v = Mathf.Sin(2 * Mathf.PI * freq * t); if (rough) v += 0.4f * Mathf.Sin(2 * Mathf.PI * freq * 2.02f * t); data[i] = v * 0.5f; }
        clip.SetData(data, 0); toneCache[key] = clip; return clip;
    }
    public void SetEngine(float rpm01) { if (engine) engine.pitch = 0.7f + rpm01 * 1.8f; }
    public void Beep(float freq = 880f) { sfx.PlayOneShot(MakeTone(freq, 0.15f, false), 0.4f); }
    public void Horn() { sfx.PlayOneShot(MakeTone(370f, 0.4f, true), 0.6f); }
    public void Cash() { Beep(1320f); }
}
