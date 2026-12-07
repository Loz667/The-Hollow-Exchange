Shader "Hidden/HollowExchange/PlayerHaze"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "Player Haze"
            Cull Off
            ZWrite Off
            ZTest Always
            ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment PlayerHaze

            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

            float4 _HazeAnchorAndRadius;
            float4 _HazeColorAndOpacity;
            float _HazeFullDistance;

            float4 PlayerHaze(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float depth = LoadCameraDepth(input.positionCS.xy);
                if (abs(depth - UNITY_RAW_FAR_CLIP_VALUE) < 0.000001)
                    return 0;

                PositionInputs position = GetPositionInput(input.positionCS.xy, _ScreenSize.zw,
                    depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
                float3 offset = GetAbsolutePositionWS(position.positionWS) - _HazeAnchorAndRadius.xyz;
                float radialFade = smoothstep(_HazeAnchorAndRadius.w, _HazeFullDistance, length(offset.xz));
                float heightFade = lerp(1.0, 0.68, smoothstep(1.0, 13.0, offset.y));
                return float4(_HazeColorAndOpacity.rgb, _HazeColorAndOpacity.a * radialFade * heightFade);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
