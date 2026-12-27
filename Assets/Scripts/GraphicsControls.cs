using UnityEngine;
using UnityEngine.UI;

// Runtime graphics menu, built under the HUD's safe-area root.
public class GraphicsControls : MonoBehaviour
{
    CinematicRenderer rendererSettings;
    GameObject panel;
    Text qualityLabel, weatherLabel;
    static readonly Color ButtonColor=new Color(.12f,.23f,.32f,.96f);
    public static void Build(Transform root)
    {
        var go=new GameObject("Graphics controls",typeof(RectTransform));
        go.transform.SetParent(root,false);
        var rect=(RectTransform)go.transform;
        rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        var controls=go.AddComponent<GraphicsControls>();
        controls.Init(root);
    }
    void Init(Transform root)
    {
        rendererSettings=Camera.main?Camera.main.GetComponent<CinematicRenderer>():null;
        var open=HUD.MakeButton(transform,"GRAPHICS",new Vector2(1,1),new Vector2(-155,-287),
            new Vector2(280,88),ButtonColor,32);
        open.onClick.AddListener(()=>panel.SetActive(!panel.activeSelf));
        panel=new GameObject("Graphics settings",typeof(RectTransform),typeof(Image));
        panel.transform.SetParent(root,false);
        var rect=(RectTransform)panel.transform;
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.sizeDelta=new Vector2(640,430);
        panel.GetComponent<Image>().color=new Color(.035f,.06f,.085f,.98f);
        var title=HUD.MakeText(rect,"GRAPHICS SETTINGS",38,new Vector2(.5f,.5f),new Vector2(0,158),Color.white);
        title.alignment=TextAnchor.MiddleCenter;
        var quality=HUD.MakeButton(rect,"",new Vector2(.5f,.5f),new Vector2(0,55),new Vector2(500,80),ButtonColor,32);
        qualityLabel=quality.GetComponentInChildren<Text>();
        quality.onClick.AddListener(()=>{
            if(!rendererSettings) return;
            rendererSettings.SetQuality((CinematicRenderer.Preset)(((int)rendererSettings.Quality+1)%4));
            Refresh();
        });
        var weather=HUD.MakeButton(rect,"",new Vector2(.5f,.5f),new Vector2(0,-40),new Vector2(500,80),ButtonColor,32);
        weatherLabel=weather.GetComponentInChildren<Text>();
        weather.onClick.AddListener(()=>{
            if(!rendererSettings) return;
            if(rendererSettings.Automatic)
            {
                rendererSettings.SetAutomatic(false);
                rendererSettings.SetWeather(CinematicRenderer.Weather.Day);
            }
            else if(rendererSettings.Conditions==CinematicRenderer.Weather.Fog)
                rendererSettings.SetAutomatic(true);
            else rendererSettings.SetWeather((CinematicRenderer.Weather)((int)rendererSettings.Conditions+1));
            Refresh();
        });
        HUD.MakeButton(rect,"CLOSE",new Vector2(.5f,.5f),new Vector2(0,-143),
            new Vector2(240,70),ButtonColor,30).onClick.AddListener(()=>panel.SetActive(false));
        Refresh(); panel.SetActive(false);
    }
    void Refresh()
    {
        qualityLabel.text="Quality: "+(rendererSettings?rendererSettings.Quality.ToString():"Unavailable");
        weatherLabel.text="Weather: "+(rendererSettings?(rendererSettings.Automatic?"Auto":rendererSettings.Conditions.ToString()):"Unavailable");
    }
}
