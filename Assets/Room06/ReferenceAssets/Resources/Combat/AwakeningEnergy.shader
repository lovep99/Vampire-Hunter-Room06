Shader "Vampire Hunter/Awakening Energy"
{
    Properties
    {
        _Halo ("Emblem glow", Float) = 0
        _Energy ("Blood energy", Float) = 0
        _Age ("Wave age", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+14" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Halo, _Energy, _Age;

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            Varying vert(Input input)
            {
                Varying o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                o.uv = input.uv;
                return o;
            }

            float4 frag(Varying input) : SV_Target
            {
                float2 uv = input.uv;
                if (_Halo > 0.5)
                {
                    float2 offset = (uv - 0.5) * 2.0;
                    float radius = length(offset);
                    float falloff = exp(-radius * radius * 3.4) * (1.0 - smoothstep(0.53, 1.0, radius));
                    return float4(float3(1.0, 0.027, 0.058) * falloff * _Energy * 0.23, 0);
                }

                float angle = uv.x * 6.2831853;
                float y = uv.y;
                float billow = sin(angle * 17.0 + y * 8.4 - _Age * 11.0)
                    + 0.52 * sin(angle * 39.0 - y * 11.0 + _Age * 13.0)
                    + 0.28 * cos(angle * 67.0 + y * 19.0 - _Age * 16.0);
                float nearFade = smoothstep(0.70, 3.4, distance(input.world, _WorldSpaceCameraPos));
                float mask = smoothstep(0.01, 0.16, y) * (1.0 - smoothstep(0.51, 1.0, y));
                float ridgeY = 0.27 + billow * 0.067;
                float ridge = exp(-abs(y - ridgeY) * 15.0);
                float edgeY = 0.42 + 0.073 * sin(angle * 29.0 - _Age * 11.0);
                float edge = exp(-abs(y - edgeY) * 35.0) * smoothstep(-0.8, 0.9, billow);
                float smokey = mask * (0.41 + 0.25 * smoothstep(-1.2, 1.1, billow));
                float tissue = smoothstep(-1.1, 0.5, sin(angle * 27.0 + y * 15.0 - _Age * 20.0));
                float3 color = float3(0.58, 0.012, 0.071) * smokey
                    + float3(1.0, 0.059, 0.12) * ridge * mask * (0.32 + 0.32 * tissue)
                    + float3(1.0, 0.31, 0.23) * edge * mask * 0.35;
                return float4(color * _Energy * nearFade, 0);
            }
            ENDCG
        }
    }
}
