using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScooterGame
{
    public class PauseManager : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private string menuSceneName = "UI_MainMenu";

        private bool _isPaused;

        public bool IsPaused => _isPaused;

        private void Start()
        {
            // Ensure panel is hidden at start
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            else
            {
                // Try to find it by name
                var found = GameObject.Find("PausePanel");
                if (found != null)
                {
                    pausePanel = found;
                    pausePanel.SetActive(false);
                }
                else
                {
                    CreateDefaultPauseUI();
                }
            }

            CreateMobilePauseButton();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            
            if (_isPaused)
            {
                Time.timeScale = 0f;
                if (pausePanel != null) pausePanel.SetActive(true);
            }
            else
            {
                Time.timeScale = 1f;
                if (pausePanel != null) pausePanel.SetActive(false);
            }
        }

        public void Resume()
        {
            if (_isPaused) TogglePause();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            // Use build index 0 for MainMenu to avoid name mismatch issues
            SceneManager.LoadScene(0);
        }

        public void ExitGame()
        {
            Time.timeScale = 1f;
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }

        private void CreateDefaultPauseUI()
        {
            // Create a simple Canvas-based UI if none exists
            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("Canvas");
                var c = canvasObj.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            GameObject panel = new GameObject("PausePanel");
            panel.transform.SetParent(canvasObj.transform, false);
            
            // Background
            var img = panel.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.8f);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Title
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(panel.transform, false);
            var titleText = titleObj.AddComponent<TMPro.TextMeshProUGUI>();
            titleText.text = "PAUSED";
            titleText.fontSize = 48;
            titleText.alignment = TMPro.TextAlignmentOptions.Center;
            titleText.color = Color.white;
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchoredPosition = new Vector2(0, 200); // Moved up
            titleRect.sizeDelta = new Vector2(500, 120);

            // Resume Button
            CreateButton(panel, "Resume", 80, Resume);
            CreateButton(panel, "Restart", 0, Restart);
            CreateButton(panel, "Main Menu", -80, QuitToMenu);
            CreateButton(panel, "Exit Game", -160, ExitGame);

            pausePanel = panel;
            pausePanel.SetActive(false);
        }

        private void CreateMobilePauseButton()
        {
            // Check if button already exists
            if (GameObject.Find("MobilePauseButton") != null) return;

            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj == null) return; // Should have been created by CreateDefaultPauseUI if missing

            GameObject btnObj = new GameObject("MobilePauseButton");
            btnObj.transform.SetParent(canvasObj.transform, false);

            var img = btnObj.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.5f); // Semi-transparent black

            var btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(TogglePause);

            var rect = btnObj.GetComponent<RectTransform>();
            // Top-Right corner
            rect.anchorMin = new Vector2(1, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-20, -20);
            rect.sizeDelta = new Vector2(80, 80); // Telefonda rahat basılacak boyut

            // Icon (Text for now)
            GameObject textObj = new GameObject("Icon");
            textObj.transform.SetParent(btnObj.transform, false);
            var text = textObj.AddComponent<TMPro.TextMeshProUGUI>();
            text.text = "||";
            text.fontSize = 42; // Daha büyük ikon
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = Color.white;
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        private void CreateButton(GameObject parent, string label, float yOffset, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = new GameObject(label + "Button");
            btnObj.transform.SetParent(parent.transform, false);
            
            var img = btnObj.AddComponent<Image>();
            img.color = Color.white;

            var btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(action);

            var rect = btnObj.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0, yOffset);
            rect.sizeDelta = new Vector2(320, 70);

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            var text = textObj.AddComponent<TMPro.TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 32;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = Color.black;
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }
    }
}
