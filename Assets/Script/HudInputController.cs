using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// HUD üzerindeki butonlardan gelen girdileri ScooterController'a yönlendirir.
    /// </summary>
    public class HudInputController : MonoBehaviour
    {
        [SerializeField] private ScooterController scooter;
        [SerializeField] private HoldButton leftButton;
        [SerializeField] private HoldButton rightButton;
        [SerializeField] private HoldButton wheelieButton;
        [SerializeField] private float steerValue = 1f;

        private void Awake()
        {
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }

            if (leftButton == null || rightButton == null || wheelieButton == null)
            {
                Transform controlsRoot = transform.Find("Controls");
                if (controlsRoot != null)
                {
                    leftButton ??= controlsRoot.Find("LeftButton")?.GetComponent<HoldButton>();
                    rightButton ??= controlsRoot.Find("RightButton")?.GetComponent<HoldButton>();
                    wheelieButton ??= controlsRoot.Find("WheelieButton")?.GetComponent<HoldButton>();
                }
            }
            
            Debug.Log($"[HudInputController] Awake - Scooter: {(scooter != null ? "VAR" : "YOK")}, LeftBtn: {(leftButton != null ? "VAR" : "YOK")}, RightBtn: {(rightButton != null ? "VAR" : "YOK")}, WheelieBtn: {(wheelieButton != null ? "VAR" : "YOK")}");
        }

        private void Update()
        {
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
                if (scooter == null)
                {
                    return;
                }
            }

            float steer = 0f;

            if (leftButton != null && leftButton.IsHeld)
            {
                steer -= steerValue;
            }

            if (rightButton != null && rightButton.IsHeld)
            {
                steer += steerValue;
            }

            steer = Mathf.Clamp(steer, -1f, 1f);
            scooter.SetSteerInput(steer);

            bool wheelieHeld = wheelieButton != null && wheelieButton.IsHeld;
            scooter.SetWheelieState(wheelieHeld);
        }
    }
}
