using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Bu GameObject ve child'larındaki tüm Renderer'lara Curved World shader'ı uygular.
    /// Karakter gibi farklı shader kullanan objelerin Curved World ile senkronize olmasını sağlar.
    /// </summary>
    public class CurvedWorldMaterialApplier : MonoBehaviour
    {
        [Header("Shader Ayarları")]
        [Tooltip("Uygulanacak Curved World shader'ı")]
        [SerializeField] private Shader curvedWorldShader;
        
        [Tooltip("Shader bulunamazsa bu isimle ara")]
        [SerializeField] private string shaderName = "Custom/CurvedSimpleLit";
        
        [Tooltip("Start'ta otomatik uygula")]
        [SerializeField] private bool applyOnStart = true;
        
        [Tooltip("Skinned mesh renderer'lara da uygula")]
        [SerializeField] private bool includeSkinnedMesh = true;

        private void Start()
        {
            if (applyOnStart)
            {
                ApplyCurvedWorldShader();
            }
        }

        /// <summary>
        /// Tüm child renderer'lara Curved World shader'ı uygular
        /// </summary>
        public void ApplyCurvedWorldShader()
        {
            if (curvedWorldShader == null)
            {
                curvedWorldShader = Shader.Find(shaderName);
                if (curvedWorldShader == null)
                {
                    Debug.LogWarning($"[CurvedWorldMaterialApplier] Shader bulunamadı: {shaderName}");
                    return;
                }
            }

            // Normal MeshRenderer'lar
            MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in meshRenderers)
            {
                ApplyShaderToRenderer(renderer);
            }

            // SkinnedMeshRenderer'lar (karakterler için)
            if (includeSkinnedMesh)
            {
                SkinnedMeshRenderer[] skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var renderer in skinnedRenderers)
                {
                    ApplyShaderToRenderer(renderer);
                }
            }
        }

        private void ApplyShaderToRenderer(Renderer renderer)
        {
            if (renderer == null) return;

            Material[] materials = renderer.materials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].shader != curvedWorldShader)
                {
                    // Mevcut material'ın özelliklerini koru, sadece shader'ı değiştir
                    Material newMat = new Material(materials[i]);
                    
                    // Ana texture'ı kaydet
                    Texture mainTex = null;
                    Color mainColor = Color.white;
                    
                    if (materials[i].HasProperty("_MainTex"))
                        mainTex = materials[i].GetTexture("_MainTex");
                    else if (materials[i].HasProperty("_BaseMap"))
                        mainTex = materials[i].GetTexture("_BaseMap");
                    
                    if (materials[i].HasProperty("_Color"))
                        mainColor = materials[i].GetColor("_Color");
                    else if (materials[i].HasProperty("_BaseColor"))
                        mainColor = materials[i].GetColor("_BaseColor");
                    
                    // Shader'ı değiştir
                    newMat.shader = curvedWorldShader;
                    
                    // Texture ve rengi geri yükle
                    if (mainTex != null)
                    {
                        if (newMat.HasProperty("_BaseMap"))
                            newMat.SetTexture("_BaseMap", mainTex);
                        if (newMat.HasProperty("_MainTex"))
                            newMat.SetTexture("_MainTex", mainTex);
                    }
                    
                    if (newMat.HasProperty("_BaseColor"))
                        newMat.SetColor("_BaseColor", mainColor);
                    if (newMat.HasProperty("_Color"))
                        newMat.SetColor("_Color", mainColor);
                    
                    materials[i] = newMat;
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.materials = materials;
            }
        }
    }
}
