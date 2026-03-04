# Online Multiplayer (Photon Fusion)

Bu proje internet üzerinden (WAN) oyun için Photon Fusion kullanacak şekilde hazırlanmaktadır.

## 1) Fusion kurulumu
- Photon Dashboard: Yeni Fusion uygulaması oluşturun ve AppId alın.
- Unity: Photon Fusion paketini import edin (Asset Store veya Photon'un yönergeleri).
- AppId & Bölge: Fusion ile gelen `PhotonAppSettings` üzerinden AppId girin ve bölgeyi seçin.
  - Türkiye için bölge kodu genellikle `tr`'dir. Planınızda yoksa `eu` (Avrupa) tavsiye edilir.

## 2) Scripting Define Symbol
- Project Settings > Player > Scripting Define Symbols içine `USE_PHOTON_FUSION` ekleyin.
  - Bu sembol, Fusion kurulu olduğunda ağ kodunun derlenmesini sağlar.

## 3) Network Config (opsiyonel)
- Assets > Create > ScooterGame > Network Config ile bir `NetworkConfig` asset oluşturabilirsiniz.
- Region/oda adı gibi değerleri burada saklayabilirsiniz. AppId normalde Fusion'ın `PhotonAppSettings`'inden gelir.

## 4) Başlatma (Host/Client)
- `NetworkBootstrap` bileşenini sahnedeki bir GameObject'e ekleyin (ör. `GameRoot`).
- UI butonlarından `StartHost()` ve `StartClient()` metodlarına bağlayın.
- Oda adı test için `scootergame`; üretimde rastgele/oda kodu önerilir.

## 5) Sonraki adımlar
- Network player prefab (NetworkObject + ScooterController entegrasyonu)
- Server-authoritative hareket ve skor/powerup senkronizasyonu
- Oda/maç akış UI (Room code, quick play)
- WAN testleri (farklı cihaz ve ağlarda)
