using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScooterGame
{
    /// <summary>
    /// UI butonuna basılı tutulup tutulmadığını takip eder ve mobil kontroller için basılı durumunu sağlar.
    /// </summary>
    public class HoldButton : Button
    {
        private bool _isHeld;

        public bool IsHeld => _isHeld;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            Debug.Log($"[HoldButton] OnPointerDown: {gameObject.name}");
            SetHeld(true);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            Debug.Log($"[HoldButton] OnPointerUp: {gameObject.name}");
            SetHeld(false);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);

            // Mobilde parmak hafifçe kayınca pointer exit oluyor.
            // Büyük bir tolerans alanı bırakarak yanlışlıkla bırakmayı engelliyoruz.
            RectTransform rt = transform as RectTransform;
            if (rt != null)
            {
                // Butonun etrafına 80 piksellik tolerans alanı ekle
                Rect rect = RectTransformToScreenSpace(rt);
                rect.xMin -= 80f;
                rect.yMin -= 80f;
                rect.xMax += 80f;
                rect.yMax += 80f;

                if (!rect.Contains(eventData.position))
                {
                    SetHeld(false);
                }
            }
        }

        /// <summary>
        /// RectTransform'u ekran koordinatlarına çevirir (Canvas overlay/camera).
        /// </summary>
        private static Rect RectTransformToScreenSpace(RectTransform rt)
        {
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);

            Canvas canvas = rt.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            {
                Camera cam = canvas.worldCamera;
                for (int i = 0; i < 4; i++)
                    corners[i] = cam.WorldToScreenPoint(corners[i]);
            }

            float xMin = Mathf.Min(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
            float xMax = Mathf.Max(corners[0].x, corners[1].x, corners[2].x, corners[3].x);
            float yMin = Mathf.Min(corners[0].y, corners[1].y, corners[2].y, corners[3].y);
            float yMax = Mathf.Max(corners[0].y, corners[1].y, corners[2].y, corners[3].y);

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            // Mevcut tasarımda tıklamayı tamamen iptal ediyorduk.
            // Ana menüde bu script bir Button yerine geçince onClick çağrısı hiç yapılmıyor.
            // Eğer bu buton MainMenuButton ile birlikte kullanılıyorsa normal tıklamayı engellemeyelim.
            // Basılı tutma mantığı yine pointer down/up ile çalışacak.
            // Not: Eğer tamamen suppress etmek istenirse inspector'da ayrı bir flag eklenebilir.
            if (GetComponent<MainMenuButton>() == null)
            {
                // Menü aksiyon butonu değilse eski davranış.
                eventData.Use();
            }
            else
            {
                // Normal Button davranışı: base.OnPointerClick çağır ve onClick tetiklensin.
                base.OnPointerClick(eventData);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            SetHeld(false);
        }

        private void SetHeld(bool value)
        {
            if (_isHeld == value)
            {
                return;
            }

            _isHeld = value;
        }
    }
}
