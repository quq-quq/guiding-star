// Картинка предисловия (ProloguePlayer, RawImage): мазки медленно текут, вокруг Полярной звезды лёгкий вихрь,
// звезда сияет крестом лучей, мелкие звёзды мерцают. Все величины задаёт ProloguePlayer из PrologueData.
Shader "Hidden/ShadowTan/Prologue Image"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _Flow, _Swirl, _StarGlow, _Twinkle, _Clock, _StarCount;
            float2 _StarUV;
            float4 _StarColor;
            float4 _Stars[8];

            static const float Aspect = 1.7778;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Clock;

                // Течение мазков: поле направлений из двух слоёв шума, медленно плывущих в разные стороны.
                float2 q = uv * float2(Aspect, 1.0) * 3.2;
                float n = noise(q + float2(t * 0.055, -t * 0.035)) * 0.7 + noise(q * 2.1 + float2(-t * 0.045, t * 0.06) + 17.3) * 0.3;
                float angle = n * 6.2831853 * 1.5;
                float2 flow = float2(cos(angle), sin(angle)) * _Flow;

                // Вихрь вокруг звезды: мазки рядом с ней чуть поворачиваются туда-обратно.
                float2 d = (uv - _StarUV) * float2(Aspect, 1.0);
                float r2 = dot(d, d);
                float swirl = _Swirl * exp(-r2 * 7.0) * sin(t * 0.33);
                float s = sin(swirl), c = cos(swirl);
                float2 rotated = float2(c * d.x - s * d.y, s * d.x + c * d.y) / float2(Aspect, 1.0);
                float2 sampleUv = _StarUV + rotated + flow;

                fixed4 col = tex2D(_MainTex, sampleUv);

                // Полярная звезда: ядро, ореол и крест лучей (вертикальный длиннее, как на картинке), мягкий пульс.
                float pulse = 0.82 + 0.18 * sin(t * 2.1) * sin(t * 0.77 + 1.0);
                float core = exp(-r2 * 140.0) + exp(-r2 * 18.0) * 0.22 + exp(-r2 * 3.5) * 0.06;
                float rays = exp(-abs(d.x) * 320.0) * exp(-abs(d.y) * 3.2) * 0.9 + exp(-abs(d.y) * 320.0) * exp(-abs(d.x) * 5.0) * 0.7;
                float diag = (exp(-abs(d.x + d.y) * 420.0) + exp(-abs(d.x - d.y) * 420.0)) * exp(-sqrt(r2) * 14.0) * 0.35;
                col.rgb += _StarColor.rgb * (core + rays + diag) * _StarGlow * pulse;

                // Мерцание мелких звёзд картинки: крестик-искра поверх, у каждой своя частота.
                for (int k = 0; k < 8; k++)
                {
                    if (k >= (int)_StarCount) break;
                    float4 star = _Stars[k];
                    float2 p = (uv - star.xy) * float2(Aspect, 1.0);
                    float size = max(star.z, 1e-4);
                    float tw = pow(saturate(0.5 + 0.5 * sin(t * star.w + k * 1.7)), 3.0);
                    float spark = exp(-dot(p, p) / (size * size * 0.08))
                                + (exp(-abs(p.x) / (size * 0.06)) * exp(-abs(p.y) / size) + exp(-abs(p.y) / (size * 0.06)) * exp(-abs(p.x) / size)) * 0.6;
                    col.rgb += spark * tw * _Twinkle * 0.9;
                }

                col *= i.color;
                return col;
            }
            ENDCG
        }
    }
}
