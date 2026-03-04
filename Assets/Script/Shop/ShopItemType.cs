namespace ScooterGame.Shop
{
    /// <summary>
    /// Mağaza ürün kategorileri
    /// </summary>
    public enum ShopItemType
    {
        // Ses kategorileri
        ScissorSound,      // Makas sesi
        EngineSound,       // Motor sesi
        HornSound,         // Korna sesi
        VoiceSound,        // Özel ses efektleri
        
        // Aksesuar kategorileri - her biri ayrı slot
        Helmet,            // Kask (baş)
        Cape,              // Pelerin (sırt)
        Bag,               // Çanta (sırt - pelerin ile aynı slot)
        Shield,            // Kalkan (sol el)
        Sword,             // Kılıç (sağ el)
        Axe,               // Balta (sağ el - kılıç ile aynı slot)
        
        // Güçlendirme kategorileri
        ShieldBoost,       // Kalkan güçlendirmesi
        GoldMultiplier,    // Altın çarpanı
        MagnetDuration,    // Mıknatıs süresi
        
        // Özel özellikler
        ShuffleMode,       // Rastgele ses çalar modu
        
        // Meme kategorisi
        MemePopup          // Makas atınca çıkan meme popup'ı
    }
    
    /// <summary>
    /// Aksesuar bağlama noktası kategorileri
    /// Aynı slot'taki aksesuarlardan sadece biri kuşanılabilir
    /// </summary>
    public enum AccessorySlot
    {
        None,           // Aksesuar değil
        Head,           // Baş (Kask)
        Back,           // Sırt (Pelerin veya Çanta)
        LeftHand,       // Sol el (Kalkan)
        RightHand       // Sağ el (Kılıç veya Balta)
    }
    
    /// <summary>
    /// Mağaza sekme kategorileri
    /// </summary>
    public enum ShopTabCategory
    {
        Sounds,      // Sesler sekmesi
        Accessories, // Aksesuarlar sekmesi
        PowerUps,    // Güçlendirmeler sekmesi
        Memes        // Meme'ler sekmesi
    }
    
    /// <summary>
    /// Meme dil/bölge kategorisi
    /// </summary>
    public enum MemeCategory
    {
        Turkish,     // Türkçe meme'ler
        Global       // Küresel (yabancı) meme'ler
    }
}
