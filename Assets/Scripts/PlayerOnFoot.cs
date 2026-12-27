using UnityEngine;

// GTA-style enter/exit vehicle + on-foot mode, procedural animation only.
// State machine: Driving -> Exiting -> OnFoot -> Entering -> Driving.
// Cars get a hinged driver door that opens/closes; bikes use a leg-swing
// mount/dismount. While on foot the vehicle controls are disabled and
// braked, the ride system cannot go online, and the camera follows the
// character. The character uses the Pedestrian physics layer, so road-edge
// barriers (which stop the vehicle) do not block footpaths or crossings,
// while buildings/ground/vehicle still collide.
public class PlayerOnFoot : MonoBehaviour
{
    public enum Mode { Driving, Exiting, OnFoot, Entering }
    public Mode Current { get; private set; } = Mode.Driving;
    public bool IsOnFoot => Current != Mode.Driving;
    public Transform Character => character ? character.transform : null;

    GameObject vehicle;
    VehicleProfile profile;
    HumanoidVisual human;
    GameObject character;
    CharacterController controller;
    Transform doorPivot;
    Renderer[] bikeRiderParts;
    float stateTime;
    Vector3 fromPos, toPos;
    Quaternion fromRot, toRot;
    float verticalVelocity;
    float headingYaw;
    bool headingInit;

    const float ExitDuration = 1.55f;
    const float EnterDuration = 1.9f;

    public void AttachVehicle(GameObject v, VehicleProfile p)
    {
        vehicle = v; profile = p;
        Current = Mode.Driving;
        if (character) character.SetActive(false);
        BuildDoor();
        CollectBikeRider();
        SetVehicleControls(true);
    }

    void BuildDoor()
    {
        doorPivot = null;
        if (!vehicle || profile == null || profile.isBike) return;
        var body = vehicle.transform.Find("BodyVisual");
        if (!body) return;
        var s = profile.bodySize;
        // Right-hand drive: driver door on the right side, hinged at its
        // front edge so the rear edge swings outward.
        var pivot = new GameObject("DriverDoorPivot");
        pivot.transform.SetParent(body, false);
        pivot.transform.localPosition = new Vector3(s.x * 0.5f + 0.015f, 0.62f, 0.62f);
        doorPivot = pivot.transform;
        MatHelper.Detail(doorPivot, "DriverDoor", new Vector3(0, 0.02f, -0.48f),
            new Vector3(0.045f, 0.62f, 0.96f), profile.color, 0.55f, 0.75f);
        MatHelper.Detail(doorPivot, "DriverDoorGlass", new Vector3(0, 0.46f, -0.48f),
            new Vector3(0.04f, 0.34f, 0.88f), new Color(0.08f, 0.14f, 0.22f), 0.85f, 0.92f);
        MatHelper.Detail(doorPivot, "DriverDoorHandle", new Vector3(0.035f, 0.18f, -0.84f),
            new Vector3(0.03f, 0.035f, 0.16f), new Color(0.8f, 0.83f, 0.87f), 0.85f, 0.8f);
        RoadLayers.SetLayerRecursive(pivot, RoadLayers.Player);
    }

    void CollectBikeRider()
    {
        bikeRiderParts = null;
        if (!vehicle || profile == null || !profile.isBike) return;
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var r in vehicle.GetComponentsInChildren<Renderer>(true))
            if (r.name.StartsWith("Rider") || r.name == "Helmet") list.Add(r);
        bikeRiderParts = list.ToArray();
    }

    void SetBikeRiderVisible(bool visible)
    {
        if (bikeRiderParts == null) return;
        foreach (var r in bikeRiderParts) if (r) r.enabled = visible;
    }

    void SetVehicleControls(bool enabled)
    {
        if (!vehicle) return;
        var vc = vehicle.GetComponent<VehicleController>();
        if (vc) vc.ControlsEnabled = enabled;
        var bc = vehicle.GetComponent<BikeController>();
        if (bc) bc.ControlsEnabled = enabled;
        if (!enabled)
        {
            MobileControls.Reset();
            var rb = vehicle.GetComponent<Rigidbody>();
            if (rb && rb.linearVelocity.magnitude < 3f)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    void EnsureCharacter()
    {
        if (character) return;
        character = new GameObject("PlayerCharacter");
        character.layer = RoadLayers.Pedestrian;
        human = HumanoidVisual.Build(character.transform, false,
            new Color(0.12f, 0.42f, 0.38f), new Color(0.92f, 0.90f, 0.84f),
            new Color(0.62f, 0.42f, 0.28f), new Color(0.08f, 0.06f, 0.05f));
        controller = character.AddComponent<CharacterController>();
        controller.height = 1.72f;
        controller.radius = 0.32f;
        controller.center = new Vector3(0, 0.88f, 0);
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 50f;
        RoadLayers.SetLayerRecursive(character, RoadLayers.Pedestrian);
        character.SetActive(false);
    }

    Vector3 SeatWorld()
    {
        if (profile.isBike)
            return vehicle.transform.TransformPoint(new Vector3(0, -0.08f, -0.25f));
        return vehicle.transform.TransformPoint(new Vector3(0.38f, 0.10f, -0.05f));
    }

    Vector3 DoorWorld()
    {
        float side = profile.isBike ? 0.85f : profile.bodySize.x * 0.5f + 0.85f;
        Vector3 p = vehicle.transform.TransformPoint(new Vector3(side, 0, profile.isBike ? -0.25f : 0.05f));
        p.y = GroundY(p);
        return p;
    }

    static float GroundY(Vector3 p)
    {
        var origin = p + Vector3.up * 3f;
        if (Physics.Raycast(origin, Vector3.down, out var hit, 6f,
                ~(1 << RoadLayers.Barrier | 1 << RoadLayers.Traffic | 1 << RoadLayers.Pedestrian),
                QueryTriggerInteraction.Ignore))
            return hit.point.y;
        return 0.15f;
    }

    float VehicleSpeedKmh()
    {
        if (!vehicle) return 0f;
        var rb = vehicle.GetComponent<Rigidbody>();
        return rb ? rb.linearVelocity.magnitude * 3.6f : 0f;
    }

    public void Toggle()
    {
        if (!vehicle || profile == null)
        {
            HUD.Instance?.ShowMessage("Select a vehicle first.");
            return;
        }
        if (Current == Mode.Driving)
        {
            if (VehicleSpeedKmh() > 3f)
            {
                HUD.Instance?.ShowMessage("Stop the vehicle first, then press F to get out.");
                return;
            }
            BeginExit();
        }
        else if (Current == Mode.OnFoot)
        {
            float dist = Vector3.Distance(character.transform.position, vehicle.transform.position);
            if (dist > 6f)
            {
                HUD.Instance?.ShowMessage("Vehicle is too far. Walk closer, then press F.");
                return;
            }
            BeginEnter();
        }
    }

    void BeginExit()
    {
        EnsureCharacter();
        Current = Mode.Exiting;
        stateTime = 0f;
        SetVehicleControls(false);
        SetBikeRiderVisible(false);
        character.SetActive(true);
        controller.enabled = false;
        fromPos = SeatWorld();
        toPos = DoorWorld();
        fromRot = vehicle.transform.rotation;
        Vector3 sideDir = vehicle.transform.right; sideDir.y = 0; sideDir.Normalize();
        toRot = Quaternion.LookRotation(sideDir);
        character.transform.SetPositionAndRotation(fromPos, fromRot);
        headingYaw = toRot.eulerAngles.y; headingInit = true;
        CameraFollow.Instance?.SetOnFootTarget(character.transform);
        HUD.Instance?.RefreshMode();
        SoundManager.Instance?.Beep(520f);
    }

    void BeginEnter()
    {
        Current = Mode.Entering;
        stateTime = 0f;
        controller.enabled = false;
        fromPos = character.transform.position;
        toPos = SeatWorld();
        fromRot = character.transform.rotation;
        toRot = vehicle.transform.rotation;
        HUD.Instance?.RefreshMode();
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static float Segment(float t, float a, float b) => Smooth((t - a) / Mathf.Max(0.0001f, b - a));

    void SetDoor(float open01)
    {
        if (doorPivot) doorPivot.localRotation = Quaternion.Euler(0, -68f * Smooth(open01), 0);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F)) Toggle();
        switch (Current)
        {
            case Mode.Exiting: UpdateExit(); break;
            case Mode.Entering: UpdateEnter(); break;
            case Mode.OnFoot: UpdateWalk(); break;
        }
    }

    void UpdateExit()
    {
        stateTime += Time.deltaTime;
        float t = stateTime / ExitDuration;
        // Door opens first, character slides out, door closes behind him.
        SetDoor(t < 0.72f ? Segment(t, 0f, 0.30f) : 1f - Segment(t, 0.72f, 1f));
        float move = Segment(t, 0.22f, 0.78f);
        Vector3 pos = Vector3.Lerp(fromPos, toPos, move);
        pos.y += Mathf.Sin(move * Mathf.PI) * 0.08f;
        character.transform.position = pos;
        character.transform.rotation = Quaternion.Slerp(fromRot, toRot, Segment(t, 0.25f, 0.8f));
        if (profile.isBike) human.SetBikeSit(1f - move, move);
        else human.SetCarSit(1f - move);
        if (t >= 1f)
        {
            Current = Mode.OnFoot;
            controller.enabled = true;
            verticalVelocity = 0f;
            human.SetIdle(Time.time);
            HUD.Instance?.ShowMessage("On foot. WASD / joystick to walk, Shift to run, F to enter vehicle.");
            HUD.Instance?.RefreshMode();
        }
    }

    void UpdateEnter()
    {
        stateTime += Time.deltaTime;
        float t = stateTime / EnterDuration;
        Vector3 door = DoorWorld();
        // Phase 1: walk to the door. Phase 2: door opens, sit down, close.
        if (t < 0.42f)
        {
            float w = Segment(t, 0f, 0.42f);
            Vector3 pos = Vector3.Lerp(fromPos, door, w);
            character.transform.position = pos;
            Vector3 dir = door - fromPos; dir.y = 0;
            if (dir.sqrMagnitude > 0.04f)
                character.transform.rotation = Quaternion.Slerp(fromRot,
                    Quaternion.LookRotation(dir.normalized), w);
            human.AdvanceWalk(Time.deltaTime, 2.4f, false);
            SetDoor(0f);
        }
        else
        {
            float move = Segment(t, 0.55f, 0.88f);
            SetDoor(t < 0.88f ? Segment(t, 0.42f, 0.58f) : 1f - Segment(t, 0.88f, 1f));
            Vector3 pos = Vector3.Lerp(door, SeatWorld(), move);
            pos.y += Mathf.Sin(move * Mathf.PI) * 0.08f;
            character.transform.position = pos;
            character.transform.rotation = Quaternion.Slerp(
                Quaternion.LookRotation(vehicle.transform.right), toRot, Segment(t, 0.5f, 0.85f));
            if (profile.isBike) human.SetBikeSit(move, move);
            else human.SetCarSit(move);
        }
        if (t >= 1f)
        {
            Current = Mode.Driving;
            SetDoor(0f);
            character.SetActive(false);
            SetBikeRiderVisible(true);
            SetVehicleControls(true);
            CameraFollow.Instance?.SetTarget(vehicle.transform);
            HUD.Instance?.ShowMessage(profile.displayName + "  ready. Tap GO ONLINE for a ride.");
            HUD.Instance?.RefreshMode();
            SoundManager.Instance?.Beep(660f);
        }
    }

    void UpdateWalk()
    {
        // Camera-relative WASD + on-screen joystick.
        Vector2 input = new Vector2(
            Input.GetAxisRaw("Horizontal") + MobileControls.WalkX,
            Input.GetAxisRaw("Vertical") + MobileControls.WalkY);
        if (input.magnitude > 1f) input.Normalize();
        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || MobileControls.Run;
        float speed = run ? 5.4f : 2.3f;

        var cam = Camera.main;
        Vector3 camFwd = cam ? cam.transform.forward : Vector3.forward;
        camFwd.y = 0; camFwd.Normalize();
        Vector3 camRight = new Vector3(camFwd.z, 0, -camFwd.x);
        Vector3 move = (camRight * input.x + camFwd * input.y);
        float amount = Mathf.Clamp01(move.magnitude);
        if (amount > 0.01f)
        {
            move.Normalize();
            float targetYaw = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
            if (!headingInit) { headingYaw = targetYaw; headingInit = true; }
            headingYaw = Mathf.LerpAngle(headingYaw, targetYaw, Time.deltaTime * 10f);
            character.transform.rotation = Quaternion.Euler(0, headingYaw, 0);
            human.AdvanceWalk(Time.deltaTime, speed * amount, run && amount > 0.6f);
        }
        else human.SetIdle(Time.time);

        verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 18f * Time.deltaTime;
        Vector3 velocity = move * (speed * amount) + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // Safety: never fall through the world.
        if (character.transform.position.y < -3f)
        {
            controller.enabled = false;
            var p = DoorWorld(); character.transform.position = p;
            controller.enabled = true;
            verticalVelocity = 0f;
        }
    }

    // RESET CAR while on foot: bring the character back beside the vehicle.
    public void OnVehicleReset()
    {
        if (Current != Mode.OnFoot || !character) return;
        controller.enabled = false;
        character.transform.position = DoorWorld();
        controller.enabled = true;
        CameraFollow.Instance?.SnapBehind();
    }
}
