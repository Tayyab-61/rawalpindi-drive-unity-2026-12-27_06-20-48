using UnityEngine;

// Keep small storefront lettering legible nearby and depth-tested against scenery.
public class WorldSign : MonoBehaviour
{


    Renderer rend;
    float nextCheck;
    public static void Attach(GameObject go, Font f)
    {
        if (!f) return;
        go.GetComponent<Renderer>().sharedMaterial = f.material;
        go.AddComponent<WorldSign>();
    }
    void Awake()
    {
        rend = GetComponent<Renderer>();
        nextCheck = Time.time + Mathf.Abs(Mathf.Sin(transform.position.x * 0.17f));
    }
    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 1f;
        var cam = Camera.main;
        if (!cam || !rend) return;
        float d2 = (cam.transform.position-transform.position).sqrMagnitude;
        rend.enabled = d2 < 70f*70f && Vector3.Dot(transform.forward,cam.transform.position-transform.position) < 0;
    }
}




