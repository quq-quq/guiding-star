Shader "TanShadow/Qinglong Shelter Plasma"
{
    Properties
    {
        [HDR] _Tint ("Plasma tint", Color) = (0.32, 0.83, 0.73, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.31
        _Speed ("Flow speed", Range(0, 2)) = 0.65
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+12" "RenderType" = "Transparent" }
        Pass
        {
            Name "ShelterPlasma"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Opacity;
                float _Speed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float angle = input.uv.x * TWO_PI;
                float height = input.uv.y;
                float t = _TimeParameters.x * _Speed;
                float curl = sin(angle * 5.0 + 1.8 * height - t * 0.61)
                           + 0.44 * sin(angle * 9.0 - 4.0 * height + t * 0.45);
                float flow = height * 11.0 - t * 2.2 + curl * 0.78;
                float cloud = smoothstep(-0.56, 0.89, sin(flow) * 0.65 + 0.35 * sin(flow * 1.7 + angle * 4.0));
                float threads = pow(saturate(0.5 + 0.5 * sin(angle * 19.0 + curl - t * 0.53 - height * 7.0)), 8.0);
                float edge = smoothstep(0.0, 0.035, height) * (1.0 - smoothstep(0.56, 1.0, height));
                float baseWave = exp(-abs(height - (0.063 + 0.012 * sin(angle * 7.0 + t))) * 43.0);
                float upperWave = exp(-abs(height - (0.17 + 0.032 * sin(angle * 3.0 - t))) * 22.0);

                float distanceToCamera = length(_WorldSpaceCameraPos - GetAbsolutePositionWS(input.positionWS));
                float distanceFade = 1.0 - smoothstep(31.0, 67.0, distanceToCamera);
                // Disappear gently as the camera moves through the open cylinder.
                float cameraFade = smoothstep(0.65, 2.25, distanceToCamera);
                float opacity = _Opacity * distanceFade * cameraFade * edge *
                    (0.095 + 0.23 * cloud + 0.14 * threads + 0.63 * baseWave + 0.18 * upperWave);
                float3 aqua = lerp(_Tint.rgb * 0.53, _Tint.rgb, saturate(cloud + baseWave * 0.42));
                aqua = lerp(aqua, float3(0.81, 0.99, 0.94), saturate(baseWave * 0.34 + threads * 0.10));
                return float4(aqua, opacity);
            }
            ENDHLSL
        }
    }
}
