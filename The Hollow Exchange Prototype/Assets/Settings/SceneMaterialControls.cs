using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Volume))]
public sealed class SceneMaterialControls : MonoBehaviour
{
    [SerializeField, Tooltip("Only opaque HDRP Lit meshes under these roots are adjusted.")]
    private Transform[] environmentRoots;

    [Header("Surface response")]
    [SerializeField, Range(-0.35f, 0.65f), Tooltip("Raise to soften highlights. Zero uses the original roughness.")]
    private float roughnessOffset = 0.12f;
    [SerializeField, Range(0f, 1.5f), Tooltip("Multiplier for the original metallic value or packed mask.")]
    private float metallicStrength = 1f;
    [SerializeField, Range(0f, 2f), Tooltip("Multiplier for the original normal map strength.")]
    private float normalStrength = 1f;
    [SerializeField, Range(0f, 2f), Tooltip("Strength of indirect HDRP reflections. Use Roughness to control direct highlights.")]
    private float reflectionStrength = 0.9f;

    private static readonly int Surface = Shader.PropertyToID("_SurfaceType");
    private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
    private static readonly int SmoothnessMin = Shader.PropertyToID("_SmoothnessRemapMin");
    private static readonly int SmoothnessMax = Shader.PropertyToID("_SmoothnessRemapMax");
    private static readonly int Metallic = Shader.PropertyToID("_Metallic");
    private static readonly int MetallicMin = Shader.PropertyToID("_MetallicRemapMin");
    private static readonly int MetallicMax = Shader.PropertyToID("_MetallicRemapMax");
    private static readonly int NormalScale = Shader.PropertyToID("_NormalScale");

    private readonly List<SurfaceSlot> applied = new List<SurfaceSlot>();
    private MaterialPropertyBlock block;
    private Volume reflectionVolume;
    private VolumeProfile reflectionProfile;
    private IndirectLightingController reflectionSettings;
    private bool pending = true;

    private struct SurfaceSlot
    {
        public MeshRenderer Renderer;
        public int Index;
    }

    private void OnEnable()
    {
        pending = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged += QueueApply;
        UnityEditor.EditorApplication.update += ApplyIfPending;
#else
        ApplyIfPending();
#endif
    }

    private void OnValidate()
    {
        pending = true;
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged -= QueueApply;
        UnityEditor.EditorApplication.update -= ApplyIfPending;
#endif
        ClearOverrides();
        if (!reflectionProfile)
            return;

        if (reflectionVolume)
            reflectionVolume.profile = null;
        if (reflectionSettings)
            Release(reflectionSettings);
        Release(reflectionProfile);
        reflectionSettings = null;
        reflectionProfile = null;
    }

    private void QueueApply()
    {
        pending = true;
    }

    private void ApplyIfPending()
    {
        if (pending && isActiveAndEnabled && gameObject.scene.IsValid())
            ApplyControls();
    }

    [ContextMenu("Apply Material Controls")]
    public void ApplyControls()
    {
        pending = false;
        ClearOverrides();

        if (environmentRoots != null && (roughnessOffset != 0f || metallicStrength != 1f || normalStrength != 1f))
        {
            if (block == null)
                block = new MaterialPropertyBlock();
            var visited = new HashSet<MeshRenderer>();
            foreach (var root in environmentRoots)
            {
                if (!root || root.gameObject.scene != gameObject.scene)
                    continue;
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (visited.Add(renderer) && !renderer.HasPropertyBlock())
                        ApplyRenderer(renderer);
            }
        }

        UpdateReflections();
#if UNITY_EDITOR
        UnityEditor.SceneView.RepaintAll();
#endif
    }

    private void ApplyRenderer(MeshRenderer renderer)
    {
        var materials = renderer.sharedMaterials;
        for (var index = 0; index < materials.Length; index++)
        {
            var material = materials[index];
            if (!material || material.shader.name != "HDRP/Lit" || material.GetFloat(Surface) != 0f)
                continue;

            block.Clear();
            bool hasMask = material.IsKeywordEnabled("_MASKMAP");
            if (roughnessOffset != 0f)
            {
                if (hasMask)
                {
                    SetRoughness(material, SmoothnessMin);
                    SetRoughness(material, SmoothnessMax);
                }
                else
                {
                    SetRoughness(material, Smoothness);
                }
            }

            if (metallicStrength != 1f)
            {
                if (hasMask)
                {
                    SetMetallic(material, MetallicMin);
                    SetMetallic(material, MetallicMax);
                }
                else
                {
                    SetMetallic(material, Metallic);
                }
            }

            if (normalStrength != 1f && material.IsKeywordEnabled("_NORMALMAP"))
                block.SetFloat(NormalScale, material.GetFloat(NormalScale) * normalStrength);

            if (block.isEmpty)
                continue;
            renderer.SetPropertyBlock(block, index);
            applied.Add(new SurfaceSlot { Renderer = renderer, Index = index });
        }
    }

    private void SetRoughness(Material material, int property)
    {
        float smoothness = material.GetFloat(property);
        float target = roughnessOffset >= 0f
            ? smoothness * (1f - roughnessOffset)
            : Mathf.Lerp(smoothness, 1f, -roughnessOffset);
        block.SetFloat(property, Mathf.Clamp01(target));
    }

    private void SetMetallic(Material material, int property)
    {
        block.SetFloat(property, Mathf.Clamp01(material.GetFloat(property) * metallicStrength));
    }

    private void ClearOverrides()
    {
        foreach (var slot in applied)
            if (slot.Renderer && slot.Index < slot.Renderer.sharedMaterials.Length)
                slot.Renderer.SetPropertyBlock(null, slot.Index);
        applied.Clear();
    }

    private void UpdateReflections()
    {
        if (!reflectionVolume)
            reflectionVolume = GetComponent<Volume>();
        if (!reflectionProfile && Mathf.Approximately(reflectionStrength, 1f))
            return;
        if (!reflectionProfile)
        {
            reflectionProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            reflectionProfile.name = "Scene Material Reflection Settings";
            reflectionProfile.hideFlags = HideFlags.HideAndDontSave;
            reflectionSettings = reflectionProfile.Add<IndirectLightingController>(false);
            reflectionSettings.hideFlags = HideFlags.HideAndDontSave;
            reflectionVolume.profile = reflectionProfile;
        }

        reflectionSettings.reflectionLightingMultiplier.value = reflectionStrength;
        reflectionSettings.reflectionLightingMultiplier.overrideState = !Mathf.Approximately(reflectionStrength, 1f);
    }

    private static void Release(Object obj)
    {
        if (Application.isPlaying)
            Destroy(obj);
        else
            DestroyImmediate(obj);
    }
}
