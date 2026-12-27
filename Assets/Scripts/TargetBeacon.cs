using UnityEngine;

// Only the active ride target receives a distance-scaled world label.
public class TargetBeacon : MonoBehaviour
{
    Transform label;
    public void Init(string text,Color color)
    {
        if(label) return;
        var go=new GameObject("Target label");
        go.transform.SetParent(transform,false); go.transform.localPosition=Vector3.up*4.4f;
        var mesh=go.AddComponent<TextMesh>();
        mesh.text=text; mesh.fontSize=64; mesh.characterSize=.12f;
        mesh.anchor=TextAnchor.MiddleCenter; mesh.alignment=TextAlignment.Center; mesh.color=color;
        var font=MatHelper.BuiltinFont();
        if(font){mesh.font=font;go.GetComponent<Renderer>().sharedMaterial=font.material;}
        label=go.transform;
        var postObject=new GameObject("Beacon post");
        postObject.transform.SetParent(transform,false);
        var post=postObject.AddComponent<LineRenderer>();
        post.useWorldSpace=false;post.positionCount=2;post.startWidth=.12f;post.endWidth=.08f;
        post.SetPosition(0,Vector3.zero);post.SetPosition(1,Vector3.up*4);
        post.sharedMaterial=MatHelper.Transparent(color,1);
    }
    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam || !label) return;
        Vector3 d=label.position-cam.transform.position;
        float distance=d.magnitude;
        if(distance>.01f) label.rotation=Quaternion.LookRotation(d);
        label.localScale=Vector3.one*Mathf.Clamp(distance/35f,1,3);
    }
}
