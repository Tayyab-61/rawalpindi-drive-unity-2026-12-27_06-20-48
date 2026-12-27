using UnityEngine;

// Camera modes (C key / CAM button cycles):
//  Front   - front three-quarter view, detailed car front nazar aata hai (default)
//  Chase   - peeche se GTA/BSI style chase view, driving ke liye best
//  Hood    - bonnet ke upar se view
//  Cockpit - driver seat / handlebar view
public enum CameraMode { Front = 0, Chase = 1, Hood = 2, Cockpit = 3 }

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance;
    public Transform Target;
    public CameraMode Mode { get; private set; } = CameraMode.Chase; // default peeche se, building mein clip nahi hota
    Vector3 vel;
    float shake;
    readonly RaycastHit[] cameraHits = new RaycastHit[32];

    void Awake() { Instance = this; }
    bool snapNext = true;
    public void SetTarget(Transform t) { Target = t; snapNext = true; }
    public void SnapBehind() { snapNext = true; }

    public string CycleMode()
    {
        Mode = (CameraMode)(((int)Mode + 1) % 4);
        return ModeName;
    }
    public string ModeName =>
        Mode == CameraMode.Front ? "Front View" :
        Mode == CameraMode.Chase ? "Chase View" :
        Mode == CameraMode.Hood ? "Hood View" : "Cockpit View";

    // Collision / speed-breaker camera shake (BSI feel).
    public void AddShake(float amount) { shake = Mathf.Min(0.6f, shake + amount); }

    VehicleProfile Profile()
    {
        if (!Target) return null;
        var vc = Target.GetComponent<VehicleController>(); if (vc) return vc.Profile;
        var bc = Target.GetComponent<BikeController>(); if (bc) return bc.Profile;
        return null;
    }

    Vector3 LimitCamera(Vector3 desired)
    {
        Vector3 from = Target.position + Vector3.up * 1.6f;
        Vector3 delta = desired-from;
        float distance = delta.magnitude;
        if (distance < 0.01f) return desired;
        int count = Physics.SphereCastNonAlloc(from,0.18f,delta/distance,cameraHits,distance,
            ~(1<<RoadLayers.Barrier),QueryTriggerInteraction.Ignore);
        float limit = distance;
        for (int i=0;i<count;i++)
        {
            var hit = cameraHits[i];
            if (!hit.transform || hit.transform == Target || hit.transform.IsChildOf(Target)) continue;
            limit = Mathf.Min(limit,Mathf.Max(0.2f,hit.distance-0.15f));
        }
        return from + delta/distance*limit;
    }

    void LateUpdate()
    {
        if (!Target) return;
        var rb = Target.GetComponent<Rigidbody>();
        float speed = rb ? rb.linearVelocity.magnitude : 0f;
        var p = Profile();
        float bodyLen = p != null ? p.bodySize.z : 4f;
        bool isBike = p != null && p.isBike;
        Vector3 fwd = Target.forward; fwd.y = 0;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        Vector3 want; Vector3 lookAt; float smooth = 0.16f; float fov = 62f;
        switch (Mode)
        {
            case CameraMode.Front:
                // Saamne-side se: grille, headlights, bumper, number plate saaf dikhta hai.
                want = Target.position + fwd * (bodyLen * 0.5f + 6.5f) + right * 3.2f + Vector3.up * 2.1f;
                lookAt = Target.position + fwd * (bodyLen * 0.35f) + Vector3.up * 0.75f;
                smooth = 0.10f; fov = 55f;
                break;
            case CameraMode.Hood:
                want = Target.TransformPoint(new Vector3(0, isBike ? 1.05f : 1.12f, bodyLen * 0.5f - 0.15f));
                lookAt = want + Target.forward * 30f - Vector3.up * 1.2f;
                smooth = 0.02f; fov = 68f;
                break;
            case CameraMode.Cockpit:
                want = Target.TransformPoint(isBike ? new Vector3(0, 1.58f, -0.25f)
                                                     : new Vector3(-0.38f, 1.22f, 0.05f));
                lookAt = want + Target.forward * 30f - Vector3.up * 0.8f;
                smooth = 0.02f; fov = 70f;
                break;
            default: // Chase
                want = Target.position - fwd * (9.5f + speed * 0.09f) + Vector3.up * 3.6f;
                lookAt = Target.position + fwd * 6f + Vector3.up * 1.3f;
                smooth = 0.18f; fov = 62f + Mathf.Clamp(speed * 0.55f, 0, 16f);
                break;
        }

        // Building/deewar collision: camera target se want tak raycast, hit ho
        // to camera ko deewar se pehle rok do (spawn par clip wala masla).
        if (Mode == CameraMode.Chase || Mode == CameraMode.Front)
        {
            Vector3 from = Target.position + Vector3.up * 1.6f;
            Vector3 toCam = want - from; float dist = toCam.magnitude;
            if (dist > 0.5f && Physics.Raycast(from, toCam / dist, out var hit, dist, ~(1<<RoadLayers.Barrier), QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(Target))
                want = from + (toCam / dist) * Mathf.Max(2.2f, hit.distance - 0.4f);
        }
        if (snapNext || smooth <= 0.03f) { transform.position = want; vel = Vector3.zero; snapNext = false; }
        else transform.position = Vector3.SmoothDamp(transform.position, want, ref vel, smooth);

        if (shake > 0.001f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.Lerp(shake, 0f, Time.deltaTime * 6f);
        }
        if (Mode == CameraMode.Chase || Mode == CameraMode.Front) transform.position = LimitCamera(transform.position);
        transform.LookAt(lookAt);
        var cam = GetComponent<Camera>();
        if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Time.deltaTime * 3f);
    }
}

