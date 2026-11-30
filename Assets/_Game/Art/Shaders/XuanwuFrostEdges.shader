Shader "Hidden/TanShadow/Xuanwu Frost Edges"
{
    Properties { _Strength ("Strength", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "Queue" = "Overlay" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float _Strength;

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Ice(float2 uv)
            {
                float nearest = 1.0, second = 1.0;
                float2 cell = floor(uv), offset = frac(uv);
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 delta = float2(x, y);
                    float2 key = cell + delta;
                    float2 seed = float2(Hash(key), Hash(key + 37.0));
                    float d = length(delta + 0.18 + 0.64 * seed - offset);
                    second = min(second, max(nearest, d));
                    nearest = min(nearest, d);
                }
                return 1.0 - smoothstep(0.014, 0.072, second - nearest);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 edges = min(uv, 1.0 - uv);
                float edgeDistance = min(edges.x, edges.y);
                float corners = (1.0 - smoothstep(0.01, 0.18, edges.x)) * (1.0 - smoothstep(0.01, 0.19, edges.y));
                float edge = 1.0 - smoothstep(0.0, 0.105 + 0.03 * corners, edgeDistance);
                float2 grainUV = uv * float2(63, 40) + 0.3 * sin(uv.yx * 41.0);
                float frost = Ice(grainUV);
                float alpha = _Strength * edge * (0.12 + frost * 0.41 + corners * 0.17);
                return float4(0.65, 0.81, 0.94, alpha);
            }
            ENDHLSL
        }
    }
}
