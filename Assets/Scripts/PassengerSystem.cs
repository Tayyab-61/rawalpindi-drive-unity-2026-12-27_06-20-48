using UnityEngine;

public class PassengerSystem : MonoBehaviour
{
    public enum State { Idle, Offered, ToPickup, ToDestination }
    public State Current;
    public bool IsOnline;
    public int OfferFare;
    public string FromArea="", ToArea="";
    Vector3 pickup,destination;
    GameObject passengerObj,marker;
    CityGenerator city;
    float timer;
    public void Init(CityGenerator c) { city=c; }
    void Update()
    {
        if(IsOnline && Current==State.Idle)
        {
            timer-=Time.deltaTime;
            if(timer<=0) NewOffer();
        }
        var player=GameManager.Instance?GameManager.Instance.Player:null;
        if(!player) return;
        // On foot: ride state is preserved but pickup/drop-off cannot
        // trigger until the player is back in the vehicle.
        if(GameManager.Instance.OnFoot) return;
        float speed=player.GetComponent<Rigidbody>().linearVelocity.magnitude*3.6f;
        if(Current==State.ToPickup && Vector3.Distance(player.transform.position,pickup)<7 && speed<8)
        {
            Current=State.ToDestination;
            MoveMarker(destination,Color.green);
            if(passengerObj) Destroy(passengerObj);
            HUD.Instance?.ShowMessage("Passenger picked up. Follow the route to drop-off.");
            SoundManager.Instance?.Beep(990);
        }
        else if(Current==State.ToDestination && Vector3.Distance(player.transform.position,destination)<8 && speed<8)
            CompleteRide();
    }
    string PlaceName(Vector3 p)
    {
        var nav=GameManager.Instance.Navigation;
        string area=nav.AreaAt(p);
        return area=="Rawalpindi"?nav.Planner.RoadName(p):area+" · "+nav.Planner.RoadName(p);
    }
    void NewOffer()
    {
        var gm=GameManager.Instance;
        if(!city || !gm || !gm.Player || gm.Navigation?.Planner==null) { timer=3; return; }
        var planner=gm.Navigation.Planner;
        var path=new System.Collections.Generic.List<Vector3>();
        bool found=false;
        for(int i=0;i<20;i++)
        {
            pickup=city.RandomRoadPointNear(gm.Player.transform.position,120,400);
            destination=city.RandomRoadPointNear(pickup,220,650);
            if(planner.Route(gm.Player.transform.position,pickup,path) &&
               planner.Route(pickup,destination,path) && path.Count>1) { found=true; break; }
        }
        if(!found) { timer=5; return; }
        OfferFare=Mathf.RoundToInt(150+Vector3.Distance(pickup,destination)*.25f);
        FromArea=PlaceName(pickup); ToArea=PlaceName(destination);
        Current=State.Offered;
        HUD.Instance?.ShowOffer(FromArea,ToArea,OfferFare);
    }
    public void Accept()
    {
        if(Current!=State.Offered) return;
        Current=State.ToPickup;
        passengerObj=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        passengerObj.name="Passenger";
        passengerObj.transform.position=pickup+Vector3.up;
        Destroy(passengerObj.GetComponent<Collider>());
        passengerObj.GetComponent<Renderer>().sharedMaterial=MatHelper.Mat(new Color(.9f,.5f,.1f));
        MoveMarker(pickup,Color.yellow);
        HUD.Instance?.HideOffer();
        HUD.Instance?.ShowMessage("Pickup: "+FromArea);
    }
    public void Counter()
    {
        if(Current!=State.Offered) return;
        if(Random.value<.5f)
        {
            OfferFare=Mathf.RoundToInt(OfferFare*1.2f);
            Accept();
        }
        else HUD.Instance?.ShowMessage("Passenger declined the higher fare.");
    }
    public void ToggleOnline()
    {
        if(GameManager.Instance && GameManager.Instance.OnFoot)
        {
            HUD.Instance?.ShowMessage("Enter your vehicle first, then GO ONLINE.");
            return;
        }
        IsOnline=!IsOnline; timer=1.5f;
        if(!IsOnline && Current==State.Offered){Current=State.Idle; HUD.Instance?.HideOffer();}
        HUD.Instance?.ShowMessage(IsOnline?"Online. Waiting for a ride.":"You are offline.");
    }
    public void Decline(){Current=State.Idle;timer=4;HUD.Instance?.HideOffer();}
    void MoveMarker(Vector3 pos,Color color)
    {
        if(marker) Destroy(marker);
        marker=new GameObject("GPS destination");
        marker.transform.position=pos+Vector3.up*.35f;
        var line=marker.AddComponent<LineRenderer>();
        line.useWorldSpace=false; line.loop=true; line.positionCount=48;
        line.startWidth=line.endWidth=.22f;
        line.sharedMaterial=MatHelper.Transparent(color,1);
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI*2/48;
            line.SetPosition(i,new Vector3(Mathf.Cos(a)*2.3f,0,Mathf.Sin(a)*2.3f));
        }
        marker.AddComponent<TargetBeacon>().Init(Current==State.ToPickup?"PICKUP":"DROP-OFF",color);
    }
    void CompleteRide()
    {
        SaveSystem.Cash+=OfferFare; SaveSystem.XP+=25;
        SaveSystem.Rating+=Random.value<.8f?.02f:-.05f;
        HUD.Instance?.ShowMessage("Ride complete! Earned Rs "+OfferFare);
        SoundManager.Instance?.Cash();
        if(marker) Destroy(marker);
        if(passengerObj) Destroy(passengerObj);
        Current=State.Idle; timer=5;
        HUD.Instance?.RefreshStats();
    }
    public Vector3 TargetPoint=>Current==State.ToPickup?pickup:destination;
    public bool HasTarget=>Current==State.ToPickup || Current==State.ToDestination;
}


