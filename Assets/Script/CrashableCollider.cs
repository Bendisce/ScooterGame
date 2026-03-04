using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Bu işaret bileşeni, çarpışma cezalandırma sistemi için "gerçek gövde" olarak kabul edilen collider'lara eklenir.
    /// Sensör/near-miss gibi geniş tetikleyicilere eklenmez.
    /// </summary>
    public sealed class CrashableCollider : MonoBehaviour
    {
    }
}
