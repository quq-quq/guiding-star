Shader "TanShadow/ZhuqueFallVolume"
{
    Properties
    {
        [NoScaleOffset] _DensityA ("OpenVDB density", 3D) = "black" {}
        [NoScaleOffset] _DensityB ("Next density frame", 3D) = "black" {}
        _FrameBlend ("Between frames", Range(0, 1)) = 0
        _DustColorScale ("Dust radiance scale", Vector) = (1, 1, 1, 1)
        _Fire ("Recovery light", Range(0, 1)) = 0
        _FirePosition ("Recovery light position", Vector) = (0.5, 0.3, 0.5, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+30" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            TEXTURE3D(_DensityA);
            TEXTURE3D(_DensityB);
            SAMPLER(sampler_DensityA);
            CBUFFER_START(UnityPerMaterial)
                float _FrameBlend;
                float4 _DustColorScale;
                float _Fire;
                float4 _FirePosition;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionRWS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionRWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionRWS);
                return output;
            }

            float SampleDensity(float3 uvw)
            {
                if (any(uvw < 0.0) || any(uvw > 1.0)) return 0.0;
                float a = SAMPLE_TEXTURE3D_LOD(_DensityA, sampler_DensityA, uvw, 0).r;
                float b = SAMPLE_TEXTURE3D_LOD(_DensityB, sampler_DensityA, uvw, 0).r;
                return lerp(a * a, b * b, _FrameBlend);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 view = GetCurrentViewPosition();
                float3 direction = normalize(input.positionRWS - view);
                if (!IsPerspectiveProjection())
                {
                    direction = GetViewForwardDir();
                    view = input.positionRWS - direction * dot(input.positionRWS - view, direction);
                }

                float3 origin = TransformWorldToObject(view);
                float3 boxDirection = mul((float3x3)GetWorldToObjectMatrix(), direction);
                float3 safeDirection = lerp(-1.0, 1.0, step(0.0, boxDirection)) * max(abs(boxDirection), 1e-7);
                float3 t0 = (-0.5 - origin) / safeDirection;
                float3 t1 = ( 0.5 - origin) / safeDirection;
                float3 nearT = min(t0, t1);
                float3 farT = max(t0, t1);
                float entry = max(0.0, max(nearT.x, max(nearT.y, nearT.z)));
                float exit = min(farT.x, min(farT.y, farT.z));

                float depth = LoadCameraDepth(uint2(input.positionCS.xy));
                if (depth != UNITY_RAW_FAR_CLIP_VALUE)
                {
                    float3 surface = ComputeWorldSpacePosition(input.positionCS.xy * _ScreenSize.zw, depth, UNITY_MATRIX_I_VP);
                    exit = min(exit, dot(surface - view, direction));
                }
                if (exit <= entry) return 0.0;

                int steps = clamp((int)ceil((exit - entry) * 5.0), 12, 80);
                float stride = (exit - entry) / steps;
                float jitter = frac(52.9829189 * frac(dot(floor(input.positionCS.xy), float2(0.06711056, 0.00583715))));
                float3 uvw = origin + 0.5 + (entry + (0.25 + 0.5 * jitter) * stride) * boxDirection;
                float3 stepUVW = boxDirection * stride;
                float transmittance = 1.0;
                float3 radiance = 0.0;
                [loop]
                for (int i = 0; i < steps && transmittance > 0.015; i++, uvw += stepUVW)
                {
                    float density = SampleDensity(uvw);
                    if (density < 0.001) continue;
                    float opacity = 1.0 - exp(-density * 12.0 * stride);
                    float3 towardLight = float3(-0.018, 0.078, -0.016);
                    float lightDensity = density * 0.35
                                       + SampleDensity(uvw + towardLight)
                                       + SampleDensity(uvw + towardLight * 2.5) * 0.65;
                    float shade = exp(-lightDensity * 5.5);
                    float3 litDust = lerp(float3(95, 73, 53), float3(420, 338, 245), shade) * _DustColorScale.rgb;

                    float3 fromFire = (uvw - _FirePosition.xyz) * float3(5.8, 1.5, 5.8);
                    float glow = _Fire * exp(-dot(fromFire, fromFire) * 2.8);
                    radiance += transmittance * opacity * (litDust + glow * float3(720, 268, 54));
                    transmittance *= 1.0 - opacity;
                }

                return float4(radiance * GetCurrentExposureMultiplier(), 1.0 - transmittance);
            }
            ENDHLSL
        }
    }
}
