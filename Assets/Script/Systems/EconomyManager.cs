using UnityEngine;
using System.Collections.Generic;
using ScooterGame.Data;
using ScooterGame.Shop;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Ekonomi yönetimi - Tek para birimi: Altın (🪙)
    /// ShopInventoryManager ile senkronize çalışır.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] private ScooterLibrary scooterLibrary;

        private const string PREF_OWNED_PREFIX = "Economy_Owned_";
        private const string PREF_LEVEL_PREFIX = "Economy_Level_";
        private const string PREF_SELECTED_SCOOTER = "Economy_SelectedScooter";

        /// <summary>
        /// Tek para birimi: Altın. ShopInventoryManager ile senkronize.
        /// </summary>
        public int CurrentMoney
        {
            get
            {
                if (ShopInventoryManager.Instance != null)
                    return ShopInventoryManager.Instance.CurrentGold;
                return PlayerPrefs.GetInt("Player_Gold", 500000);
            }
        }

        public event System.Action<int> OnMoneyChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                
                if (scooterLibrary == null)
                {
                    scooterLibrary = Resources.Load<ScooterLibrary>("ScooterLibrary");
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            // ShopInventoryManager'ın gold event'ine abone ol
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged += HandleGoldChanged;
            }
        }
        
        private void OnDestroy()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged -= HandleGoldChanged;
            }
        }
        
        private void HandleGoldChanged(int newGold)
        {
            OnMoneyChanged?.Invoke(newGold);
        }

        public void AddMoney(int amount)
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.AddGold(amount);
            }
        }

        public bool SpendMoney(int amount)
        {
            if (ShopInventoryManager.Instance != null)
            {
                return ShopInventoryManager.Instance.SpendGold(amount);
            }
            return false;
        }

        // --- Ownership ---

        public bool IsScooterOwned(string scooterID)
        {
            // Default scooter (e.g. "scooter_01") should be owned by default.
            // We can handle this by checking if it's the starter scooter in the GarageManager,
            // or just giving the first one for free.
            // For now, let's assume 1 means owned.
            return PlayerPrefs.GetInt(PREF_OWNED_PREFIX + scooterID, 0) == 1;
        }

        public void SetScooterOwned(string scooterID, bool owned)
        {
            PlayerPrefs.SetInt(PREF_OWNED_PREFIX + scooterID, owned ? 1 : 0);
            PlayerPrefs.Save();
        }

        // --- Upgrades ---

        public int GetStatLevel(string scooterID, string statName)
        {
            return PlayerPrefs.GetInt($"{PREF_LEVEL_PREFIX}{scooterID}_{statName}", 0);
        }

        public void SetStatLevel(string scooterID, string statName, int level)
        {
            PlayerPrefs.SetInt($"{PREF_LEVEL_PREFIX}{scooterID}_{statName}", level);
            PlayerPrefs.Save();
        }

        // --- Selection ---

        public string GetSelectedScooterID()
        {
            return PlayerPrefs.GetString(PREF_SELECTED_SCOOTER, "");
        }

        public void SetSelectedScooterID(string scooterID)
        {
            PlayerPrefs.SetString(PREF_SELECTED_SCOOTER, scooterID);
            PlayerPrefs.Save();
        }

        // --- Stats Calculation ---

        public ScooterData GetSelectedScooterData()
        {
            if (scooterLibrary == null) return null;
            string id = GetSelectedScooterID();
            if (string.IsNullOrEmpty(id)) return scooterLibrary.GetDefaultScooter();
            return scooterLibrary.GetScooter(id) ?? scooterLibrary.GetDefaultScooter();
        }

        public (float speed, float acceleration, float handling, float nitro) GetCurrentScooterStats()
        {
            ScooterData data = GetSelectedScooterData();
            if (data == null) return (20f, 5f, 8f, 5f); // Fallback defaults

            int speedLvl = GetStatLevel(data.scooterID, "Speed");
            int accelLvl = GetStatLevel(data.scooterID, "Acceleration");
            int handlingLvl = GetStatLevel(data.scooterID, "Handling");
            int nitroLvl = GetStatLevel(data.scooterID, "Nitro");

            float finalSpeed = data.baseSpeed + (speedLvl * data.speedPerLevel);
            float finalAccel = data.baseAcceleration + (accelLvl * data.accelPerLevel);
            float finalHandling = data.baseHandling + (handlingLvl * data.handlingPerLevel);
            float finalNitro = data.baseNitro + (nitroLvl * data.nitroPerLevel);

            return (finalSpeed, finalAccel, finalHandling, finalNitro);
        }

        // --- Cheats ---
        [ContextMenu("Cheat: Add 10,000 Money")]
        public void CheatAddMoney()
        {
            AddMoney(10000);
            Debug.Log($"Cheat: Added 10,000 Money. New Balance: {CurrentMoney}");
        }

        [ContextMenu("Cheat: Clear Money")]
        public void CheatClearMoney()
        {
            if (SpendMoney(CurrentMoney))
            {
                Debug.Log("Cheat: Money Cleared.");
            }
        }
    }
}
