using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IUHCampus.Guardian.Visual
{
    public static class IUHMobileCharacterMaterialFallback
    {
        private const string MToonShaderName = "VRM10/Universal Render Pipeline/MToon10";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private static readonly Dictionary<Material, Material> Fallbacks = new Dictionary<Material, Material>();

        public static void Apply(GameObject player)
        {
            if (Application.platform != RuntimePlatform.IPhonePlayer || player == null) return;

            var litShader = Shader.Find(LitShaderName);
            if (litShader == null)
            {
                Debug.LogError("[IUH Character] URP/Lit shader is unavailable on iOS.");
                return;
            }

            int replaced = 0;
            foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || source.shader == null || source.shader.name != MToonShaderName) continue;

                    if (!Fallbacks.TryGetValue(source, out var fallback))
                    {
                        fallback = CreateFallbackMaterial(source, litShader);
                        Fallbacks.Add(source, fallback);
                    }

                    materials[i] = fallback;
                    changed = true;
                    replaced++;
                }

                if (changed) renderer.sharedMaterials = materials;
            }

            if (replaced > 0)
                Debug.Log($"[IUH Character] Replaced {replaced} iOS MToon material slot(s) with URP/Lit.");
        }

        public static void LogRenderState(GameObject player)
        {
            if (player == null) return;

            var camera = Camera.main;
            var animator = player.GetComponent<Animator>();
            var planes = camera != null ? GeometryUtility.CalculateFrustumPlanes(camera) : null;
            Debug.Log($"[IUH Character] Runtime root={player.transform.position}, scale={player.transform.lossyScale}, " +
                      $"animatorEnabled={animator != null && animator.enabled}, human={animator != null && animator.isHuman}, " +
                      $"camera={(camera != null ? camera.name : "none")}, cameraEnabled={camera != null && camera.enabled}, " +
                      $"cameraPosition={(camera != null ? camera.transform.position.ToString() : "none")}, " +
                      $"cameraMask={(camera != null ? camera.cullingMask.ToString() : "none")}");

            foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool usesFallback = false;
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !Fallbacks.ContainsValue(material)) continue;
                    usesFallback = true;
                    break;
                }

                if (!usesFallback) continue;

                var bounds = renderer.bounds;
                bool cameraIncludesLayer = camera != null && (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0;
                bool inFrustum = planes != null && GeometryUtility.TestPlanesAABB(planes, bounds);
                Debug.Log($"[IUH Character] Renderer={renderer.name}, active={renderer.gameObject.activeInHierarchy}, " +
                          $"enabled={renderer.enabled}, forceOff={renderer.forceRenderingOff}, visible={renderer.isVisible}, " +
                          $"layer={renderer.gameObject.layer}, cameraIncludesLayer={cameraIncludesLayer}, inFrustum={inFrustum}, " +
                          $"boundsCenter={bounds.center}, boundsSize={bounds.size}, mesh={renderer.sharedMesh?.name}, " +
                          $"bones={renderer.bones.Length}, rootBone={(renderer.rootBone != null ? renderer.rootBone.name : "none")}");
            }
        }

        private static Material CreateFallbackMaterial(Material source, Shader litShader)
        {
            var fallback = new Material(litShader)
            {
                name = source.name + " (iOS URP Lit)"
            };

            CopyTexture(source, fallback, "_MainTex", "_BaseMap");
            CopyTexture(source, fallback, "_BumpMap", "_BumpMap");

            if (source.HasProperty("_Color") && fallback.HasProperty("_BaseColor"))
                fallback.SetColor("_BaseColor", source.GetColor("_Color"));
            if (source.HasProperty("_BumpScale") && fallback.HasProperty("_BumpScale"))
                fallback.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
            if (source.HasProperty("_M_CullMode") && fallback.HasProperty("_Cull"))
                fallback.SetFloat("_Cull", source.GetFloat("_M_CullMode"));

            int alphaMode = source.HasProperty("_AlphaMode") ? Mathf.RoundToInt(source.GetFloat("_AlphaMode")) : 0;
            bool alphaClip = alphaMode == 1;
            bool transparent = alphaMode == 2;
            if (fallback.HasProperty("_AlphaClip"))
                fallback.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
            if (fallback.HasProperty("_Cutoff") && source.HasProperty("_Cutoff"))
                fallback.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
            if (fallback.HasProperty("_Surface"))
                fallback.SetFloat("_Surface", transparent ? 1f : 0f);

            if (alphaClip)
            {
                fallback.EnableKeyword("_ALPHATEST_ON");
                fallback.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else if (transparent)
            {
                fallback.SetFloat("_Blend", 0f);
                fallback.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                fallback.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (fallback.HasProperty("_ZWrite") && source.HasProperty("_TransparentWithZWrite"))
                    fallback.SetFloat("_ZWrite", source.GetFloat("_TransparentWithZWrite") > 0.5f ? 1f : 0f);
                fallback.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                fallback.SetOverrideTag("RenderType", "Transparent");
                fallback.renderQueue = (int)RenderQueue.Transparent;
            }

            return fallback;
        }

        private static void CopyTexture(Material source, Material destination, string sourceProperty, string destinationProperty)
        {
            if (!source.HasProperty(sourceProperty) || !destination.HasProperty(destinationProperty)) return;

            destination.SetTexture(destinationProperty, source.GetTexture(sourceProperty));
            destination.SetTextureScale(destinationProperty, source.GetTextureScale(sourceProperty));
            destination.SetTextureOffset(destinationProperty, source.GetTextureOffset(sourceProperty));
        }
    }
}
