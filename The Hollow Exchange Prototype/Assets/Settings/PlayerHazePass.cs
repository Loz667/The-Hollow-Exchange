using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[Serializable]
public sealed class PlayerHazePass : CustomPass
{
    [SerializeField]
    private Shader hazeShader;

    [SerializeField]
    private CinemachineCamera playerCamera;

    [SerializeField]
    private Camera outputCamera;

    [SerializeField, Min(0f), Tooltip("Horizontal distance from the player that stays clear.")]
    private float clearRadius = 4.8f;

    [SerializeField, Min(0.1f), Tooltip("Horizontal distance where the haze reaches full strength.")]
    private float fullHazeDistance = 13f;

    [SerializeField, Range(0f, 1f)]
    private float maximumOpacity = 0.13f;

    [SerializeField]
    private Color hazeColor = new Color(0.25f, 0.29f, 0.285f);

    [SerializeField, Tooltip("Preview from the Scene view as well as the gameplay camera.")]
    private bool previewInSceneView;

    private static readonly int AnchorAndRadius = Shader.PropertyToID("_HazeAnchorAndRadius");
    private static readonly int ColorAndOpacity = Shader.PropertyToID("_HazeColorAndOpacity");
    private static readonly int FullDistance = Shader.PropertyToID("_HazeFullDistance");
    private Material material;

    protected override bool executeInSceneView => previewInSceneView;

    protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
    {
        if (hazeShader)
            material = CoreUtils.CreateEngineMaterial(hazeShader);
    }

    protected override void Execute(CustomPassContext ctx)
    {
        var camera = ctx.hdCamera.camera;
        if (!material || !playerCamera || maximumOpacity <= 0f)
            return;
        if (camera != outputCamera && (!previewInSceneView || camera.cameraType != CameraType.SceneView))
            return;

        var follow = playerCamera.Follow;
        if (!follow)
            return;

        var anchor = follow.position;
        var color = hazeColor.linear;
        var properties = ctx.propertyBlock;
        properties.Clear();
        properties.SetVector(AnchorAndRadius, new Vector4(anchor.x, anchor.y, anchor.z, clearRadius));
        properties.SetVector(ColorAndOpacity, new Vector4(color.r, color.g, color.b, maximumOpacity));
        properties.SetFloat(FullDistance, Mathf.Max(clearRadius + 0.1f, fullHazeDistance));

        CoreUtils.DrawFullScreen(ctx.cmd, material, properties, shaderPassId: 0);
    }

    protected override void Cleanup()
    {
        CoreUtils.Destroy(material);
        material = null;
    }
}
