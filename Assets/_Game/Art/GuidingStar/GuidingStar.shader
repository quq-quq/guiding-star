// Звезда-проводник (GuidingStarRenderer). Рисуется в Custom Pass после постобработки, без теста глубины.
// Меши приходят в координатах относительно камеры, матрица — _GuideViewProj (своя, не зависит от camera-relative HDRP).
Shader "Hidden/Tan Shadow/Guiding Star"
{
    HLSLINCLUDE
    #pragma target 4.5
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

    TEXTURE2D_X(_GuideCopy);
    TEXTURE2D_X(_GuideSource);
    float4x4 _GuideViewProj;
    float4 _GuideStarPixel;   // xy — пиксель звезды, z — звезда перед камерой, w — высота экрана
    float4 _GuideDarken;      // x — сила затемнения, y — обесцвечивание, z — радиус светлого пятна, w — его сила
    float4 _GuideWave;        // x — радиус волны (доли высоты), y — ширина, z — сила
    float4 _GuideTint;
    float4 _GuideGlow;
    float _GuideFade;
    float4 _GuideFlow;        // x — шаг импульсов px, y — скорость px/с, z — время, w — длина линии px

    struct FullscreenVaryings
    {
        float4 positionCS : SV_POSITION;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    FullscreenVaryings FullscreenVert(uint id : SV_VertexID)
    {
        FullscreenVaryings o;
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionCS = GetFullScreenTriangleVertexPosition(id);
        return o;
    }

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        float2 info : TEXCOORD1;
        float4 data : TEXCOORD2;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        float2 info : TEXCOORD1;
        float4 data : TEXCOORD2;
    };

    Varyings MeshVert(Attributes v)
    {
        Varyings o;
        o.positionCS = mul(_GuideViewProj, float4(v.positionOS, 1.0));
        o.color = v.color;
        o.uv = v.uv;
        o.info = v.info;
        o.data = v.data;
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        // 0 — копия кадра пиксель в пиксель
        Pass
        {
            HLSLPROGRAM
            #pragma vertex FullscreenVert
            #pragma fragment Frag
            float4 Frag(FullscreenVaryings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return LOAD_TEXTURE2D_X(_GuideCopy, uint2(i.positionCS.xy));
            }
            ENDHLSL
        }

        // 1 — мир гаснет: обесцвечивание, холодный оттенок, светлое пятно вокруг звезды, волна света при появлении
        Pass
        {
            HLSLPROGRAM
            #pragma vertex FullscreenVert
            #pragma fragment Frag
            float4 Frag(FullscreenVaryings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 source = LOAD_TEXTURE2D_X(_GuideSource, uint2(i.positionCS.xy));
                float3 c = source.rgb;
                float luminance = dot(c, float3(0.2126, 0.7152, 0.0722));
                float3 graded = lerp(c, luminance.xxx, _GuideDarken.y) * _GuideTint.rgb;
                float dist = length(i.positionCS.xy - _GuideStarPixel.xy) / max(_GuideStarPixel.w, 1.0);
                float radius = max(_GuideDarken.z, 1e-3);
                float lightSpot = _GuideStarPixel.z * exp(-dist * dist / (radius * radius) * 2.0) * _GuideDarken.w;
                float darkness = _GuideDarken.x * (1.0 - lightSpot);
                float3 o = lerp(c, graded, _GuideFade) * (1.0 - darkness);
                float wave = (dist - _GuideWave.x) / max(_GuideWave.y, 1e-3);
                o += _GuideGlow.rgb * (_GuideStarPixel.z * exp(-wave * wave) * _GuideWave.z);
                return float4(o, source.a);
            }
            ENDHLSL
        }

        // 2 — ореолы, кольца, искры, прицел (аддитивно)
        Pass
        {
            Blend One One
            HLSLPROGRAM
            #pragma vertex MeshVert
            #pragma fragment Frag
            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float d = length(p);
                int shape = (int)round(i.info.x);
                float param = max(i.info.y, 1e-3);
                float a;
                if (shape == 0)
                    a = exp(-d * d * 4.5) * saturate(1.0 - d * d);
                else if (shape == 1)
                {
                    float r = (d - 0.8) / param;
                    a = exp(-r * r) * saturate((1.0 - d) * 6.0);
                }
                else if (shape == 2)
                {
                    float sx = exp(-abs(p.x) * 24.0) * exp(-p.y * p.y * 2.4);
                    float sy = exp(-abs(p.y) * 24.0) * exp(-p.x * p.x * 2.4);
                    a = saturate((sx + sy) * 0.9 + exp(-d * d * 40.0)) * saturate(1.0 - d);
                }
                else if (shape == 3)
                    a = exp(-p.y * p.y * 5.0) * exp(-p.x * p.x * 3.5) * saturate(1.0 - abs(p.x));
                else
                {
                    float m = abs(p.x) + abs(p.y);
                    float r = (m - 0.62) / 0.13;
                    a = (exp(-r * r) + exp(-m * m * 30.0) * 0.6) * saturate((1.0 - m) * 6.0);
                }
                return float4(i.color.rgb * (i.color.a * a), 0.0);
            }
            ENDHLSL
        }

        // 3 — линии: тонкое яркое ядро, мягкое свечение, прорисовка и бегущие импульсы (аддитивно)
        Pass
        {
            Blend One One
            HLSLPROGRAM
            #pragma vertex MeshVert
            #pragma fragment Frag
            float4 Frag(Varyings i) : SV_Target
            {
                float across = abs(i.uv.y);
                float core = saturate(1.0 - across / max(i.info.y, 1e-3));
                core = core * core * (3.0 - 2.0 * core);
                float glow = exp(-across * across * 3.5) * i.data.z;
                float along = i.uv.x;
                float reveal = i.data.x;
                float visible = saturate((reveal - along) * 60.0);
                float headDistance = (along - reveal) * 30.0;
                float head = reveal < 0.999 ? exp(-headDistance * headDistance) : 0.0;
                float phase = (i.info.x - _GuideFlow.z * _GuideFlow.y) / max(_GuideFlow.x, 1.0);
                float flow = pow(saturate(cos(frac(phase) * 6.2831853) * 0.5 + 0.5), 24.0) * i.data.y;
                float startFade = lerp(saturate(i.info.x / 24.0), 1.0, i.data.w);
                float intensity = (core + glow) * (1.0 + flow * 2.0) * visible * startFade + head * (core + glow) * 2.0;
                return float4(i.color.rgb * (i.color.a * intensity), 0.0);
            }
            ENDHLSL
        }

        // 4 — грани звезды (цвета уже домножены на прозрачность)
        Pass
        {
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex MeshVert
            #pragma fragment Frag
            float4 Frag(Varyings i) : SV_Target
            {
                return i.color;
            }
            ENDHLSL
        }
    }
}
