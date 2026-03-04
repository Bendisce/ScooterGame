# Proje Adı: [HENÜZ BELİRLENMEDİ] - "Online Scooter Racer" (v2)

## 1. 🎯 Proje Özeti (High-Concept)

* **Tür:** 1v1 Online, Arcade, Sonsuz Koşu (Endless Runner)
* **Platform:** Mobil
* **Temel Fikir:** *Traffic Racer* mekaniklerini, dinamik harita ve "Tek Teker" (Wheelie) risk/ödül sistemiyle birleştiren, 2 dakikalık hızlı skor savaşları.

## 2. 🕹️ Temel Oynanış Döngüsü (Core Gameplay Loop)

1.  **Maç Tipi:** "Skor Savaşı" (Score Attack).
2.  **Kazanma Koşulu:** 120 saniye (2 dakika) sonunda en yüksek puana sahip olan oyuncu kazanır.
3.  **Temel Mekanikler:**
    * **Makas (Near-Miss):** AI trafiğinin yanından sıyrılmak temel puanı kazandırır.
    * **Tek Teker (Wheelie):** Risk/Ödül.
        * **Risk:** Manevra kabiliyeti (sağa/sola dönüş hızı) ciddi şekilde azalır.
        * **Ödül:** Aktifken kazanılan tüm "Makas" puanları bir çarpanla (örn: 2x) artar.
4.  **Oyuncu Etkileşimi:** "Hayalet Mod" (Ghost Mode). Oyuncular birbirlerinin içinden geçer, fiziksel çarpışma/sabotaj yoktur.

### 🚨 Kaza Mekaniği (Çarpışma Cezası)

* AI trafiğe çarpmak oyunu **bitirmez**.
* Kombine ceza uygulanır (Seçenek C):
    1.  **Puan Cezası:** Anında `X` puan silinir.
    2.  **Zaman Cezası:** Oyuncu `X` saniye (örn: 3sn) durur, bu sürede puan kazanamaz.
* **Geri Dönüş (Respawn):** Ceza bitiminde, oyuncu rekabeti korumak için rakibinin *hemen arkasında* (veya yanında) tekrar başlar.

### 🎁 Toplanabilir Bonuslar (Power-ups)

* **Kalkan:** Tek seferlik çarpmayı engeller (cezayı iptal eder).
* **Mıknatıs:** Yakındaki puanları/paraları otomatik olarak çeker.
* **Puan Çarpanı:** Kısa süreliğine kazanılan tüm puanları `X` ile çarpar (Tek Teker mekaniği ile birleşebilir).

## 3. 🗺️ Harita ve Teknik Mimari

* **Stil:** Düşük Poligon (Low-Poly). (Mevcut *POLYGON - Sampler Pack* varlığı kullanılacak).
* **Temel Mimari:** "Koşu Bandı İllüzyonu" (Treadmill Illusion).
    * **Oyuncu:** Z ekseninde (ileri/geri) sabit durur. Sadece X ekseninde (sağa/sola) hareket eder.
    * **Dünya:** Yol, çevre objeleri ve AI trafik, oyuncuya doğru (geriye) akar.
* **Harita Akışı:** Harita *mesafeye* göre değil, **zamana** göre değişir.
    * **00:00 - 00:45:** Şehir (City) teması.
    * **00:45 - 01:30:** Kış (Winter) teması.
    * **01:30 - 02:00:** Köy (Village) teması.

## 4. 🌐 Online (Networking)

* **Altyapı:** Photon PUN 2 (Önerilen).
* **Trafik Senkronizasyonu:** AI trafiği ağ üzerinden senkronize **edilmeyecek**. Maç başında her iki oyuncuya da aynı "Random Seed" (Rastgele Tohum) verilecek, böylece ikisi de %100 aynı trafik akışını lokal olarak üretecek.
* **Senkronize Edilen Veri:** Sadece oyuncuların pozisyonu (X ekseni) ve anlık skorları.

## 5. 🔩 Meta-Oyun (Garaj & İlerleme)

* Oyuncular, maçlardan "Para" (veya "Parça") kazanır.
* Bu birimle garajda kalıcı yükseltmeler yaparlar:
    * **Motor:** Scooter'ın temel hızını/hızlanmasını belirler.
    * **Manevra:** Normal sağa/sola geçiş hızını arttırır.
    * **Denge:** 'Tek Teker' (Wheelie) sırasındaki yavaşlayan manevra hızını iyileştirir (riski azaltır).
    * **Kozmetik:** Yeni scooter modelleri, boyalar, sürücü kıyafetleri.

## 6. 📱 Kontroller & UI (Arayüz)

### Ekrandaki Göstergeler (UI)

* **Zamanlayıcı:** (Geri sayım, örn: 120sn)
* **Benim Puanım:**
* **Rakip Puanı:**

### Ekrandaki Butonlar (Kontroller)

* **Sol Yön Butonu**
* **Sağ Yön Butonu**
* **'Tek Teker' Butonu** (Basılı tutma mekaniği)

### ✅ Karar: Gaz Butonu (Throttle)

* **Karar:** Otomatik Hızlanma (Gaz Butonu **YOK**).
* **Gerekçe:** "Gaz Butonu" konusundaki kararsızlığın çok doğru. Mobil ekranda (Sol, Sağ, Tek Teker) zaten 3 ana etkileşim alanı var. 4. bir 'Gaz' butonu ekranı çok kalabalıklaştırır ve anlık karar vermeyi zorlaştırır.
* **Çözüm:** Scooter, *Subway Surfers* gibi **otomatik olarak hızlanır**. Oyuncunun 'hız' üzerindeki yegane kontrolü, Garaj'da yaptığı 'Motor' yükseltmesidir. Bu, oyunu daha akıcı ve arcade yapar.