using System.Collections.Generic;
using UnityEngine;

public class NavigationSystem : MonoBehaviour
{
    public RoadNavigator Planner { get; private set; }
    public readonly List<Vector3> Route = new List<Vector3>();
    public string Area { get; private set; } = "Rawalpindi";
    public string CurrentRoad { get; private set; } = "";
    public string Instruction { get; private set; } = "";
    public float Remaining { get; private set; }
    public bool RouteAvailable { get; private set; }
    RoadNetwork network;
    float nextRoute, nextArea;
    Vector3 lastTarget;
    string pendingArea=""; int areaSamples;
    bool hadTarget;
    public void Init(CityGenerator city)
    {
        network=city.Network;
        Planner=new RoadNavigator(network);
    }
    public string AreaAt(Vector3 p)
    {
        string name="Rawalpindi"; float best=300f*300f;
        if(network?.areas==null) return name;
        foreach(var a in network.areas)
        {
            float d=(GeoConvert.ToWorld(a.lat,a.lng,network)-p).sqrMagnitude;
            if(d<best){best=d;name=a.name;}
        }
        return name;
    }
    void Update()
    {
        var gm=GameManager.Instance;
        if(!gm || !gm.Player || Planner==null) return;
        Vector3 pos=gm.Player.transform.position; pos.y=0;
        if(Time.time>=nextArea)
        {
            nextArea=Time.time+1;
            // HUD par asal road ka naam (OSM name, 1 unit = 1 metre scale).
            string road=Planner.RoadName(pos);
            CurrentRoad=road=="Unnamed road"?"":road;
            string area=AreaAt(pos);
            if(area==pendingArea) areaSamples++; else {pendingArea=area;areaSamples=1;}
            if(area!=Area && (Area=="Rawalpindi" || areaSamples>=2))
            {
                Area=area;
                HUD.Instance?.ShowArea(area);
            }
        }
        bool active=gm.Passengers && gm.Passengers.HasTarget;
        Vector3 target=active?gm.Passengers.TargetPoint:Vector3.zero;
        if(!active)
        {
            Route.Clear(); RouteAvailable=false; Instruction=""; Remaining=0; hadTarget=false;
            return;
        }
        if(Time.time<nextRoute && hadTarget && (target-lastTarget).sqrMagnitude<1) return;
        nextRoute=Time.time+1.5f; hadTarget=true; lastTarget=target;
        RouteAvailable=Planner.Route(pos,target,Route);
        Remaining=0;
        if(!RouteAvailable){Instruction="No connected route";return;}
        for(int i=1;i<Route.Count;i++) Remaining+=Vector3.Distance(Route[i-1],Route[i]);
        Instruction="Continue on "+Planner.RoadName(pos);
        float distance=0;
        for(int i=1;i+1<Route.Count;i++)
        {
            distance+=Vector3.Distance(Route[i-1],Route[i]);
            Vector3 a=Route[i]-Route[i-1],b=Route[i+1]-Route[i];
            if(a.sqrMagnitude<.01f || b.sqrMagnitude<.01f) continue;
            float angle=Vector3.SignedAngle(a,b,Vector3.up);
            if(Mathf.Abs(angle)<28 || distance<5) continue;
            Instruction=(angle>0?"Turn right":"Turn left")+" in "+Mathf.RoundToInt(distance)+" m";
            break;
        }
    }
}

