using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Yerel liderlik tablosu yöneticisi
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager Instance { get; private set; }
        
        private const string LEADERBOARD_KEY = "Leaderboard";
        private const int MAX_ENTRIES = 10;
        
        [Serializable]
        public class LeaderboardEntry
        {
            public string playerName;
            public int score;
            public int distance;
            public int nearMisses;
            public string date;
            
            public LeaderboardEntry(string name, int score, int distance, int nearMisses)
            {
                this.playerName = name;
                this.score = score;
                this.distance = distance;
                this.nearMisses = nearMisses;
                this.date = DateTime.Now.ToString("dd/MM/yyyy");
            }
        }
        
        [Serializable]
        private class LeaderboardData
        {
            public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        }
        
        private LeaderboardData _data;
        
        public event Action OnLeaderboardUpdated;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            LoadLeaderboard();
        }
        
        /// <summary>
        /// Liderlik tablosunu yükle
        /// </summary>
        private void LoadLeaderboard()
        {
            string json = PlayerPrefs.GetString(LEADERBOARD_KEY, "");
            Debug.Log($"[LeaderboardManager] LoadLeaderboard: json uzunluğu = {json.Length}");
            
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<LeaderboardData>(json);
                    Debug.Log($"[LeaderboardManager] {_data.entries.Count} kayıt yüklendi");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[LeaderboardManager] JSON parse hatası: {ex.Message}");
                    _data = new LeaderboardData();
                }
            }
            else
            {
                Debug.Log("[LeaderboardManager] Kayıtlı veri yok, yeni liste oluşturuluyor");
                _data = new LeaderboardData();
            }
        }
        
        /// <summary>
        /// Liderlik tablosunu kaydet
        /// </summary>
        private void SaveLeaderboard()
        {
            string json = JsonUtility.ToJson(_data);
            Debug.Log($"[LeaderboardManager] SaveLeaderboard: {_data.entries.Count} kayıt kaydediliyor");
            PlayerPrefs.SetString(LEADERBOARD_KEY, json);
            PlayerPrefs.Save();
        }
        
        /// <summary>
        /// Yeni skor ekle
        /// </summary>
        public bool AddScore(string playerName, int score, int distance, int nearMisses)
        {
            if (string.IsNullOrEmpty(playerName))
                playerName = "Oyuncu";
            
            var entry = new LeaderboardEntry(playerName, score, distance, nearMisses);
            
            // Sıralı şekilde ekle
            int insertIndex = _data.entries.Count;
            for (int i = 0; i < _data.entries.Count; i++)
            {
                if (score > _data.entries[i].score)
                {
                    insertIndex = i;
                    break;
                }
            }
            
            _data.entries.Insert(insertIndex, entry);
            
            // Max sayıyı aşanları sil
            while (_data.entries.Count > MAX_ENTRIES)
            {
                _data.entries.RemoveAt(_data.entries.Count - 1);
            }
            
            SaveLeaderboard();
            OnLeaderboardUpdated?.Invoke();
            
            bool isHighScore = insertIndex == 0;
            if (isHighScore)
            {
                Debug.Log($"[Leaderboard] YENİ REKOR! Skor: {score}");
            }
            
            return isHighScore;
        }
        
        /// <summary>
        /// Tüm kayıtları getir
        /// </summary>
        public List<LeaderboardEntry> GetEntries()
        {
            return new List<LeaderboardEntry>(_data.entries);
        }
        
        /// <summary>
        /// En yüksek skoru getir
        /// </summary>
        public int GetHighScore()
        {
            return _data.entries.Count > 0 ? _data.entries[0].score : 0;
        }
        
        /// <summary>
        /// Skor yüksek skorlar listesine girmeye yeterli mi?
        /// </summary>
        public bool IsHighScore(int score)
        {
            if (_data.entries.Count < MAX_ENTRIES) return true;
            return score > _data.entries[_data.entries.Count - 1].score;
        }
        
        /// <summary>
        /// Liderlik tablosunu temizle
        /// </summary>
        public void ClearLeaderboard()
        {
            _data.entries.Clear();
            SaveLeaderboard();
            OnLeaderboardUpdated?.Invoke();
        }
    }
}
