using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// On-screen steering wheel (Bus Simulator Indonesia style): touch and drag
// the wheel left/right, it rotates with your finger and springs back to
// centre on release. Writes analog steering to MobileControls.WheelSteer.
public class SteeringWheelUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public const float MaxWheelAngle = 135f; // degrees each side
    RectTransform wheelVisual;
    float wheelAngle;          // -135..135, positive = turned right
    float startPointerAngle, startWheelAngle;
    bool dragging;

    public static SteeringWheelUI Build(Transform canvasRoot)
    {
        var go = new GameObject("SteeringWheel");
        go.transform.SetParent(canvasRoot, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
        rt.anchoredPosition = new Vector2(195, 205);
        rt.sizeDelta = new Vector2(320, 320);
        var img = go.AddComponent<Image>();           // invisible touch area
        img.color = new Color(0, 0, 0, 0.001f);

        var visual = new GameObject("WheelVisual");
        visual.transform.SetParent(go.transform, false);
        var vrt = visual.AddComponent<RectTransform>();
        vrt.anchorMin = vrt.anchorMax = new Vector2(0.5f, 0.5f);
        vrt.sizeDelta = new Vector2(320, 320);

        var wheelImage = visual.AddComponent<Image>();
        wheelImage.sprite = UIStyle.Wheel();
        wheelImage.raycastTarget = false;
        wheelImage.preserveAspect = true;

        var ui = go.AddComponent<SteeringWheelUI>();
        ui.wheelVisual = vrt;
        return ui;
    }
    float PointerAngle(PointerEventData e)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, e.position, e.pressEventCamera, out local);
        // Angle from straight-up, positive to the right.
        return Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg;
    }
    public void OnPointerDown(PointerEventData e)
    {
        dragging = true;
        startPointerAngle = PointerAngle(e);
        startWheelAngle = wheelAngle;
    }
    public void OnDrag(PointerEventData e)
    {
        if (!dragging) return;
        float delta = Mathf.DeltaAngle(startPointerAngle, PointerAngle(e));
        wheelAngle = Mathf.Clamp(startWheelAngle + delta, -MaxWheelAngle, MaxWheelAngle);
        Apply();
    }
    public void OnPointerUp(PointerEventData e) { dragging = false; }

    void OnDisable() { dragging = false; wheelAngle = 0; MobileControls.WheelSteer = 0; }

    void Update()
    {
        if (dragging) return;
        // Spring return to centre, like a real steering wheel.
        if (Mathf.Abs(wheelAngle) > 0.1f)
        {
            wheelAngle = Mathf.MoveTowards(wheelAngle, 0f, 260f * Time.deltaTime);
            Apply();
        }
    }
    void Apply()
    {
        MobileControls.WheelSteer = wheelAngle / MaxWheelAngle;
        if (wheelVisual) wheelVisual.localRotation = Quaternion.Euler(0, 0, -wheelAngle);
    }
}
