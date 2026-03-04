using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Net;
using ScooterGame;

public class GameOverSetupTool : EditorWindow
{
    [MenuItem("ScooterGame/Setup Game Over UI")]
    public static void Setup()
    {
        // 1. Ensure MatchController exists
        var matchController = FindFirstObjectByType<MatchController>();
        if (matchController == null)
        {
            GameObject mcObj = new GameObject("MatchController");
            matchController = mcObj.AddComponent<MatchController>();
            Debug.Log("Created MatchController");
        }

        // 2. Ensure GameOverUI Canvas exists
        var gameOverUI = FindFirstObjectByType<GameOverUI>();
        GameObject canvasObj;
        
        if (gameOverUI == null)
        {
            canvasObj = new GameObject("GameOverCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            gameOverUI = canvasObj.AddComponent<GameOverUI>();
            Debug.Log("Created GameOverCanvas");
        }
        else
        {
            canvasObj = gameOverUI.gameObject;
        }

        // 3. Create Panel if missing
        Transform panelTrans = canvasObj.transform.Find("GameOverPanel");
        GameObject panelObj;
        if (panelTrans == null)
        {
            panelObj = new GameObject("GameOverPanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            
            Image img = panelObj.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.9f); // Darker background
            
            // Add CanvasGroup for animation
            panelObj.AddComponent<CanvasGroup>();

            RectTransform rect = panelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            panelObj = panelTrans.gameObject;
            if (panelObj.GetComponent<CanvasGroup>() == null) panelObj.AddComponent<CanvasGroup>();
        }

        // 4. Create Container
        Transform containerTrans = panelObj.transform.Find("Container");
        GameObject containerObj;
        if (containerTrans == null)
        {
            containerObj = new GameObject("Container");
            containerObj.transform.SetParent(panelObj.transform, false);
            
            // Vertical Layout
            VerticalLayoutGroup vlg = containerObj.AddComponent<VerticalLayoutGroup>();
            vlg.childControlHeight = false;
            vlg.childControlWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.spacing = 20;
            vlg.childAlignment = TextAnchor.MiddleCenter;

            RectTransform rect = containerObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(800, 600);
        }
        else
        {
            containerObj = containerTrans.gameObject;
        }

        // 5. Create WinnerText
        CreateText(containerObj.transform, "WinnerText", "WINNER", 60, true);

        // 6. Create ResultsText
        CreateText(containerObj.transform, "ResultsText", "Waiting for results...", 30, false);

        // 7. Create Buttons Container
        Transform btnContainerTrans = containerObj.transform.Find("ButtonsContainer");
        GameObject btnContainerObj;
        if (btnContainerTrans == null)
        {
            btnContainerObj = new GameObject("ButtonsContainer");
            btnContainerObj.transform.SetParent(containerObj.transform, false);
            HorizontalLayoutGroup hlg = btnContainerObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            RectTransform rect = btnContainerObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(600, 80);
        }
        else
        {
            btnContainerObj = btnContainerTrans.gameObject;
        }

        CreateButton(btnContainerObj.transform, "LobbyButton", "Return to Lobby");
        CreateButton(btnContainerObj.transform, "MainMenuButton", "Main Menu");

        // 8. Assign References
        SerializedObject so = new SerializedObject(gameOverUI);
        so.Update();
        
        so.FindProperty("matchController").objectReferenceValue = matchController;
        so.FindProperty("panel").objectReferenceValue = panelObj;
        so.FindProperty("container").objectReferenceValue = containerObj.transform;
        so.FindProperty("canvasGroup").objectReferenceValue = panelObj.GetComponent<CanvasGroup>();
        so.FindProperty("winnerText").objectReferenceValue = containerObj.transform.Find("WinnerText").GetComponent<TextMeshProUGUI>();
        so.FindProperty("resultsText").objectReferenceValue = containerObj.transform.Find("ResultsText").GetComponent<TextMeshProUGUI>();
        so.FindProperty("lobbyButton").objectReferenceValue = btnContainerObj.transform.Find("LobbyButton").GetComponent<Button>();
        so.FindProperty("mainMenuButton").objectReferenceValue = btnContainerObj.transform.Find("MainMenuButton").GetComponent<Button>();
        
        so.ApplyModifiedProperties();
        
        Debug.Log("Game Over UI Setup Complete!");
    }

    private static void CreateText(Transform parent, string name, string defaultText, float fontSize, bool bold)
    {
        if (parent.Find(name) != null) return;
        
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        
        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(700, 100);
    }

    private static void CreateButton(Transform parent, string name, string label)
    {
        if (parent.Find(name) != null) return;

        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.2f, 0.6f, 1f); // Nice blue
        Button btn = btnObj.AddComponent<Button>();
        
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(250, 60);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 24;
        tmp.color = Color.white;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
