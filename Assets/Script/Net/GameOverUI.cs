using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Fusion;
using System.Linq;
using System.Collections;
using System.Collections.Generic;

namespace ScooterGame.Net
{
    public class GameOverUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchController matchController;
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform container;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI resultsText;
        [SerializeField] private TextMeshProUGUI winnerText; // New field for separate winner display
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button mainMenuButton;

        private void Awake()
        {
            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
            }

            // Auto-find references if missing
            if (panel == null) panel = transform.Find("GameOverPanel")?.gameObject;
            if (panel == null) panel = transform.GetChild(0).gameObject; // Fallback to first child

            if (panel != null)
            {
                if (container == null) container = panel.transform.Find("Container");
                if (canvasGroup == null) canvasGroup = panel.GetComponent<CanvasGroup>();
                
                // Search inside container if it exists, otherwise panel
                Transform searchRoot = container != null ? container : panel.transform;

                if (resultsText == null) resultsText = searchRoot.GetComponentsInChildren<TextMeshProUGUI>().FirstOrDefault(t => t.name.Contains("Result") || t.name.Contains("Ranking"));
                if (winnerText == null) winnerText = searchRoot.GetComponentsInChildren<TextMeshProUGUI>().FirstOrDefault(t => t.name.Contains("Winner"));
                
                // Buttons might be in a separate container
                if (lobbyButton == null) lobbyButton = panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.Contains("Lobby"));
                if (mainMenuButton == null) mainMenuButton = panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.Contains("Menu"));
            }

            if (panel != null) panel.SetActive(false);

            if (lobbyButton != null) lobbyButton.onClick.AddListener(OnLobbyClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        private void OnEnable()
        {
            if (matchController != null)
            {
                matchController.MatchEnded += HandleMatchEnded;
            }
        }

        private void OnDisable()
        {
            if (matchController != null)
            {
                matchController.MatchEnded -= HandleMatchEnded;
            }
        }

        private void HandleMatchEnded()
        {
            Debug.Log("[GameOverUI] HandleMatchEnded çağrıldı!");
            ShowGameOver();
        }

        private void ShowGameOver()
        {
            Debug.Log("[GameOverUI] ShowGameOver çağrıldı!");
            
            if (panel != null)
            {
                panel.SetActive(true);
                StartCoroutine(AnimateShow());
            }
            
            // Güçlendirmeleri devre dışı bırak
            DisablePowerUps();
            
            // Main Menu butonunu küçült ve yanına Restart ekle
            SetupCompactGameOverButtons();

            var runner = NetworkRunner.Instances.FirstOrDefault();
            bool isMultiplayer = runner != null && runner.IsRunning;
            
            Debug.Log($"[GameOverUI] isMultiplayer={isMultiplayer}");

            if (isMultiplayer)
            {
                // Only Host can return to Lobby (Scene Load)
                if (lobbyButton != null)
                {
                    bool isHost = runner.IsServer;
                    lobbyButton.gameObject.SetActive(isHost);
                    var btnText = lobbyButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = isHost ? "Return to Lobby" : "Waiting for Host...";
                }

                // Gather Scores
                var scooters = FindObjectsByType<NetworkScooter>(FindObjectsSortMode.None);
                var sortedScooters = scooters.OrderByDescending(s => s.NetworkScore).ToList();

                // Handle Winner Text
                if (sortedScooters.Count > 0)
                {
                    var winner = sortedScooters[0];
                    string winnerName = $"Player {winner.Object.InputAuthority.PlayerId}";
                    if (winner.HasInputAuthority) winnerName += " (YOU)";
                    
                    if (winnerText != null)
                    {
                        winnerText.text = $"WINNER\n<size=120%>{winnerName}!</size>";
                    }
                }
                else
                {
                     if (winnerText != null) winnerText.text = "GAME OVER";
                }

                // Handle Ranking List
                string rankingStr = "";
                int rank = 1;
                foreach (var s in sortedScooters)
                {
                    string playerName = $"Player {s.Object.InputAuthority.PlayerId}";
                    if (s.HasInputAuthority) playerName = "<b>YOU</b>";
                    
                    rankingStr += $"{rank}. {playerName} - {s.NetworkScore:F0} pts\n";
                    rank++;
                }

                if (resultsText != null)
                {
                    resultsText.text = rankingStr;
                }
            }
            else
            {
                // Single Player
                if (lobbyButton != null) lobbyButton.gameObject.SetActive(false);
                
                var scooter = FindFirstObjectByType<ScooterController>();
                float distance = scooter != null ? scooter.DistanceTraveled : 0f;
                
                // Skor ve near miss bilgilerini al
                var scoreManager = FindFirstObjectByType<ScoreManager>();
                int score = scoreManager != null ? Mathf.RoundToInt(scoreManager.CurrentScore) : 0;
                int nearMisses = scoreManager != null ? scoreManager.NearMissCount : 0;
                
                // Liderlik tablosuna kaydet
                SaveToLeaderboard(score, Mathf.RoundToInt(distance), nearMisses);
                
                if (winnerText != null) winnerText.text = "GAME OVER";
                if (resultsText != null) resultsText.text = $"Mesafe: {distance:F0}m\nSkor: {score:N0}\nMakas: {nearMisses}";
            }

            if (mainMenuButton != null)
            {
                var btnText = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null) btnText.text = "Main Menu";
            }
        }

        private IEnumerator AnimateShow()
        {
            // Telefon ekranına sığması için hedef scale
            Vector3 targetScale = new Vector3(0.45f, 0.45f, 0.45f);
            
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            
            if (container != null)
            {
                container.localScale = Vector3.zero;
            }

            float duration = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                // Ease Out Back
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                if (canvasGroup != null) canvasGroup.alpha = t;
                if (container != null) container.localScale = targetScale * easeOut;

                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (container != null) container.localScale = targetScale;
        }

        private void OnLobbyClicked()
        {
            // Return to OnlineLobby scene
            var runner = NetworkRunner.Instances.FirstOrDefault();
            if (runner != null && runner.IsServer)
            {
                // Host loads the lobby scene for everyone? 
                // Or just shutdown and go back?
                // Usually "Return to Lobby" means keeping the session.
                runner.LoadScene("OnlineLobby");
            }
            else if (runner != null)
            {
                // Client just waits or disconnects?
                // If Host loads scene, Client will follow.
                // If Client clicks, maybe just disconnect?
                // Let's assume Host controls the flow.
                if (!runner.IsServer)
                {
                    Debug.Log("Waiting for Host to return to lobby...");
                }
            }
        }

        private void OnMainMenuClicked()
        {
            var runner = NetworkRunner.Instances.FirstOrDefault();
            if (runner != null)
            {
                runner.Shutdown();
            }
            UnityEngine.SceneManagement.SceneManager.LoadScene("UI_MainMenu");
        }
        
        /// <summary>
        /// Skoru liderlik tablosuna kaydet
        /// </summary>
        private void SaveToLeaderboard(int score, int distance, int nearMisses)
        {
            Debug.Log($"[GameOverUI] SaveToLeaderboard çağrıldı: score={score}, distance={distance}, nearMisses={nearMisses}");
            
            // LeaderboardManager'ı kontrol et
            if (ScooterGame.Systems.LeaderboardManager.Instance == null)
            {
                Debug.Log("[GameOverUI] LeaderboardManager oluşturuluyor...");
                GameObject lmGO = new GameObject("LeaderboardManager");
                DontDestroyOnLoad(lmGO);
                lmGO.AddComponent<ScooterGame.Systems.LeaderboardManager>();
            }
            
            // Oyuncu adını al (şimdilik varsayılan)
            string playerName = PlayerPrefs.GetString("PlayerName", "Oyuncu");
            
            Debug.Log($"[GameOverUI] Liderlik tablosuna ekleniyor: {playerName} - {score}");
            bool isHighScore = ScooterGame.Systems.LeaderboardManager.Instance.AddScore(playerName, score, distance, nearMisses);
            
            Debug.Log($"[GameOverUI] Kayıt tamamlandı. isHighScore={isHighScore}");
            
            if (isHighScore && winnerText != null)
            {
                winnerText.text = "🏆 YENİ REKOR! 🏆";
            }
        }
        
        // ═══════════════════════════════════════════════════════════
        //  Game Over Aksiyon Butonları (Kompakt: Restart + Main Menu yan yana)
        // ═══════════════════════════════════════════════════════════
        
        private bool _compactButtonsCreated;
        
        private void SetupCompactGameOverButtons()
        {
            if (_compactButtonsCreated) return;
            _compactButtonsCreated = true;
            
            // Mevcut Main Menu butonunu küçült
            if (mainMenuButton != null)
            {
                RectTransform menuRect = mainMenuButton.GetComponent<RectTransform>();
                if (menuRect != null)
                {
                    menuRect.sizeDelta = new Vector2(140, 50);
                }
                var menuTxt = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>();
                if (menuTxt != null)
                {
                    menuTxt.fontSize = 18;
                    menuTxt.fontStyle = FontStyles.Bold;
                }
                
                // Restart butonunu Main Menu'nun yanına ekle
                Transform btnParent = mainMenuButton.transform.parent;
                
                // HorizontalLayoutGroup ekle (yoksa)
                HorizontalLayoutGroup hlg = btnParent.GetComponent<HorizontalLayoutGroup>();
                if (hlg == null)
                {
                    hlg = btnParent.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.spacing = 10;
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.childControlWidth = false;
                    hlg.childControlHeight = false;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;
                }
                
                // Restart butonunu oluştur (Main Menu'dan önce göster)
                GameObject restartObj = new GameObject("RestartBtn");
                restartObj.transform.SetParent(btnParent, false);
                restartObj.transform.SetSiblingIndex(mainMenuButton.transform.GetSiblingIndex());
                
                RectTransform restartRect = restartObj.AddComponent<RectTransform>();
                restartRect.sizeDelta = new Vector2(140, 50);
                
                Image restartImg = restartObj.AddComponent<Image>();
                restartImg.color = new Color(0.2f, 0.7f, 0.3f);
                
                Button restartBtn = restartObj.AddComponent<Button>();
                restartBtn.targetGraphic = restartImg;
                ColorBlock rc = restartBtn.colors;
                rc.normalColor = new Color(0.2f, 0.7f, 0.3f);
                rc.highlightedColor = new Color(0.25f, 0.8f, 0.35f);
                rc.pressedColor = new Color(0.15f, 0.55f, 0.2f);
                restartBtn.colors = rc;
                restartBtn.onClick.AddListener(OnRestartClicked);
                
                // Restart buton yazısı
                GameObject restartTextObj = new GameObject("Text");
                restartTextObj.transform.SetParent(restartObj.transform, false);
                RectTransform rtRect = restartTextObj.AddComponent<RectTransform>();
                rtRect.anchorMin = Vector2.zero;
                rtRect.anchorMax = Vector2.one;
                rtRect.offsetMin = Vector2.zero;
                rtRect.offsetMax = Vector2.zero;
                
                TextMeshProUGUI restartText = restartTextObj.AddComponent<TextMeshProUGUI>();
                restartText.text = "Restart";
                restartText.fontSize = 18;
                restartText.fontStyle = FontStyles.Bold;
                restartText.alignment = TextAlignmentOptions.Center;
                restartText.color = Color.white;
            }
            else
            {
                // mainMenuButton bulunamadıysa fallback: panel içine 2 buton oluştur
                Transform parent = container != null ? container : panel.transform;
                
                GameObject row = new GameObject("ButtonRow");
                row.transform.SetParent(parent, false);
                RectTransform rowRect = row.AddComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0.5f, 0f);
                rowRect.anchorMax = new Vector2(0.5f, 0f);
                rowRect.pivot = new Vector2(0.5f, 0f);
                rowRect.anchoredPosition = new Vector2(0, 20);
                rowRect.sizeDelta = new Vector2(300, 50);
                
                HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 10;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                
                CreateSmallButton(row.transform, "Restart", new Color(0.2f, 0.7f, 0.3f), OnRestartClicked);
                CreateSmallButton(row.transform, "Main Menu", new Color(0.3f, 0.5f, 0.9f), OnMainMenuFromGameOver);
            }
        }
        
        private void CreateSmallButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = new GameObject(label + "Btn");
            btnObj.transform.SetParent(parent, false);
            
            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(140, 50);
            
            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = bgColor * 1.2f;
            colors.pressedColor = bgColor * 0.8f;
            btn.colors = colors;
            btn.onClick.AddListener(action);
            
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            
            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 18;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
        }
        
        private void OnRestartClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        
        private void OnMainMenuFromGameOver()
        {
            Time.timeScale = 1f;
            var runner = NetworkRunner.Instances.FirstOrDefault();
            if (runner != null) runner.Shutdown();
            SceneManager.LoadScene(0);
        }
        
        // ═══════════════════════════════════════════════════════════
        //  Güçlendirmeleri Devre Dışı Bırak
        // ═══════════════════════════════════════════════════════════
        
        private void DisablePowerUps()
        {
            // GameplayPowerUpHUD varsa devre dışı bırak
            if (GameplayPowerUpHUD.Instance != null)
            {
                GameplayPowerUpHUD.Instance.OnGameOver();
            }
            
            // PauseManager'ın pause butonunu da gizle (game over'da gerek yok)
            var pauseBtn = GameObject.Find("MobilePauseButton");
            if (pauseBtn != null) pauseBtn.SetActive(false);
        }
    }
}
