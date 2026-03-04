
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame;
using System.Reflection;

// Force recompile
[ExecuteInEditMode]
public class UIBuilder : MonoBehaviour
{
    // --- Configuration Constants ---
    private const int FONT_SIZE = 36;
    private const float PADDING = 20f;
    private static readonly Vector2 TEXT_SIZE = new Vector2(400, 50);
    
    // --- Anchor & Pivot Constants ---
    private static readonly Vector2 ANCHOR_TOP_LEFT = new Vector2(0, 1);
    private static readonly Vector2 ANCHOR_TOP_RIGHT = new Vector2(1, 1);


    void OnValidate()
    {
        if (Application.isPlaying) return;
        
        // Simple check to avoid spamming
        if (GameObject.Find("HUDCanvas_Generated") != null) return;

        Debug.Log("UIBuilder: Starting UI creation in OnValidate...");
        
        // We can't create objects directly in OnValidate sometimes, but let's try.
        // Better: use EditorApplication.delayCall but I don't have access to UnityEditor namespace easily in runtime script?
        // Actually, this is an editor script now.
        // But let's stick to a simple method.
        
        CreateUI();
    }

    private void CreateUI()
    {
        CreateEventSystemIfNeeded();
        
        GameObject canvasObj = CreateCanvas();
        
        TextMeshProUGUI distanceText = CreateTextElement(canvasObj, "DistanceText", "Mesafe: 0m", Color.white, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI goldText = CreateTextElement(canvasObj, "GoldText", "Altın: 0", Color.yellow, TextAlignmentOptions.TopRight);

        PositionText(distanceText.rectTransform, TextAnchor.UpperLeft);
        PositionText(goldText.rectTransform, TextAnchor.UpperRight);

        LinkUIToLevelManager(distanceText, goldText);

        Debug.Log("UIBuilder: UI creation complete.");
    }


    private void CreateEventSystemIfNeeded()
    {
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
    }

    private GameObject CreateCanvas()
    {
        GameObject canvasObj = new GameObject("HUDCanvas_Generated");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();
        return canvasObj;
    }

    private TextMeshProUGUI CreateTextElement(GameObject canvas, string name, string initialText, Color color, TextAlignmentOptions alignment)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(canvas.transform);
        TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
        
        textComponent.text = initialText;
        textComponent.fontSize = FONT_SIZE;
        textComponent.color = color;
        textComponent.alignment = alignment;

        return textComponent;
    }

    private void PositionText(RectTransform rectTransform, TextAnchor anchor)
    {
        rectTransform.sizeDelta = TEXT_SIZE;

        switch (anchor)
        {
            case TextAnchor.UpperLeft:
                rectTransform.anchorMin = ANCHOR_TOP_LEFT;
                rectTransform.anchorMax = ANCHOR_TOP_LEFT;
                rectTransform.pivot = ANCHOR_TOP_LEFT;
                rectTransform.anchoredPosition = new Vector2(PADDING, -PADDING);
                break;
            case TextAnchor.UpperRight:
                rectTransform.anchorMin = ANCHOR_TOP_RIGHT;
                rectTransform.anchorMax = ANCHOR_TOP_RIGHT;
                rectTransform.pivot = ANCHOR_TOP_RIGHT;
                rectTransform.anchoredPosition = new Vector2(-PADDING, -PADDING);
                break;
        }
    }

    private void LinkUIToLevelManager(TextMeshProUGUI distanceText, TextMeshProUGUI goldText)
    {
        LevelManager levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null)
        {
            Debug.LogError("UIBuilder: LevelManager not found in scene!");
            return;
        }

        SetPrivateField(levelManager, "distanceText", distanceText);
        SetPrivateField(levelManager, "goldText", goldText);
    }

    private void SetPrivateField(object obj, string fieldName, object value)
    {
        FieldInfo field = obj.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(obj, value);
            Debug.Log($"Successfully assigned '{fieldName}'.");
        }
        else
        {
            Debug.LogWarning($"Could not find field '{fieldName}' on {obj.GetType().Name}. Manual assignment might be needed.");
        }
    }

    private void CleanUp()
    {
        Debug.Log("UIBuilder has finished creating the HUD. You can now remove the UIBuilder script/object and save the scene.");
        // Destroy(gameObject);
    }
}
