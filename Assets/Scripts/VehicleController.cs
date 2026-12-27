using UnityEngine;
// BSI-STYLE PHYSICS car (Bus Simulator Indonesia jaisi heavy feel): tuned Unity
// PhysX Rigidbody + WheelColliders - naram suspension, body roll/pitch sway,
// weighty steering (steer speed + return speed), gradual throttle/brake,
// tire grip/drift limits, speed-breaker bounce, collision camera shake.
// NOTE: ye tuned PhysX hai jo BSI ki feel se inspired hai, unka engine/code nahi.
[RequireComponent(typeof(Rigidbody))]
public class VehicleController : MonoBehaviour
{
    public VehicleProfile Profile; WheelCollider[] wheels; Transform[] visuals;
    public bool ControlsEnabled = true; // false while player is on foot
    Rigidbody rb; public float SpeedKmh { get; private set; } public int Gear { get; private set; } = 1;
    public float Rpm01 { get; private set; } public float Damage { get; private set; } // 0..100
    float steerSmooth, throttleSmooth, brakeSmooth, gearCooldown; ParticleSystem smoke;
    Transform bodyVisual; Vector3 prevVel; float swayRoll, swayPitch;

    public void Init(VehicleProfile p, WheelCollider[] w, Transform[] v)
    {
        Profile = p; wheels = w; visuals = v; rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.12f, 0.05f); // realistic CoM height: roll mehsoos ho, flip na ho
        bodyVisual = transform.Find("BodyVisual"); prevVel = Vector3.zero;
        rb.angularDamping = 0.4f; rb.linearDamping = 0.02f;
        foreach (var wc in wheels) SetFriction(wc, p.grip, p.grip * 1.05f);
        var sgo = new GameObject("DamageSmoke"); sgo.transform.SetParent(transform, false); sgo.transform.localPosition = new Vector3(0, 0.8f, Profile.bodySize.z/2);
        smoke = sgo.AddComponent<ParticleSystem>();
        smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatHelper.SmokeMaterial(); var main = smoke.main; main.startColor = new Color(0.2f,0.2f,0.2f,0.5f); main.startSize = 0.8f; main.startLifetime = 1.2f;
        var em = smoke.emission; em.rateOverTime = 0;
    }
    void SetFriction(WheelCollider wc, float fwd, float side)
    {
        var f = wc.forwardFriction; f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.7f; f.stiffness = fwd; wc.forwardFriction = f;
        var s = wc.sidewaysFriction; s.extremumSlip = 0.25f; s.extremumValue = 1f; s.asymptoteSlip = 0.6f; s.asymptoteValue = 0.65f; s.stiffness = side; wc.sidewaysFriction = s;
    }
    // Engine torque curve: weak at idle, peak mid-range, falls near redline.
    float TorqueCurve(float rpm01) => Mathf.Clamp01(0.35f + 1.3f * rpm01 - 0.85f * rpm01 * rpm01);

    void FixedUpdate()
    {
        if (wheels == null) return;
        if (!ControlsEnabled)
        {
            // Parked: hold the brakes, no throttle/steering input.
            SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
            foreach (var wc in wheels) { wc.motorTorque = 0f; wc.brakeTorque = Profile.brakeTorque; }
            return;
        }
        // Gradual throttle/brake: pedal aahista dabta hai, heavy vehicle feel.
        float throttleTarget = MobileControls.GetThrottle();
        float rate = Mathf.Abs(throttleTarget) > Mathf.Abs(throttleSmooth) ? 1.7f : 3.2f;
        throttleSmooth = Mathf.MoveTowards(throttleSmooth, throttleTarget, rate * Time.fixedDeltaTime);
        float throttle = throttleSmooth;
        float steerInput = MobileControls.GetSteer();
        bool handbrake = MobileControls.GetHandbrake();
        SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        float fwdSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);

        // Weighty steering: angle speed par kam, ghumne ki speed mehdood,
        // centre par wapas aane ki speed alag (return speed) - BSI style.
        float speed01 = Mathf.Clamp01(SpeedKmh / Profile.topSpeedKmh);
        float maxSteer = Profile.steerAngle * Mathf.Lerp(1f, 0.32f, speed01);
        float targetSteer = steerInput * maxSteer;
        bool returning = Mathf.Abs(targetSteer) < Mathf.Abs(steerSmooth) || Mathf.Sign(targetSteer) != Mathf.Sign(steerSmooth);
        float steerRate = returning ? 95f : Mathf.Lerp(62f, 34f, speed01); // deg/sec
        steerSmooth = Mathf.MoveTowards(steerSmooth, targetSteer, steerRate * Time.fixedDeltaTime);

        // Auto gearbox + RPM from wheel speed
        float wheelRpm = Mathf.Abs(wheels[2].rpm);
        Rpm01 = Mathf.Clamp01(wheelRpm * Profile.gearRatios[Gear-1] * Profile.finalDrive / 6500f);
        gearCooldown -= Time.fixedDeltaTime;
        if (gearCooldown <= 0f && Rpm01 > 0.88f && Gear < Profile.gearRatios.Length) { Gear++; gearCooldown = 0.7f; }
        else if (gearCooldown <= 0f && Rpm01 < 0.30f && Gear > 1) { Gear--; gearCooldown = 0.7f; }

        bool reversing = throttle < 0 && fwdSpeed < 0.5f;
        float motor = 0f, brake = 0f;
        if (throttle > 0 && SpeedKmh < Profile.topSpeedKmh)
            motor = throttle * Profile.engineTorque * TorqueCurve(Rpm01) * Profile.gearRatios[Gear-1] * Profile.finalDrive / 3.5f;
        else if (reversing) motor = throttle * Profile.engineTorque * 0.55f;
        else if (throttle < 0) brake = Profile.brakeTorque; // braking while moving forward
        if (MobileControls.Brake) { brake = Profile.brakeTorque; motor = 0f; }
        // Brake bhi gradual lagta hai (weight transfer feel), handbrake foran.
        brakeSmooth = Mathf.MoveTowards(brakeSmooth, brake, Profile.brakeTorque * 4.5f * Time.fixedDeltaTime);
        brake = brakeSmooth;

        for (int i = 0; i < wheels.Length; i++)
        {
            var wc = wheels[i]; bool front = i < 2;
            if (front) wc.steerAngle = steerSmooth;
            wc.motorTorque = front ? motor * 0.35f : motor * 0.65f; // rear-biased AWD feel
            wc.brakeTorque = brake;
            if (handbrake && !front) { wc.brakeTorque = Profile.brakeTorque * 1.6f; }
            // Handbrake drift: rear sideways grip drops
            if (!front) SetFriction(wc, Profile.grip, handbrake ? Profile.grip * 0.45f : Profile.grip * 1.05f);
        }
        AntiRoll(0, 1); AntiRoll(2, 3);
        // Downforce grows with speed squared, keeps car planted
        rb.AddForce(-transform.up * SpeedKmh * SpeedKmh * 0.06f * (rb.mass / 800f));
        // Air drag
        rb.AddForce(-rb.linearVelocity * rb.linearVelocity.magnitude * 0.018f * (rb.mass / 800f)); // aero drag
        // Body roll/pitch sway: acceleration se body jhukti hai (visual pivot par).
        Vector3 accel = (rb.linearVelocity - prevVel) / Mathf.Max(Time.fixedDeltaTime, 0.001f); prevVel = rb.linearVelocity;
        float latAcc = Vector3.Dot(accel, transform.right);
        float longAcc = Vector3.Dot(accel, transform.forward);
        swayRoll = Mathf.Lerp(swayRoll, Mathf.Clamp(latAcc * 0.55f, -6.5f, 6.5f), Time.fixedDeltaTime * 4f);
        swayPitch = Mathf.Lerp(swayPitch, Mathf.Clamp(-longAcc * 0.5f, -5f, 5f), Time.fixedDeltaTime * 4f);
        if (bodyVisual) bodyVisual.localRotation = Quaternion.Euler(swayPitch, 0, swayRoll);
        if (SoundManager.Instance) SoundManager.Instance.SetEngine(Mathf.Clamp01(Rpm01 + Mathf.Abs(throttle) * 0.15f));
    }
    void AntiRoll(int left, int right)
    {
        float travelL = 1f, travelR = 1f; WheelHit hit;
        bool gl = wheels[left].GetGroundHit(out hit); if (gl) travelL = (-wheels[left].transform.InverseTransformPoint(hit.point).y - wheels[left].radius) / wheels[left].suspensionDistance;
        bool gr = wheels[right].GetGroundHit(out hit); if (gr) travelR = (-wheels[right].transform.InverseTransformPoint(hit.point).y - wheels[right].radius) / wheels[right].suspensionDistance;
        float force = (travelL - travelR) * 2600f * (rb.mass / 800f); // anti-roll bar: roll kam, grip barqarar
        if (gl) rb.AddForceAtPosition(wheels[left].transform.up * -force, wheels[left].transform.position);
        if (gr) rb.AddForceAtPosition(wheels[right].transform.up * force, wheels[right].transform.position);
    }
    void Update()
    {
        if (wheels == null) return;
        for (int i = 0; i < wheels.Length; i++)
        {
            Vector3 pos; Quaternion rot; wheels[i].GetWorldPose(out pos, out rot);
            visuals[i].position = pos; visuals[i].rotation = rot * Quaternion.Euler(0, 0, 90);
        }
        if (smoke) { var em = smoke.emission; em.rateOverTime = Damage > 55f ? (Damage - 55f) * 0.8f : 0f; }
    }
    void OnCollisionEnter(Collision c)
    {
        float impact = c.relativeVelocity.magnitude;
if (impact > 2.5f && CameraFollow.Instance) CameraFollow.Instance.AddShake(Mathf.Clamp(impact * 0.035f, 0f, 0.45f));
        if (impact > 4f) { Damage = Mathf.Min(100f, Damage + (impact - 4f) * 2.2f); if (SoundManager.Instance) SoundManager.Instance.Beep(140f); }
    }
    public int RepairCost => Mathf.RoundToInt(Damage * 60f);
    public void Repair() { Damage = 0; }
}

