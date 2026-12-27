using UnityEngine;

// Steering control schemes (BSI-style options): on-screen Steering Wheel,
// left/right Buttons, or Tilt (accelerometer). Choice is saved in PlayerPrefs.
public enum ControlScheme { SteeringWheel = 0, Buttons = 1, Tilt = 2 }

// Static input state: HUD writes here, keyboard is also read here (PC testing).
public static class MobileControls
{
    public static float Steer;       // Buttons scheme (-1 / 0 / 1)
    public static float WheelSteer;  // Steering Wheel scheme (-1..1, analog)
    public static float Throttle;    // GAS / BRAKE buttons (-1..1)
    public static bool Brake, Handbrake;
    // On-foot joystick (HUD writes, PlayerOnFoot reads).
    public static float WalkX, WalkY;
    public static bool Run;

    static ControlScheme scheme = ControlScheme.SteeringWheel;
    static bool loaded;

    public static ControlScheme Scheme
    {
        get { if (!loaded) { scheme = (ControlScheme)PlayerPrefs.GetInt("control_scheme", 0); loaded = true; } return scheme; }
    }
    public static void SetScheme(ControlScheme s)
    {
        scheme = s; loaded = true;
        PlayerPrefs.SetInt("control_scheme", (int)s); PlayerPrefs.Save();
        Steer = 0; WheelSteer = 0;
    }
    public static string SchemeName =>
        Scheme == ControlScheme.SteeringWheel ? "STEERING WHEEL" :
        Scheme == ControlScheme.Buttons ? "BUTTONS" : "TILT";

    public static void Reset() { Steer = 0; WheelSteer = 0; Throttle = 0; Brake = false; Handbrake = false; WalkX = 0; WalkY = 0; Run = false; }

    public static float GetSteer()
    {
        float s;
        switch (Scheme)
        {
            case ControlScheme.SteeringWheel: s = WheelSteer; break;
            case ControlScheme.Tilt:
                // Phone tilt left/right in landscape. Deadzone stops drift.
                float tilt = Input.acceleration.x;
                s = Mathf.Abs(tilt) < 0.06f ? 0f : Mathf.Clamp(tilt * 1.8f, -1f, 1f);
                break;
            default: s = Steer; break;
        }
        float k = Input.GetAxisRaw("Horizontal"); // keyboard always works for PC test
        return Mathf.Clamp(s + k, -1f, 1f);
    }
    public static float GetThrottle()
    {
        float k = 0;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) k = 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) k = -1;
        return Mathf.Clamp(Throttle + k, -1f, 1f);
    }
    public static bool GetHandbrake() => Handbrake || Input.GetKey(KeyCode.Space);
}
