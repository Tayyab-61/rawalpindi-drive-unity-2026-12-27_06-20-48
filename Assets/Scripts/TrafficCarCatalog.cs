using UnityEngine;

// References keep the imported models and their atlas in Android builds.
public class TrafficCarCatalog : ScriptableObject
{
    public GameObject[] models;
    public Texture2D atlas;
}
