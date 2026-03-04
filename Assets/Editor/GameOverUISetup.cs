using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Net;

public class GameOverUISetup : EditorWindow
{
    [MenuItem("Tools/Setup Game Over UI")]
    public static void Setup()
    {
        GameObject canvasGO = GameObject.Find("GameOverCanvas");
        if (canvasGO == null)
        {
            canvasGO = new GameObject("GameOverCanvas");
            canvasGO.AddComponent<Canvas>();
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }

        // Canvas Setup
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Clean up old children to rebuild
        foreach (Transform child in canvasGO.transform)
        {
            DestroyImmediate(child.gameObject);
        }

        // 1. Full Screen Background Overlay (Darker)
        GameObject bgOverlay = CreateImage(canvasGO.transform, "BackgroundOverlay", new Color(0, 0, 0, 0.85f));
        RectTransform bgRect = bgOverlay.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero; // Ensure it stretches
        bgRect.anchoredPosition = Vector2.zero;

        // 2. Main Card (The "Window")
        GameObject card = CreateImage(bgOverlay.transform, "GameOverCard", new Color(0.15f, 0.15f, 0.2f, 1f)); // Dark Blue-ish
        
        // Add Outline for border effect
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.1f);
        outline.effectDistance = new Vector2(2, -2);

        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(900, 650); // Slightly larger
        cardRect.anchoredPosition = Vector2.zero;
        
        // Add Vertical Layout to Card
        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(50, 50, 50, 50);
        cardLayout.spacing = 30;
        cardLayout.childControlHeight = false;
        cardLayout.childControlWidth = true;
        cardLayout.childAlignment = TextAnchor.UpperCenter;

        // 3. Title "GAME OVER"
        GameObject titleGO = CreateText(card.transform, "TitleText", "GAME OVER", 80, new Color(1f, 0.3f, 0.3f), true); // Reddish title
        
        // 4. Winner Section (Gold Box)
        GameObject winnerBox = CreateImage(card.transform, "WinnerBox", new Color(1f, 0.8f, 0.2f, 0.1f)); // Semi-transparent Gold
        winnerBox.AddComponent<LayoutElement>().minHeight = 150;
        winnerBox.GetComponent<LayoutElement>().preferredHeight = 150;
        
        // Add outline to winner box
        Outline winnerOutline = winnerBox.AddComponent<Outline>();
        winnerOutline.effectColor = new Color(1f, 0.8f, 0.2f, 0.3f);
        
        TextMeshProUGUI winnerTmp = CreateText(winnerBox.transform, "WinnerText", "WINNER\nPlayer 1", 54, new Color(1f, 0.8f, 0.2f, 1f), true).GetComponent<TextMeshProUGUI>();
        winnerTmp.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        winnerTmp.GetComponent<RectTransform>().anchorMax = Vector2.one;
        winnerTmp.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        winnerTmp.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        winnerTmp.verticalAlignment = VerticalAlignmentOptions.Middle;

        // 5. Ranking List
        GameObject rankingGO = CreateText(card.transform, "RankingText", "1. Player 1 - 100\n2. Player 2 - 50", 40, Color.white, false);
        rankingGO.GetComponent<LayoutElement>().minHeight = 250;
        rankingGO.GetComponent<LayoutElement>().flexibleHeight = 1;
        TextMeshProUGUI rankingTmp = rankingGO.GetComponent<TextMeshProUGUI>();
        rankingTmp.alignment = TextAlignmentOptions.Top;
        rankingTmp.color = new Color(0.9f, 0.9f, 0.9f);

        // 6. Buttons Row
        GameObject btnRow = new GameObject("ButtonsRow");
        btnRow.transform.SetParent(card.transform, false);
        HorizontalLayoutGroup btnLayout = btnRow.AddComponent<HorizontalLayoutGroup>();
        btnLayout.spacing = 50;
        btnLayout.childAlignment = TextAnchor.MiddleCenter;
        btnLayout.childControlHeight = false;
        btnLayout.childControlWidth = false;
        btnRow.AddComponent<LayoutElement>().minHeight = 100;

        // Buttons
        Button lobbyBtn = CreateButton(btnRow.transform, "LobbyButton", "Lobby", new Color(0.2f, 0.6f, 1f));
        Button menuBtn = CreateButton(btnRow.transform, "MainMenuButton", "Main Menu", new Color(0.8f, 0.3f, 0.3f));

        // Script Wiring
        GameOverUI script = canvasGO.GetComponent<GameOverUI>();
        if (script == null) script = canvasGO.AddComponent<GameOverUI>();

        // Add CanvasGroup for animation
        if (bgOverlay.GetComponent<CanvasGroup>() == null) bgOverlay.AddComponent<CanvasGroup>();

        SerializedObject so = new SerializedObject(script);
        so.Update();
        so.FindProperty("resultsText").objectReferenceValue = rankingTmp;
        so.FindProperty("winnerText").objectReferenceValue = winnerTmp;
        so.FindProperty("lobbyButton").objectReferenceValue = lobbyBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
        so.FindProperty("panel").objectReferenceValue = bgOverlay;
        so.FindProperty("container").objectReferenceValue = card.transform;
        so.FindProperty("canvasGroup").objectReferenceValue = bgOverlay.GetComponent<CanvasGroup>();
        so.ApplyModifiedProperties();
        
        // Hide initially
        bgOverlay.SetActive(false);
        
        Debug.Log("Game Over UI Rebuilt with Card Layout");
    }

    static GameObject CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    static GameObject CreateText(Transform parent, string name, string content, float fontSize, Color color, bool bold)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        return go;
    }

    static Button CreateButton(Transform parent, string name, string label, Color color)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);
        
        Image img = btnGO.AddComponent<Image>();
        img.color = color;
        
        Button btn = btnGO.AddComponent<Button>();
        
        GameObject textGO = new GameObject("Text (TMP)");
        textGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 24;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(200, 60);

        return btn;
    }
}
