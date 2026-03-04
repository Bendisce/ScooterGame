using Fusion;
using UnityEngine;

namespace ScooterGame.Net
{
    /// <summary>
    /// ScooterController'ı Fusion ile senkronize eden NetworkBehaviour.
    /// Sunucu otoritesi: hareket ve çarpışma sunucuda çalışır, istemci giriş yollar.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkScooter : NetworkBehaviour
    {
        [SerializeField] private ScooterController scooter;
        
        [Networked] private Vector3 NetworkPosition { get; set; }
        [Networked] private float NetworkDistance { get; set; }
        [Networked] public int NetworkScore { get; set; }

        private void Awake()
        {
            if (scooter == null)
            {
                scooter = GetComponent<ScooterController>();
            }
        }

        public override void Spawned()
        {
            Debug.Log($"[NetworkScooter] Spawned! NetId={Id}, HasInputAuth={HasInputAuthority}, HasStateAuth={HasStateAuthority}, Pos={transform.position}");

            if (scooter == null) return;

            // Input Authority (Local Player)
            if (HasInputAuthority)
            {
                scooter.IsInputDisabled = false; // Read Keyboard
                scooter.IsPhysicsDisabled = false; // Move Locally

                // Setup Camera
                var cam = FindFirstObjectByType<CameraFollow>();
                if (cam != null)
                {
                    cam.SetTarget(transform, scooter);
                }

                // Disable default single-player scooter if exists
                var allScooters = FindObjectsByType<ScooterController>(FindObjectsSortMode.None);
                foreach (var s in allScooters)
                {
                    // If it's not this one and has no NetworkObject, it's the default one
                    // ALSO: If it HAS a NetworkObject but it is NOT spawned by Fusion (no valid ID or not in runner list?), disable it?
                    // For now, stick to the "No NetworkObject" check for single player legacy.
                    // But if we have duplicates, we might need to be stricter.
                    
                    if (s != scooter)
                    {
                        var no = s.GetComponent<NetworkObject>();
                        if (no == null)
                        {
                            s.gameObject.SetActive(false);
                            Debug.Log($"[NetworkScooter] Disabled default scooter (No NetworkObject): {s.name}");
                        }
                        else if (!no.IsValid)
                        {
                             s.gameObject.SetActive(false);
                             Debug.Log($"[NetworkScooter] Disabled invalid network scooter: {s.name}");
                        }
                    }
                }
            }
            else
            {
                // Remote Player (or Server hosting another player)
                
                // 1. Disable Local Input (Keyboard) for ALL remote objects
                scooter.IsInputDisabled = true;

                // 2. Physics Logic
                if (HasStateAuthority)
                {
                    // Server hosting a remote player:
                    // MUST run physics to simulate movement based on Network Input
                    scooter.IsPhysicsDisabled = false; 
                }
                else
                {
                    // Client viewing another player (Proxy):
                    // Disable physics, we will use Lerp in Render()
                    scooter.IsPhysicsDisabled = true;
                }
                
                // Disable CrashPenalty on remote scooters to prevent shared crash state
                var crashPenalty = GetComponent<CrashPenalty>();
                if (crashPenalty != null)
                {
                    crashPenalty.enabled = false;
                }
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (scooter == null) return;

            // Apply Input
            if (GetInput(out NetworkInputData input))
            {
                float steer = Mathf.Clamp(input.Steer, -1f, 1f);
                scooter.SetSteerInput(steer);
                scooter.SetWheelieState(input.Wheelie);
                // Debug.Log($"[NetworkScooter] Applied Input for {Id}: Steer={steer}");
            }
            else if (HasStateAuthority && !HasInputAuthority)
            {
                // If we are Server but don't have input (e.g. Client disconnected or packet loss),
                // we should probably stop the scooter or keep last input?
                // For now, let's zero it out to prevent "ghost driving" if input stops.
                // scooter.SetSteerInput(0f); 
                // scooter.SetWheelieState(false);
            }

            // Sync Position (Server Authoritative)
            if (HasStateAuthority)
            {
                NetworkPosition = transform.position;
                NetworkDistance = scooter.DistanceTraveled;
            }
        }
        
        public override void Render()
        {
            // Apply Position on Remote Clients (Proxies)
            // Also apply on Host if it's a remote player (Host simulating Client) 
            // BUT Host is State Authority, so it simulates in FixedUpdateNetwork.
            // Render is for interpolation between ticks.
            
            if (!HasStateAuthority && !HasInputAuthority)
            {
                // Calculate Relative Z based on Distance Difference
                float localDistance = 0f;
                var localScooter = GetLocalScooter();
                if (localScooter != null)
                {
                    localDistance = localScooter.DistanceTraveled;
                }

                // Target Position: X from Network, Z from Distance Delta
                Vector3 targetPos = NetworkPosition;
                targetPos.z = (NetworkDistance - localDistance);

                // Simple interpolation for pure proxies
                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 20f);
                
                if (Vector3.Distance(transform.position, targetPos) > 2f)
                {
                    transform.position = targetPos;
                }
            }
        }

        private ScooterController GetLocalScooter()
        {
            // Cache this if expensive
            var all = FindObjectsByType<NetworkScooter>(FindObjectsSortMode.None);
            foreach (var ns in all)
            {
                if (ns.HasInputAuthority && ns.scooter != null)
                {
                    return ns.scooter;
                }
            }
            return null;
        }
    }
}
 
