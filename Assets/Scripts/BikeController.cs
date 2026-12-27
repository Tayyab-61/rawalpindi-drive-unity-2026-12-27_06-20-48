using UnityEngine;
// BSI-STYLE PHYSICS bike: tuned PhysX WheelColliders, weighty steering,
// gradual throttle, lean into turns (visual pivot), wheelie/stoppie,
// collision camera shake. Tuned PhysX hai, BSI ka engine/code nahi.
[RequireComponent(typeof(Rigidbody))]
public class BikeController : MonoBehaviour
{
    public VehicleProfile Profile; WheelCollider[] wheels; Transform[] visuals; Rigidbody rb;
    public bool ControlsEnabled = true; // false while player is on foot
    public float SpeedKmh { get; private set; } public int Gear { get; private set; } = 1;
    public float Rpm01 { get; private set; } public float Damage { get; private set; }
    float steerSmooth, throttleSmooth, gearCooldown; Transform bodyVisual; float leanSmooth;
    public void Init(VehicleProfile p, WheelCollider[] w, Transform[] v)
    {
        Profile = p; wheels = w; visuals = v; rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.15f, 0); rb.angularDamping = 0.6f;
        // FreezeRotationZ world-axis par heading ke hisab se ghalat axis rokta tha; balance upright torque se hai (FixedUpdate)
        bodyVisual = transform.Find("BodyVisual");
        foreach (var wc in wheels)
        {
            var f = wc.forwardFriction; f.stiffness = p.grip; wc.forwardFriction = f;
            var s = wc.sidewaysFriction; s.stiffness = p.grip * 1.3f; wc.sidewaysFriction = s;
        }
    }
    void FixedUpdate()
    {
        if (wheels == null) return;
        if (!ControlsEnabled)
        {
            SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
            foreach (var wc in wheels) { wc.motorTorque = 0f; wc.brakeTorque = Profile.brakeTorque; }
            Vector3 upErrParked = Vector3.Cross(transform.up, Vector3.up);
            rb.AddTorque(upErrParked * rb.mass * 2.6f - rb.angularVelocity * rb.mass * 0.14f);
            return;
        }
float throttleTarget = MobileControls.GetThrottle();
        throttleSmooth = Mathf.MoveTowards(throttleSmooth, throttleTarget,
            (Mathf.Abs(throttleTarget) > Mathf.Abs(throttleSmooth) ? 2.2f : 3.6f) * Time.fixedDeltaTime);
        float throttle = throttleSmooth; float steer = MobileControls.GetSteer();
        SpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        float fwd = Vector3.Dot(rb.linearVelocity, transform.forward);
float speed01 = Mathf.Clamp01(SpeedKmh / Profile.topSpeedKmh);
        float maxSteer = Profile.steerAngle * Mathf.Lerp(1f, 0.3f, speed01);
        float targetSteer = steer * maxSteer;
        bool returning = Mathf.Abs(targetSteer) < Mathf.Abs(steerSmooth) || Mathf.Sign(targetSteer) != Mathf.Sign(steerSmooth);
        steerSmooth = Mathf.MoveTowards(steerSmooth, targetSteer, (returning ? 120f : Mathf.Lerp(80f, 45f, speed01)) * Time.fixedDeltaTime);
        Rpm01 = Mathf.Clamp01(Mathf.Abs(wheels[1].rpm) * Profile.gearRatios[Gear-1] * Profile.finalDrive / 9000f);
        gearCooldown -= Time.fixedDeltaTime;
        if (gearCooldown <= 0f && Rpm01 > 0.9f && Gear < Profile.gearRatios.Length) { Gear++; gearCooldown = 0.7f; }
        else if (gearCooldown <= 0f && Rpm01 < 0.28f && Gear > 1) { Gear--; gearCooldown = 0.7f; }
        float motor = 0, brake = 0;
        if (throttle > 0 && SpeedKmh < Profile.topSpeedKmh) motor = throttle * Profile.engineTorque * Profile.gearRatios[Gear-1];
        else if (throttle < 0 && fwd > 0.5f) brake = Profile.brakeTorque;
        else if (throttle < 0) motor = throttle * Profile.engineTorque * 0.5f;
        if (MobileControls.Brake) { brake = Profile.brakeTorque; motor = 0f; }
        wheels[0].steerAngle = steerSmooth; wheels[1].motorTorque = motor;
        wheels[0].brakeTorque = brake * 0.7f; wheels[1].brakeTorque = MobileControls.GetHandbrake() ? Profile.brakeTorque * 1.5f : brake * 0.5f;
// Lean: mod par bike andar ki taraf jhukti hai (BodyVisual pivot par).
        float leanTarget = -steer * Mathf.Clamp01(SpeedKmh / 60f) * 38f; // speed ke saath lean, max ~38 degree
        leanSmooth = Mathf.Lerp(leanSmooth, leanTarget, Time.fixedDeltaTime * 5f);
        if (bodyVisual) bodyVisual.localRotation = Quaternion.Euler(0, 0, leanSmooth);
        // Wheelie: hard throttle at low speed lifts front (pitch torque). Stoppie: hard brake.
        if (throttle > 0.9f && SpeedKmh > 8f && SpeedKmh < 55f) rb.AddTorque(-transform.right * rb.mass * 1.1f);
        if (brake > 0 && SpeedKmh > 25f) rb.AddTorque(transform.right * rb.mass * 0.7f);
        rb.AddForce(-transform.up * SpeedKmh * SpeedKmh * 0.01f);
        // Upright balance: bike ko seedha rakho, lean sirf visual hai
        Vector3 upErr = Vector3.Cross(transform.up, Vector3.up);
        rb.AddTorque(upErr * rb.mass * 2.6f - rb.angularVelocity * rb.mass * 0.14f);
        if (SoundManager.Instance) SoundManager.Instance.SetEngine(Mathf.Clamp01(Rpm01 + Mathf.Abs(throttle) * 0.2f));
    }
    void Update()
    {
        if (wheels == null) return;
        for (int i = 0; i < wheels.Length; i++)
        { Vector3 pos; Quaternion rot; wheels[i].GetWorldPose(out pos, out rot); visuals[i].position = pos; visuals[i].rotation = rot * Quaternion.Euler(0,0,90); }
    }
    void OnCollisionEnter(Collision c)
    {
        float i = c.relativeVelocity.magnitude;
        if (i > 2.5f && CameraFollow.Instance) CameraFollow.Instance.AddShake(Mathf.Clamp(i * 0.04f, 0f, 0.45f));
        if (i > 5f) Damage = Mathf.Min(100f, Damage + (i - 5f) * 3f);
    }
    public int RepairCost => Mathf.RoundToInt(Damage * 35f);
    public void Repair() { Damage = 0; }
}

