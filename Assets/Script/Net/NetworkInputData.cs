using Fusion;
using UnityEngine;

namespace ScooterGame.Net
{
    /// <summary>
    /// Ağ üzerinden iletilecek basit giriş verisi.
    /// </summary>
    public struct NetworkInputData : INetworkInput
    {
        public float Steer;
        public NetworkButtons Buttons;

        public bool Wheelie => Buttons.IsSet(0);

        public static NetworkButtons MakeButtons(bool wheelie)
        {
            NetworkButtons b = default;
            if (wheelie) b.Set(0, true);
            return b;
        }
    }
}
 
