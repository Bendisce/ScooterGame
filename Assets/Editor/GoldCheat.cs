using UnityEngine;
using UnityEditor;

public static class GoldCheat
{
    [MenuItem("Tools/Cheat/Set Gold 500K (Test)")]
    public static void SetGold900K()
    {
        PlayerPrefs.SetInt("Player_Gold", 500000);
        PlayerPrefs.Save();
        Debug.Log("[Cheat] Altın 500.000 yapıldı! (Deneme sürümü)");
    }

    [MenuItem("Tools/Cheat/Reset Gold to 0")]
    public static void ResetGold()
    {
        PlayerPrefs.SetInt("Player_Gold", 0);
        PlayerPrefs.Save();
        Debug.Log("[Cheat] Altın sıfırlandı!");
    }
}
