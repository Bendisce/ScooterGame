using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ScooterGame
{
    /// <summary>
    /// Scooter üzerinde polygon karakterini instantiate edip sürücü gibi konumlandırır.
    /// </summary>
    public class ScooterRider : MonoBehaviour
    {
        [Header("Rider Ayarları")]
        [SerializeField] private GameObject riderPrefab;
        [SerializeField] private Transform seatAnchor;
        [SerializeField] private Vector3 localPositionOffset = new Vector3(0f, -0.1f, 0f);
        [SerializeField] private Vector3 localEulerOffset = new Vector3(0f, 180f, 0f);
        [SerializeField] private Vector3 localScale = new Vector3(0.85f, 0.85f, 0.85f);
        [SerializeField] private bool applyHandlebarPose = true;
        [SerializeField] private Vector3 upperArmOffset = new Vector3(-35f, -15f, -85f);
        [SerializeField] private Vector3 lowerArmOffset = new Vector3(-5f, 10f, -20f);
        [SerializeField] private Vector3 handOffset = new Vector3(-5f, 0f, -5f);
        [SerializeField] private Vector3 mirroredUpperArmMultiplier = new Vector3(1f, -1f, -1f);
        [SerializeField] private Vector3 mirroredLowerArmMultiplier = new Vector3(1f, -1f, -1f);
        [SerializeField] private Vector3 mirroredHandMultiplier = new Vector3(1f, -1f, -1f);

        [Header("Curved World Kompanzasyonu")]
        [Tooltip("Curved World shader etkisini kompanse et (karakterin kaymasını önler)")]
        [SerializeField] private bool compensateCurvedWorld = true;

    private const string DefaultDriverResource = "Chunks/driver/ScooterSurucu";

        private GameObject _riderInstance;
        private Animator _animator;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;
        private Transform _leftLowerArm;
        private Transform _rightLowerArm;
        private Transform _leftHand;
        private Transform _rightHand;
        private Quaternion _leftUpperBase;
        private Quaternion _rightUpperBase;
        private Quaternion _leftLowerBase;
        private Quaternion _rightLowerBase;
        private Quaternion _leftHandBase;
        private Quaternion _rightHandBase;
        private bool _usesScenePlacement;

        private void Awake()
        {
            if (seatAnchor == null)
            {
                seatAnchor = transform;
            }

            if (TryUseExistingRider())
            {
                return;
            }

            if (!EnsureRiderPrefab())
            {
                Debug.LogWarning("ScooterRider: Rider prefab atanmadı, karakter spawn edilmeyecek.");
                return;
            }

            SpawnRiderFromPrefab();
        }

        private void Start()
        {
            // Karakter spawn olduktan sonra Curved World shader'ı uygula
            if (compensateCurvedWorld && _riderInstance != null)
            {
                ApplyCurvedWorldShaderToRider();
            }
        }

        /// <summary>
        /// Karakterin tüm renderer'larına Curved World shader'ı uygular
        /// </summary>
        private void ApplyCurvedWorldShaderToRider()
        {
            Shader curvedShader = Shader.Find("Custom/CurvedSimpleLit");
            if (curvedShader == null)
            {
                Debug.LogWarning("[ScooterRider] CurvedSimpleLit shader bulunamadı!");
                return;
            }

            int convertedCount = 0;

            // SkinnedMeshRenderer'lar (karakter için)
            SkinnedMeshRenderer[] skinnedRenderers = _riderInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var renderer in skinnedRenderers)
            {
                Material[] newMaterials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    Material oldMat = renderer.sharedMaterials[i];
                    if (oldMat == null)
                    {
                        newMaterials[i] = null;
                        continue;
                    }
                    
                    // Zaten curved shader kullanıyorsa atla
                    if (oldMat.shader == curvedShader)
                    {
                        newMaterials[i] = oldMat;
                        continue;
                    }
                    
                    // TAMAMEN YENİ material oluştur (keyword state almamak için)
                    Material newMat = new Material(curvedShader);
                    newMat.name = oldMat.name + "_Curved";
                    
                    if (oldMat.HasProperty("_MainTex") && oldMat.GetTexture("_MainTex") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_MainTex"));
                    else if (oldMat.HasProperty("_BaseMap") && oldMat.GetTexture("_BaseMap") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_BaseMap"));
                    
                    if (oldMat.HasProperty("_Color"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_Color"));
                    else if (oldMat.HasProperty("_BaseColor"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                    
                    if (oldMat.HasProperty("_Metallic"))
                        newMat.SetFloat("_Metallic", oldMat.GetFloat("_Metallic"));
                    if (oldMat.HasProperty("_Smoothness"))
                        newMat.SetFloat("_Smoothness", oldMat.GetFloat("_Smoothness"));
                    
                    newMaterials[i] = newMat;
                    convertedCount++;
                }
                renderer.materials = newMaterials;
            }

            // Normal MeshRenderer'lar da olabilir
            MeshRenderer[] meshRenderers = _riderInstance.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in meshRenderers)
            {
                Material[] newMaterials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    Material oldMat = renderer.sharedMaterials[i];
                    if (oldMat == null)
                    {
                        newMaterials[i] = null;
                        continue;
                    }
                    
                    if (oldMat.shader == curvedShader)
                    {
                        newMaterials[i] = oldMat;
                        continue;
                    }
                    
                    // TAMAMEN YENİ material oluştur (keyword state almamak için)
                    Material newMat = new Material(curvedShader);
                    newMat.name = oldMat.name + "_Curved";
                    
                    if (oldMat.HasProperty("_MainTex") && oldMat.GetTexture("_MainTex") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_MainTex"));
                    else if (oldMat.HasProperty("_BaseMap") && oldMat.GetTexture("_BaseMap") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_BaseMap"));
                    
                    if (oldMat.HasProperty("_Color"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_Color"));
                    else if (oldMat.HasProperty("_BaseColor"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                    
                    if (oldMat.HasProperty("_Metallic"))
                        newMat.SetFloat("_Metallic", oldMat.GetFloat("_Metallic"));
                    if (oldMat.HasProperty("_Smoothness"))
                        newMat.SetFloat("_Smoothness", oldMat.GetFloat("_Smoothness"));
                    
                    newMaterials[i] = newMat;
                    convertedCount++;
                }
                renderer.materials = newMaterials;
            }
            
            Debug.Log($"[ScooterRider] Curved World shader uygulandı: {convertedCount} material dönüştürüldü ({skinnedRenderers.Length} skinned + {meshRenderers.Length} mesh renderer)");
        }

        private void LateUpdate()
        {
            // Shader artık karaktere doğrudan uygulandığı için kompanzasyona gerek yok
            
            if (!applyHandlebarPose || _animator == null || _usesScenePlacement)
            {
                return;
            }

            ApplyHandlebarPose();
        }

        private bool TryUseExistingRider()
        {
            Transform parent = seatAnchor != null ? seatAnchor : transform;
            Animator existingAnimator = parent.GetComponentInChildren<Animator>();

            if (existingAnimator == null)
            {
                existingAnimator = transform.GetComponentInChildren<Animator>();
            }

            if (existingAnimator == null)
            {
                return false;
            }

            _animator = existingAnimator;
            _riderInstance = existingAnimator.gameObject;

            // Ensure driver is parented to seatAnchor so it moves with the motorcycle
            Transform riderRoot = _riderInstance.transform;
            // Find the root of the rider hierarchy (might be nested)
            while (riderRoot.parent != null && riderRoot.parent != transform && riderRoot.parent != seatAnchor)
            {
                riderRoot = riderRoot.parent;
            }
            
            if (seatAnchor != null && riderRoot.parent != seatAnchor)
            {
                Vector3 worldPos = riderRoot.position;
                Quaternion worldRot = riderRoot.rotation;
                Vector3 worldScale = riderRoot.lossyScale;
                
                riderRoot.SetParent(seatAnchor, true);
                
                // Restore world position/rotation after reparenting
                riderRoot.position = worldPos;
                riderRoot.rotation = worldRot;
            }

            CacheBones();
            _usesScenePlacement = true;
            return true;
        }

        private void SpawnRiderFromPrefab()
        {
            if (_riderInstance != null)
            {
                return;
            }

            Transform parent = seatAnchor != null ? seatAnchor : transform;
            _riderInstance = Instantiate(riderPrefab, parent);
            _riderInstance.transform.localPosition = localPositionOffset;
            _riderInstance.transform.localRotation = Quaternion.Euler(localEulerOffset);
            _riderInstance.transform.localScale = localScale;

            _animator = _riderInstance.GetComponentInChildren<Animator>();
            CacheBones();
            if (applyHandlebarPose)
            {
                ApplyHandlebarPose();
            }
        }

        private bool EnsureRiderPrefab()
        {
            if (riderPrefab != null)
            {
                return true;
            }

            GameObject resource = Resources.Load<GameObject>(DefaultDriverResource);
            if (resource != null)
            {
                riderPrefab = resource;
                return true;
            }

#if UNITY_EDITOR
            riderPrefab = FindPrefabAssetByName("ScooterSurucu");
            if (riderPrefab == null)
            {
                riderPrefab = FindPrefabAssetByName("Character_Male_Hoodie");
            }
            if (riderPrefab != null)
            {
                return true;
            }
#endif

            return false;
        }

        private void CacheBones()
        {
            if (_animator == null || !_animator.isHuman)
            {
                return;
            }

            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _leftLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _rightLowerArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);

            if (_leftUpperArm != null) _leftUpperBase = _leftUpperArm.localRotation;
            if (_rightUpperArm != null) _rightUpperBase = _rightUpperArm.localRotation;
            if (_leftLowerArm != null) _leftLowerBase = _leftLowerArm.localRotation;
            if (_rightLowerArm != null) _rightLowerBase = _rightLowerArm.localRotation;
            if (_leftHand != null) _leftHandBase = _leftHand.localRotation;
            if (_rightHand != null) _rightHandBase = _rightHand.localRotation;
        }

        private void ApplyHandlebarPose()
        {
            if (_animator == null || !_animator.isHuman)
            {
                return;
            }

            ApplyBone(_leftUpperArm, _leftUpperBase, upperArmOffset);
            ApplyBone(_rightUpperArm, _rightUpperBase, Vector3.Scale(upperArmOffset, mirroredUpperArmMultiplier));
            ApplyBone(_leftLowerArm, _leftLowerBase, lowerArmOffset);
            ApplyBone(_rightLowerArm, _rightLowerBase, Vector3.Scale(lowerArmOffset, mirroredLowerArmMultiplier));
            ApplyBone(_leftHand, _leftHandBase, handOffset);
            ApplyBone(_rightHand, _rightHandBase, Vector3.Scale(handOffset, mirroredHandMultiplier));
        }

        private static void ApplyBone(Transform bone, Quaternion baseRotation, Vector3 offsetEuler)
        {
            if (bone == null)
            {
                return;
            }

            Quaternion offset = Quaternion.Euler(offsetEuler);
            bone.localRotation = baseRotation * offset;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (seatAnchor == null)
            {
                seatAnchor = transform.Find("main.001/SeatAnchor") ?? transform;
            }

            if (riderPrefab == null)
            {
                riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/{DefaultDriverResource}.prefab");
                if (riderPrefab == null)
                {
                    riderPrefab = FindPrefabAssetByName("ScooterSurucu");
                }
                if (riderPrefab == null)
                {
                    const string defaultPath = "Assets/SyntyStudios/PolygonCity/Prefabs/Characters/FixedScaleCharacters/Character_Male_Hoodie.prefab";
                    riderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(defaultPath);
                }
            }
        }

        private static GameObject FindPrefabAssetByName(string prefabName)
        {
            string[] guids = AssetDatabase.FindAssets($"t:Prefab {prefabName}");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.name == prefabName)
                {
                    return prefab;
                }
            }

            return null;
        }
#endif
    }
}
