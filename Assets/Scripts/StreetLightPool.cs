using UnityEngine;

// Keep a small number of real lights near the player. The lamp meshes remain batched.
public class StreetLightPool : MonoBehaviour
{
    readonly Light[] lights=new Light[8];
    readonly int[] nearest=new int[8];
    readonly float[] distance=new float[8];
    CinematicRenderer settings;
    Material lenses;
    readonly Material[] signs=new Material[3];
    readonly Color[] signColors={new Color(.82f,.2f,.14f),new Color(.1f,.42f,.78f),new Color(.08f,.55f,.28f)};
    float next;
    public void Init(CinematicRenderer rendererSettings)
    {
        settings=rendererSettings;
        lenses=MatHelper.Emissive(new Color(1,.76f,.40f));
        for(int i=0;i<signs.Length;i++) signs[i]=OsmCityBuilder.ShopSignMaterial(signColors[i]);
        for(int i=0;i<lights.Length;i++)
        {
            var go=new GameObject("Streetlight pool");
            go.transform.SetParent(transform,false);
            go.transform.rotation=Quaternion.Euler(90,0,0);
            var l=go.AddComponent<Light>();
            l.type=LightType.Spot; l.range=19; l.spotAngle=105;
            l.color=new Color(1,.76f,.4f); l.intensity=3;
            l.shadows=LightShadows.None; l.enabled=false; lights[i]=l;
        }
    }
    void Update()
    {
        if(!settings || Time.time<next) return;
        next=Time.time+.75f;
        bool on=settings.Conditions!=CinematicRenderer.Weather.Day;
        if(lenses) lenses.SetColor("_EmissionColor",new Color(1,.76f,.40f)*(on?2.5f:.35f));
        for(int i=0;i<signs.Length;i++)
            if(signs[i]) signs[i].SetColor("_EmissionColor",signColors[i]*(on?3f:.12f));
        int count=!on?0:settings.Quality==CinematicRenderer.Preset.Ultra?8:
            settings.Quality==CinematicRenderer.Preset.High?4:settings.Quality==CinematicRenderer.Preset.Medium?2:0;
        for(int i=0;i<8;i++) { nearest[i]=-1; distance[i]=80*80; }
        var camera=Camera.main;
        if(count>0 && camera)
        {
            Vector3 pos=camera.transform.position;
            var points=OsmCityBuilder.LampPositions;
            for(int p=0;p<points.Count;p++)
            {
                float d=(points[p]-pos).sqrMagnitude;
                for(int i=0;i<count;i++)
                {
                    if(d>=distance[i]) continue;
                    for(int j=count-1;j>i;j--) { distance[j]=distance[j-1]; nearest[j]=nearest[j-1]; }
                    distance[i]=d; nearest[i]=p; break;
                }
            }
        }
        for(int i=0;i<lights.Length;i++)
        {
            if(!lights[i]) continue;
            lights[i].enabled=i<count && nearest[i]>=0;
            if(lights[i].enabled) lights[i].transform.position=OsmCityBuilder.LampPositions[nearest[i]];
        }
    }
}
