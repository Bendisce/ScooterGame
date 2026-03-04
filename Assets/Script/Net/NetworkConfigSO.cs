using UnityEngine;

namespace ScooterGame.Net
{
    /// <summary>
    /// Basit ağ yapılandırması. Photon AppId ve bölge kodu dahil edilir.
    /// Fusion kuruluysa AppId genellikle PhotonAppSettings üzerinden gelir; burada bölge/oda adı gibi değerleri tutarız.
    /// </summary>
    [CreateAssetMenu(fileName = "NetworkConfig", menuName = "ScooterGame/Network Config", order = 10)]
    public class NetworkConfigSO : ScriptableObject
    {
        [Header("Photon Cloud")]
        [Tooltip("Photon Dashboard'dan alınan Fusion AppId (opsiyonel; Fusion kuruluysa PhotonAppSettings kullanılır)")]
        public string photonAppId = "";

        [Tooltip("Photon bölge kodu. Türkiye: 'tr'. Uygun değilse 'eu' veya en yakın bölgeyi kullanın.")]
        public string regionCode = "tr";

        [Header("Oda")]
        [Tooltip("Varsayılan oda adı (test için). Üretimde rastgele/oda kodu kullanın.")]
        public string defaultRoomName = "scootergame";
    }
}
