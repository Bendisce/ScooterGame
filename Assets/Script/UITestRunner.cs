using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ScooterGame
{
    /// <summary>
    /// Play Mode test yardımcısı: Başlangıçta belirtilen UI Button'ı programatik olarak tıklar.
    /// </summary>
    public class UITestRunner : MonoBehaviour
    {
        [Tooltip("Sahnede tıklanacak butonun GameObject adı")] 
        public string targetButtonName = "PracticeButton";

        [Tooltip("Tıklamadan önce bekleme süresi (sn)")]
        public float delay = 0.25f;

        private IEnumerator Start()
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            var go = GameObject.Find(targetButtonName);
            if (go == null)
            {
                Debug.LogError($"UITestRunner: '{targetButtonName}' bulunamadı.");
                yield break;
            }

            var btn = go.GetComponent<Button>();
            if (btn == null)
            {
                Debug.LogError($"UITestRunner: '{targetButtonName}' üzerinde Button bileşeni yok.");
                yield break;
            }

            Debug.Log($"UITestRunner: '{targetButtonName}' butonuna tıklanıyor...");
            btn.onClick.Invoke();
        }
    }
}
