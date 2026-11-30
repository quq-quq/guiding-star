Shader "Hidden/Tan Shadow/Spring Hue Saturation"
{
    HLSLINCLUDE
    #pragma target 4.5
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Assets/_Game/Art/Materials/SpringStyle/SpringEnvironmentStyle.hlsl"

    TEXTURE2D_X(_SpringHueSource);
    TEXTURE2D_X(_SpringHueCopySource);
    float _SpringApplySceneTones;

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(uint id : SV_VertexID)
    {
        Varyings output;
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = GetFullScreenTriangleVertexPosition(id);
        return output;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        // 0 — грейдинг: читает копию кадра по тем же пикселям.
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 color = LOAD_TEXTURE2D_X(_SpringHueSource, uint2(input.positionCS.xy));
                if (_SpringApplySceneTones > 0.5)
                {
                    float depth = LoadCameraDepth(uint2(input.positionCS.xy));
                    #if UNITY_REVERSED_Z
                    if (depth > 0.00001) color.rgb = SpringStyleColor(color.rgb);
                    #else
                    if (depth < 0.99999) color.rgb = SpringStyleColor(color.rgb);
                    #endif
                }
                return float4(SpringGradeSaturation(color.rgb), color.a);
            }
            ENDHLSL
        }

        // 1 — копия кадра пиксель в пиксель, без масштабирования вьюпорта
        // (с DLSS/масштабом рендера буфер после постобработки и копия могли бы иметь разный масштаб).
        Pass
        {
            Name "COPY_CAMERA_COLOR"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Copy

            float4 Copy(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return LOAD_TEXTURE2D_X(_SpringHueCopySource, uint2(input.positionCS.xy));
            }
            ENDHLSL
        }
    }
}
