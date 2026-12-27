using UnityEngine;
public class DayNightCycle : MonoBehaviour
{
    public Light Sun; public float DayLengthSeconds = 1800f; float t = 0.30f; // slow cycle, golden-hour Saddar look zyada dair
    void Update()
    {
        t = (t + Time.deltaTime / DayLengthSeconds) % 1f;
        float angle = t * 360f - 90f;
        float day = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 2f));
        if (Sun) { Sun.transform.rotation = Quaternion.Euler(angle, 35f, 0); Sun.intensity = 0.35f + day * 0.95f; }
        if (RenderSettings.skybox && Sun && RenderSettings.skybox.HasProperty("_SunDir"))
        {
            Vector3 d = -Sun.transform.forward;
            RenderSettings.skybox.SetVector("_SunDir", new Vector4(d.x,d.y,d.z,0));
            RenderSettings.skybox.SetFloat("_Day", Mathf.Clamp01(day*1.3f));
        }
        // Trilight ambient (Bootstrap) ko update karo; ambientLight flat kar deta tha
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.22f,0.26f,0.38f), new Color(0.55f,0.62f,0.72f), day);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.25f,0.23f,0.2f), new Color(0.62f,0.55f,0.45f), day);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.14f,0.12f,0.1f), new Color(0.35f,0.3f,0.24f), day);
    }
}
