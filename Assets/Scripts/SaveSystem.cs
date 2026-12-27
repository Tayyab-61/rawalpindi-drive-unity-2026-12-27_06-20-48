using UnityEngine;
public static class SaveSystem
{
    public static int Cash { get => PlayerPrefs.GetInt("cash", 5000); set { PlayerPrefs.SetInt("cash", value); PlayerPrefs.Save(); } }
    public static int XP { get => PlayerPrefs.GetInt("xp", 0); set { PlayerPrefs.SetInt("xp", value); PlayerPrefs.Save(); } }
    public static float Rating { get => PlayerPrefs.GetFloat("rating", 4.5f); set { PlayerPrefs.SetFloat("rating", Mathf.Clamp(value,1f,5f)); PlayerPrefs.Save(); } }
    public static bool Unlocked(string id, int price) => price <= 0 || PlayerPrefs.GetInt("unlock_" + id, 0) == 1;
    public static void Unlock(string id) { PlayerPrefs.SetInt("unlock_" + id, 1); PlayerPrefs.Save(); }
}
