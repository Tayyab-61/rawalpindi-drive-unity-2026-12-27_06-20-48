using UnityEngine;
using UnityEngine.UI;
public class VehicleSelectUI : MonoBehaviour
{
    GameObject panel;
    void Start()
    {
        var canvas = HUD.MakeCanvas(); panel = new GameObject("VehicleSelect"); panel.transform.SetParent(UIStyle.SafeRoot(canvas), false);
        var img = panel.AddComponent<Image>(); img.color = new Color(0.05f,0.08f,0.14f,0.96f);
        var rt = panel.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var title = HUD.MakeText(panel.transform, "RAWALPINDI DRIVE 3D\nChoose your vehicle", 64, new Vector2(0.5f,1), new Vector2(0,-130), Color.white);
        title.alignment = TextAnchor.MiddleCenter;
        var list = VehicleCatalog.All;
        for (int i = 0; i < list.Length; i++)
        {
            var p = list[i]; int col = i % 4, row = i / 4;
            bool unlocked = SaveSystem.Unlocked(p.id, p.price);
            string label = p.displayName + "\n" + p.topSpeedKmh + " km/h" + (unlocked ? "" : "\nRs " + p.price.ToString("N0"));
            var b = HUD.MakeButton(panel.transform, label, new Vector2(0.5f,0.5f),
                new Vector2(-660 + col * 440, 130 - row * 285), new Vector2(410, 230),
                unlocked ? new Color(0.12f,0.35f,0.6f) : new Color(0.35f,0.3f,0.2f), 36);
            var captured = p;
            b.onClick.AddListener(() =>
            {
                if (!SaveSystem.Unlocked(captured.id, captured.price))
                {
                    if (SaveSystem.Cash >= captured.price) { SaveSystem.Cash -= captured.price; SaveSystem.Unlock(captured.id); }
                    else { HUD.Instance?.ShowMessage("Not enough cash. Complete rides to earn more."); return; }
                }
                panel.SetActive(false); GameManager.Instance.StartDriving(captured);
            });
        }
        var hint = HUD.MakeText(panel.transform, "PC test: WASD drive, Space handbrake. Mobile: on-screen buttons.", 34, new Vector2(0.5f,0), new Vector2(0,70), Color.gray);
        hint.alignment = TextAnchor.MiddleCenter;
    }
}

