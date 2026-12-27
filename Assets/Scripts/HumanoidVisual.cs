using UnityEngine;
using UnityEngine.Rendering;

// Lightweight articulated low-poly human built entirely in code. This is
// procedural transform animation (no Mixamo/mocap download): pivots at the
// shoulders, elbows, hips and knees are eased every frame by the caller.
// Used for the player character; crowd NPCs use the instanced renderer in
// PedestrianSystem instead, so this hierarchy exists only once.
public class HumanoidVisual : MonoBehaviour
{
    Transform hips, torso, head;
    Transform shoulderL, shoulderR, elbowL, elbowR;
    Transform hipL, hipR, kneeL, kneeR;
    float walkPhase;

    static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 size, Color c, bool sphere = false)
    {
        GameObject go;
        if (sphere)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size;
            Object.Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MatHelper.Mat(c, 0f, 0.35f);
            r.shadowCastingMode = ShadowCastingMode.On;
        }
        else
        {
            go = MatHelper.Detail(parent, name, pos, size, c, 0f, 0.4f);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
        }
        return go;
    }

    static Transform Pivot(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    // Pakistani dress variants: shalwar kameez / jeans+shirt for men,
    // long tunic + dupatta/hijab for women. Modest silhouettes throughout.
    public static HumanoidVisual Build(Transform parent, bool female, Color top, Color bottom, Color skin, Color hair)
    {
        var root = new GameObject(female ? "Woman" : "Man");
        root.transform.SetParent(parent, false);
        var h = root.AddComponent<HumanoidVisual>();

        h.hips = Pivot(root.transform, "Hips", new Vector3(0, 0.96f, 0));
        // Kameez / tunic skirt over the hips (longer for women).
        Part(h.hips, "Tunic", new Vector3(0, female ? -0.16f : -0.08f, 0),
            new Vector3(female ? 0.42f : 0.40f, female ? 0.52f : 0.34f, 0.27f), top);
        h.torso = Pivot(h.hips, "Torso", new Vector3(0, 0.10f, 0));
        Part(h.torso, "Chest", new Vector3(0, 0.24f, 0),
            new Vector3(female ? 0.38f : 0.44f, 0.52f, 0.26f), top);
        if (female) // dupatta drape across the chest
            Part(h.torso, "Dupatta", new Vector3(0, 0.30f, 0.145f),
                new Vector3(0.40f, 0.34f, 0.035f), bottom);

        h.head = Pivot(h.torso, "HeadPivot", new Vector3(0, 0.56f, 0));
        Part(h.head, "Head", new Vector3(0, 0.13f, 0), new Vector3(0.24f, 0.28f, 0.25f), skin, true);
        if (female)
        {
            // Hijab: cap + drape behind the shoulders.
            Part(h.head, "Hijab", new Vector3(0, 0.17f, -0.025f), new Vector3(0.30f, 0.32f, 0.31f), hair, true);
            Part(h.head, "HijabDrape", new Vector3(0, -0.10f, -0.10f), new Vector3(0.34f, 0.42f, 0.10f), hair);
        }
        else
        {
            Part(h.head, "Hair", new Vector3(0, 0.205f, -0.015f), new Vector3(0.255f, 0.15f, 0.265f), hair, true);
            Part(h.head, "Beard", new Vector3(0, 0.035f, 0.085f), new Vector3(0.19f, 0.13f, 0.10f), hair, true);
        }

        foreach (float sx in new[] { -1f, 1f })
        {
            var shoulder = Pivot(h.torso, sx < 0 ? "ShoulderL" : "ShoulderR",
                new Vector3(sx * (female ? 0.235f : 0.27f), 0.43f, 0));
            Part(shoulder, "UpperArm", new Vector3(0, -0.16f, 0), new Vector3(0.115f, 0.34f, 0.13f), top);
            var elbow = Pivot(shoulder, "Elbow", new Vector3(0, -0.33f, 0));
            Part(elbow, "Forearm", new Vector3(0, -0.14f, 0), new Vector3(0.10f, 0.30f, 0.11f),
                female ? top : skin);
            Part(elbow, "Hand", new Vector3(0, -0.32f, 0), new Vector3(0.09f, 0.11f, 0.10f), skin);
            if (sx < 0) { h.shoulderL = shoulder; h.elbowL = elbow; }
            else { h.shoulderR = shoulder; h.elbowR = elbow; }

            var hip = Pivot(h.hips, sx < 0 ? "HipL" : "HipR", new Vector3(sx * 0.11f, -0.05f, 0));
            Part(hip, "Thigh", new Vector3(0, -0.22f, 0), new Vector3(0.16f, 0.46f, 0.18f), bottom);
            var knee = Pivot(hip, "Knee", new Vector3(0, -0.45f, 0));
            Part(knee, "Shin", new Vector3(0, -0.20f, 0), new Vector3(0.135f, 0.42f, 0.15f), bottom);
            Part(knee, "Shoe", new Vector3(0, -0.43f, 0.055f), new Vector3(0.13f, 0.08f, 0.27f),
                new Color(0.12f, 0.10f, 0.09f));
            if (sx < 0) { h.hipL = hip; h.kneeL = knee; }
            else { h.hipR = hip; h.kneeR = knee; }
        }
        h.SetIdle(0f);
        return h;
    }

    static float Ease(float t) => t * t * (3f - 2f * t);

    void SetPose(float hipSwingL, float hipSwingR, float kneeLAngle, float kneeRAngle,
        float armSwingL, float armSwingR, float elbowBend, float torsoPitch, float hipHeight, float bob)
    {
        hips.localPosition = new Vector3(0, hipHeight + bob, 0);
        torso.localRotation = Quaternion.Euler(torsoPitch, 0, 0);
        head.localRotation = Quaternion.Euler(-torsoPitch * 0.55f, 0, 0);
        hipL.localRotation = Quaternion.Euler(hipSwingL, 0, 0);
        hipR.localRotation = Quaternion.Euler(hipSwingR, 0, 0);
        kneeL.localRotation = Quaternion.Euler(kneeLAngle, 0, 0);
        kneeR.localRotation = Quaternion.Euler(kneeRAngle, 0, 0);
        shoulderL.localRotation = Quaternion.Euler(armSwingL, 0, 4f);
        shoulderR.localRotation = Quaternion.Euler(armSwingR, 0, -4f);
        elbowL.localRotation = Quaternion.Euler(-elbowBend, 0, 0);
        elbowR.localRotation = Quaternion.Euler(-elbowBend, 0, 0);
    }

    public void SetIdle(float time)
    {
        float breathe = Mathf.Sin(time * 1.7f) * 0.6f;
        SetPose(0, 0, 2f, 2f, breathe, -breathe, 8f, 1.5f, 0.96f, 0f);
    }

    // amount 0..1 blends idle->walk; run raises cadence/amplitude.
    public void AdvanceWalk(float dt, float speed, bool run)
    {
        float cadence = run ? 11.5f : 7.6f;
        walkPhase += dt * cadence * Mathf.Clamp(speed / (run ? 5.2f : 2.2f), 0.35f, 1.25f);
        float s = Mathf.Sin(walkPhase), c = Mathf.Cos(walkPhase);
        float legAmp = run ? 52f : 34f, armAmp = run ? 46f : 26f;
        float kneeLAngle = Mathf.Max(0f, -c) * (run ? 78f : 48f) + 3f;
        float kneeRAngle = Mathf.Max(0f, c) * (run ? 78f : 48f) + 3f;
        float bob = Mathf.Abs(Mathf.Cos(walkPhase)) * (run ? 0.055f : 0.03f);
        SetPose(s * legAmp, -s * legAmp, kneeLAngle, kneeRAngle,
            -s * armAmp, s * armAmp, run ? 62f : 18f, run ? 10f : 4f, 0.96f, bob);
    }

    // blend 0 = standing, 1 = seated in a car (thighs forward, shins down).
    public void SetCarSit(float blend)
    {
        float e = Ease(Mathf.Clamp01(blend));
        SetPose(Mathf.Lerp(0f, -88f, e), Mathf.Lerp(0f, -88f, e),
            Mathf.Lerp(2f, 86f, e), Mathf.Lerp(2f, 86f, e),
            Mathf.Lerp(0f, -52f, e), Mathf.Lerp(0f, -52f, e),
            Mathf.Lerp(8f, 34f, e), Mathf.Lerp(1.5f, 6f, e),
            Mathf.Lerp(0.96f, 0.62f, e), 0f);
    }

    // blend 0 = standing, 1 = seated on a bike; legSwing raises the right leg
    // over the seat during mount/dismount.
    public void SetBikeSit(float blend, float legSwing)
    {
        float e = Ease(Mathf.Clamp01(blend));
        float swing = Mathf.Sin(Mathf.Clamp01(legSwing) * Mathf.PI);
        SetPose(Mathf.Lerp(0f, -62f, e), Mathf.Lerp(0f, -62f, e) - swing * 55f,
            Mathf.Lerp(2f, 78f, e), Mathf.Lerp(2f, 78f, e) + swing * 40f,
            Mathf.Lerp(0f, -68f, e), Mathf.Lerp(0f, -68f, e),
            Mathf.Lerp(8f, 16f, e), Mathf.Lerp(1.5f, 12f, e),
            Mathf.Lerp(0.96f, 0.86f, e), swing * 0.05f);
    }
}
