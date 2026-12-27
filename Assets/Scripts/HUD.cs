using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
// All UI built in code: HUD, steering wheel / buttons / tilt controls,
// camera button, control-scheme setting, ride offer panel. Landscape layout.
public class HUD : MonoBehaviour
{
    public static HUD Instance;
    Text stats, speedText, message, compass; GameObject offerPanel; Text offerText;
    GameObject steerBtnL, steerBtnR, wheelObj; Text controlLabel;
    GameObject gasBtn, brakeBtn, handBtn, joystickObj, runBtn;
    Text enterExitLabel;
    float msgTimer; CanvasGroup areaBanner; Text areaText; float areaTimer;
    public static Canvas MakeCanvas()
    {
        if (!FindAnyObjectByType<EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
        var go = new GameObject("Canvas"); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f; // 16:9, 16:10 aur mobile sab par fit
        go.AddComponent<GraphicRaycaster>(); return c;
    }
    public static Text MakeText(Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Color col)
    {
        var go = new GameObject("Text"); go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>(); t.text = text; t.fontSize = size; t.color = col;
        var font = MatHelper.BuiltinFont(); if (font) t.font = font;
        t.raycastTarget = false;
        var shadow = go.AddComponent<Shadow>(); shadow.effectColor = new Color(0,0,0,0.85f); shadow.effectDistance = new Vector2(2,-2);
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900, 120);
        return t;
    }
    public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color col, int fontSize = 40)
    {
        var go = new GameObject("Btn_" + label); go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>(); img.sprite = UIStyle.Button(); img.color = col;
        var b = go.AddComponent<Button>();
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var t = MakeText(go.transform, label, fontSize, new Vector2(0.5f,0.5f), Vector2.zero, Color.white);
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.GetComponent<RectTransform>().sizeDelta = size;
        return b;
    }
    void Awake()
    {
        Instance = this; var canvas = MakeCanvas(); var root = UIStyle.SafeRoot(canvas);
        stats = MakeText(root, "", 40, new Vector2(0,1), new Vector2(450,-52), Color.white); stats.GetComponent<RectTransform>().sizeDelta = new Vector2(880,70);
        compass = MakeText(root, "", 30, new Vector2(0.5f,1), new Vector2(0,-75), Color.yellow); compass.alignment = TextAnchor.MiddleCenter; compass.rectTransform.sizeDelta=new Vector2(900,150);
        speedText = MakeText(root, "0 km/h", 56, new Vector2(1,0), new Vector2(-330,430), Color.white); speedText.alignment = TextAnchor.MiddleCenter; speedText.GetComponent<RectTransform>().sizeDelta = new Vector2(300,130);
        message = MakeText(root, "", 40, new Vector2(0.5f,1), new Vector2(0,-255), Color.white); message.alignment = TextAnchor.MiddleCenter;
        // Mobile controls: hold buttons
        steerBtnL = HoldButton(root, "<", new Vector2(0,0), new Vector2(130,150), v => MobileControls.Steer = v ? -1 : 0);
        steerBtnR = HoldButton(root, ">", new Vector2(0,0), new Vector2(340,150), v => MobileControls.Steer = v ? 1 : 0);
        // On-screen steering wheel (default scheme), drag kar ke ghumao
        wheelObj = SteeringWheelUI.Build(root).gameObject;
        gasBtn = HoldButton(root, "GAS", new Vector2(1,0), new Vector2(-125,300), v => MobileControls.Throttle = v ? 1 : 0);
        brakeBtn = HoldButton(root, "BRAKE", new Vector2(1,0), new Vector2(-125,125), v => MobileControls.Brake = v);
        handBtn = HoldButton(root, "HAND\nBRAKE", new Vector2(1,0), new Vector2(-330,125), v => MobileControls.Handbrake = v);
        var onlineBtn = MakeButton(root, "GO ONLINE", new Vector2(0,1), new Vector2(205,-145), new Vector2(340,100), new Color(0.05f,0.55f,0.2f,0.9f));
        onlineBtn.onClick.AddListener(() => { var p = GameManager.Instance.Passengers; p.ToggleOnline(); onlineBtn.GetComponentInChildren<Text>().text = p.IsOnline ? "GO OFFLINE" : "GO ONLINE"; });
        var horn = MakeButton(root, "HORN", new Vector2(0,1), new Vector2(115,-270), new Vector2(170,95), new Color(0.2f,0.2f,0.25f,0.8f));
        horn.onClick.AddListener(() => SoundManager.Instance?.Horn());
        // Camera mode button (Front / Chase / Hood / Cockpit) - C key bhi hai
        // RESET CAR: gaari phans jaye to ek tap par road par seedhi (R key bhi hai)
        var resetBtn = MakeButton(root, "RESET CAR", new Vector2(0,1), new Vector2(330,-270), new Vector2(240,95), new Color(0.75f,0.35f,0.08f,0.92f), 36);
        resetBtn.onClick.AddListener(() => GameManager.Instance?.ResetCar());
        // ENTER / EXIT vehicle (F key bhi hai). GO ONLINE ke neeche, HORN/RESET
        // wali row ke baad — kisi button se overlap nahi karta.
        var enterBtn = MakeButton(root, "EXIT VEHICLE", new Vector2(0,1), new Vector2(205,-388), new Vector2(340,95), new Color(0.45f,0.18f,0.55f,0.92f), 36);
        enterExitLabel = enterBtn.GetComponentInChildren<Text>();
        enterBtn.onClick.AddListener(() => GameManager.Instance?.ToggleEnterExit());
        // On-foot joystick + RUN (sirf paidal mode mein dikhte hain).
        joystickObj = WalkJoystick.Build(root);
        runBtn = HoldButton(root, "RUN", new Vector2(1,0), new Vector2(-125,220), v => MobileControls.Run = v);
        var camBtn = MakeButton(root, "CAM", new Vector2(1,1), new Vector2(-125,-82), new Vector2(200,88), new Color(0.15f,0.3f,0.55f,0.85f));
        camBtn.onClick.AddListener(() => GameManager.Instance.CycleCamera());
        // Steering scheme setting: STEERING WHEEL / BUTTONS / TILT (saved)
        var ctrlBtn = MakeButton(root, "", new Vector2(1,1), new Vector2(-155,-185), new Vector2(280,88), new Color(0.25f,0.25f,0.3f,0.85f));
        controlLabel = ctrlBtn.GetComponentInChildren<Text>(); controlLabel.fontSize = 32;
        ctrlBtn.onClick.AddListener(() =>
        {
            var next = (ControlScheme)(((int)MobileControls.Scheme + 1) % 3);
            MobileControls.SetScheme(next);
            ApplyControlScheme();
            ShowMessage("Steering: " + MobileControls.SchemeName);
        });
        ApplyControlScheme();
        RefreshMode();
        // Offer panel
        offerPanel = new GameObject("OfferPanel"); offerPanel.transform.SetParent(root, false);
        var img = offerPanel.AddComponent<Image>(); img.color = new Color(0,0,0,0.75f);
        var rt = offerPanel.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f,0.5f); rt.sizeDelta = new Vector2(900,420);
        offerText = MakeText(offerPanel.transform, "", 44, new Vector2(0.5f,0.5f), new Vector2(0,90), Color.white); offerText.alignment = TextAnchor.MiddleCenter;
        MakeButton(offerPanel.transform, "ACCEPT", new Vector2(0.5f,0.5f), new Vector2(-280,-110), new Vector2(240,110), new Color(0.1f,0.6f,0.2f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Accept());
        MakeButton(offerPanel.transform, "COUNTER +20%", new Vector2(0.5f,0.5f), new Vector2(0,-110), new Vector2(280,110), new Color(0.8f,0.55f,0.1f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Counter());
        MakeButton(offerPanel.transform, "DECLINE", new Vector2(0.5f,0.5f), new Vector2(290,-110), new Vector2(240,110), new Color(0.65f,0.15f,0.15f))
            .onClick.AddListener(() => GameManager.Instance.Passengers.Decline());
        offerPanel.SetActive(false); RefreshStats();
        var banner=new GameObject("Area announcement",typeof(RectTransform),typeof(CanvasGroup));
        banner.transform.SetParent(root,false);
        var br=(RectTransform)banner.transform;
        br.anchorMin=br.anchorMax=new Vector2(.5f,.5f); br.sizeDelta=new Vector2(800,120);
        areaBanner=banner.GetComponent<CanvasGroup>(); areaBanner.blocksRaycasts=false; areaBanner.alpha=0;
        areaText=MakeText(banner.transform,"",64,new Vector2(.5f,.5f),Vector2.zero,Color.white);
        areaText.alignment=TextAnchor.MiddleCenter;
        NavigationHUD.Build(root);
        GraphicsControls.Build(root);
    }
    GameObject HoldButton(Transform root, string label, Vector2 anchor, Vector2 pos, System.Action<bool> set)
    {
        var b = MakeButton(root, label, anchor, pos, new Vector2(185,145), new Color(0,0,0,0.45f), 36);
        var release = b.gameObject.AddComponent<HoldRelease>(); release.release = () => set(false);
        var trig = b.gameObject.AddComponent<EventTrigger>();
        var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown }; down.callback.AddListener(_ => set(true));
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp }; up.callback.AddListener(_ => set(false));
        trig.triggers.Add(down); trig.triggers.Add(up);
        return b.gameObject;
    }
    // Scheme ke hisab se wheel ya buttons dikhao; tilt par dono chhupao.
    public void ApplyControlScheme()
    {
        var scheme = MobileControls.Scheme;
        if (wheelObj) wheelObj.SetActive(scheme == ControlScheme.SteeringWheel);
        bool buttons = scheme == ControlScheme.Buttons;
        if (steerBtnL) steerBtnL.SetActive(buttons);
        if (steerBtnR) steerBtnR.SetActive(buttons);
        if (controlLabel) controlLabel.text = MobileControls.SchemeName;
    }
    // Driving controls vs on-foot controls. Called by PlayerOnFoot on every
    // mode change; safe before GameManager exists.
    public void RefreshMode()
    {
        bool onFoot = GameManager.Instance && GameManager.Instance.OnFoot;
        if (enterExitLabel) enterExitLabel.text = onFoot ? "ENTER VEHICLE" : "EXIT VEHICLE";
        if (joystickObj) joystickObj.SetActive(onFoot);
        if (runBtn) runBtn.SetActive(onFoot);
        if (gasBtn) gasBtn.SetActive(!onFoot);
        if (brakeBtn) brakeBtn.SetActive(!onFoot);
        if (handBtn) handBtn.SetActive(!onFoot);
        if (onFoot)
        {
            if (wheelObj) wheelObj.SetActive(false);
            if (steerBtnL) steerBtnL.SetActive(false);
            if (steerBtnR) steerBtnR.SetActive(false);
        }
        else ApplyControlScheme();
    }
    public void RefreshStats() { if (stats) stats.text = "Rs " + SaveSystem.Cash.ToString("N0") + "   XP " + SaveSystem.XP + "   Rating " + SaveSystem.Rating.ToString("0.0"); }
    public void ShowArea(string name)
    {
        if(!areaBanner || !areaText) return;
        areaText.text=name.ToUpperInvariant();
        areaTimer=3f; areaBanner.alpha=1;
    }
    public void ShowMessage(string m) { if (!message) return; message.text = m; msgTimer = 5f; }
    public void ShowOffer(string from, string to, int fare) { offerPanel.SetActive(true); offerText.text = "New Ride!\n" + from + "  ->  " + to + "\nFare: Rs " + fare; }
    public void HideOffer() => offerPanel.SetActive(false);
    void Update()
    {
        if(areaTimer>0)
        {
            areaTimer-=Time.deltaTime;
            if(areaBanner) areaBanner.alpha=Mathf.Clamp01(areaTimer*2);
        }
        if (msgTimer > 0) { msgTimer -= Time.deltaTime; if (msgTimer <= 0) message.text = ""; }
        var gm = GameManager.Instance; if (!gm || !gm.Player) return;
        float kmh = 0; int gear = 1;
        var vc = gm.Player.GetComponent<VehicleController>(); var bc = gm.Player.GetComponent<BikeController>();
        if (vc) { kmh = vc.SpeedKmh; gear = vc.Gear; } if (bc) { kmh = bc.SpeedKmh; gear = bc.Gear; }
        speedText.text = gm.OnFoot ? "ON FOOT\nF = vehicle"
            : Mathf.RoundToInt(kmh) + " km/h\nGear " + gear;
        var nav=gm.Navigation;
        string area=nav!=null?nav.Area:"Rawalpindi";
        if(gm.Passengers && gm.Passengers.HasTarget && nav!=null)
        {
            string phase=gm.Passengers.Current==PassengerSystem.State.ToPickup?"PICKUP":"DROP-OFF";
            string place=gm.Passengers.Current==PassengerSystem.State.ToPickup?gm.Passengers.FromArea:gm.Passengers.ToArea;
            string dist=nav.Remaining>=1000f?(nav.Remaining/1000f).ToString("0.0")+" km":Mathf.RoundToInt(nav.Remaining)+" m";
            compass.text=phase+"  |  "+(nav.RouteAvailable?dist:"Routing")+"\n"+place+"\n"+nav.Instruction;
        }
        else compass.text=area+(nav!=null && nav.CurrentRoad!=""?"  |  "+nav.CurrentRoad:"  |  Rawalpindi");
    }
}

public class HoldRelease : MonoBehaviour
{
    public System.Action release;
    void OnDisable() { release?.Invoke(); }
}





// Bottom-left virtual joystick for on-foot movement. Writes
// MobileControls.WalkX/WalkY in -1..1; knob follows the thumb.
public class WalkJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    RectTransform knob;
    const float Radius = 95f;

    public static GameObject Build(Transform root)
    {
        var go = new GameObject("WalkJoystick", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
        rt.anchoredPosition = new Vector2(245, 255);
        rt.sizeDelta = new Vector2(270, 270);
        var img = go.GetComponent<Image>();
        img.sprite = UIStyle.Button();
        img.color = new Color(0, 0, 0, 0.35f);
        var joy = go.AddComponent<WalkJoystick>();
        var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
        knobGo.transform.SetParent(go.transform, false);
        joy.knob = (RectTransform)knobGo.transform;
        joy.knob.anchorMin = joy.knob.anchorMax = new Vector2(0.5f, 0.5f);
        joy.knob.sizeDelta = new Vector2(110, 110);
        var knobImg = knobGo.GetComponent<Image>();
        knobImg.sprite = UIStyle.Button();
        knobImg.color = new Color(1, 1, 1, 0.55f);
        knobImg.raycastTarget = false;
        var label = HUD.MakeText(go.transform, "WALK", 30, new Vector2(0.5f, 0.5f),
            new Vector2(0, -165), Color.white);
        label.alignment = TextAnchor.MiddleCenter;
        go.SetActive(false);
        return go;
    }

    void SetFromEvent(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rt, e.position, e.pressEventCamera, out var local)) return;
        Vector2 v = Vector2.ClampMagnitude(local / Radius, 1f);
        MobileControls.WalkX = v.x;
        MobileControls.WalkY = v.y;
        if (knob) knob.anchoredPosition = v * Radius;
    }

    public void OnPointerDown(PointerEventData e) => SetFromEvent(e);
    public void OnDrag(PointerEventData e) => SetFromEvent(e);
    public void OnPointerUp(PointerEventData e)
    {
        MobileControls.WalkX = 0f;
        MobileControls.WalkY = 0f;
        if (knob) knob.anchoredPosition = Vector2.zero;
    }
    void OnDisable()
    {
        MobileControls.WalkX = 0f;
        MobileControls.WalkY = 0f;
        MobileControls.Run = false;
        if (knob) knob.anchoredPosition = Vector2.zero;
    }
}
