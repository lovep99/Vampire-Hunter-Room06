Shader "Vampire Hunter/Hall Atmosphere"
{
    Properties
    {
        _Tint ("Air tint", Color) = (1,1,1,1)
        _Shape ("Haze, shaft or mote", Float) = 0
        _Wave ("Awakening center, radius and strength", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Tint;
            float _Shape;
            float4 _Wave;

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                fixed4 color : COLOR;
            };

            Varying vert(Input input)
            {
                Varying result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }

            float haze(float2 p)
            {
                return 0.49 + 0.19 * sin(p.x + 0.65 * sin(p.y))
                    + 0.13 * sin(p.y * 1.45 - p.x * 0.84)
                    + 0.10 * sin(p.x * 2.35 + p.y * 1.39);
            }

            float4 frag(Varying input) : SV_Target
            {
                float2 uv = input.uv;
                float distanceToCamera = distance(input.world, _WorldSpaceCameraPos);
                float fadeNear = smoothstep(0.55, 3.5, distanceToCamera);
                if (_Shape > 1.5)
                {
                    float2 p = (uv - 0.5) * 2.0;
                    float radius = dot(p, p);
                    float opacity = exp(-radius * 9.0) * (1.0 - smoothstep(0.42, 1.0, radius));
                    float3 emission = lerp(_Tint.rgb * input.color.rgb, float3(1.0, 0.86, 0.67), opacity * 0.47);
                    return float4(emission, opacity * _Tint.a * input.color.a * fadeNear);
                }
                float ringDistance = (distance(input.world.xz, _Wave.xy) - _Wave.z) * 0.48;
                float wave = exp(-ringDistance * ringDistance) * _Wave.w;
                float3 litAir = lerp(_Tint.rgb, float3(1.0,0.25,0.15), wave);
                if (_Shape > 0.5)
                {
                    float x = (uv.x - 0.5) * 2.0;
                    float body = exp(-x * x * 4.8) * (1.0 - smoothstep(0.62, 1.0, abs(x)));
                    float lengthFade = smoothstep(0.0, 0.12, uv.y) * (1.0 - smoothstep(0.61, 1.0, uv.y));
                    float drifts = haze(input.world.xz * 0.63 + _Time.x * float2(6.0, -2.0));
                    return float4(litAir, (_Tint.a + 0.14 * wave) * body * lengthFade * (0.48 + drifts) * fadeNear);
                }

                float2 border = smoothstep(0.0, 0.15, uv) * (1.0 - smoothstep(0.84, 1.0, uv));
                float mist = haze(input.world.xz * 0.49 + float2(_Time.y * 0.32, input.world.y * 6.7));
                float density = smoothstep(0.22, 0.85, mist);
                return float4(litAir, (_Tint.a + 0.23 * wave) * density * border.x * border.y * fadeNear);
            }
            ENDCG
        }
    }
}
