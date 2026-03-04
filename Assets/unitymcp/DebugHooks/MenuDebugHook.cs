using UnityEngine;
using UnityEngine.EventSystems;

namespace ScooterGame.Debugging
{
    /// <summary>
    /// Temporary debug helper to validate that main menu button events fire as expected.
    /// Attach to any UI GameObject and wire the public methods in the inspector for testing.
    /// </summary>
    public class MenuDebugHook : MonoBehaviour
    {
        public void OnPointerEnter(BaseEventData eventData)
        {
            Debug.Log($"[MenuDebugHook] Pointer enter -> {eventData} on {name}");
        }

        public void OnPointerExit(BaseEventData eventData)
        {
            Debug.Log($"[MenuDebugHook] Pointer exit -> {eventData} on {name}");
        }

        public void OnButtonClicked()
        {
            Debug.Log($"[MenuDebugHook] Button clicked -> {name}");
        }

        public void OnButtonPressed()
        {
            Debug.Log($"[MenuDebugHook] Button pressed -> {name}");
        }
    }
}
