using System;
using UnityEngine;

[Serializable] public class LatLng { public double lat; public double lng; }
[Serializable] public class RoadDef { public string name; public float width; public LatLng[] points; public long[] nodes; public int oneway; }
[Serializable] public class BuildingDef { public float height; public string kind; public string name; public LatLng[] points; }
[Serializable] public class PoiDef { public string name; public string kind; public double lat; public double lng; }
[Serializable] public class AreaDef { public string name; public double lat; public double lng; }
[Serializable] public class StationDef { public string name; public double lat; public double lng; }
[Serializable] public class RoadNetwork { public bool isOsm; public string note; public double originLat; public double originLng; public float worldScale; public RoadDef[] roads; public AreaDef[] areas; public BuildingDef[] buildings; public StationDef[] stations; public PoiDef[] pois; }

public static class GeoConvert
{
    public static Vector3 ToWorld(double lat, double lng, RoadNetwork net)
    {
        double x = (lng - net.originLng) * 111320.0 * Math.Cos(net.originLat * Math.PI / 180.0);
        double z = (lat - net.originLat) * 110540.0;
        return new Vector3((float)(x * net.worldScale), 0f, (float)(z * net.worldScale));
    }
}


