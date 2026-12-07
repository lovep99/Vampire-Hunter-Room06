Shader "Vampire Hunter/Blood Lock Fracture"
{
    Properties
    {
        _Age ("Time since fracture", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Age;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 flight : TEXCOORD1;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float weight : TEXCOORD1;
                float fragmentAge : TEXCOORD2;
                float isFragment : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float age = _Age - input.flight.w;
                float armed = step(0.0, input.flight.w);
                float travel = clamp(age, 0.0, 2.0 * input.flight.y / 13.0);
                input.vertex.xyz += armed * float3(input.flight.x * travel,
                    input.flight.y * travel - 6.5 * travel * travel, input.flight.z * travel);
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.weight = input.color.a;
                output.fragmentAge = age;
                output.isFragment = armed;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                if (input.isFragment > 0.5)
                {
                    float age = input.fragmentAge;
                    float light = smoothstep(0.0, 0.024, age) * (1.0 - smoothstep(0.22, 0.51, age));
                    float3 ember = lerp(float3(0.88, 0.045, 0.12), float3(1.0, 0.62, 0.33), exp(-6.5 * max(0.0, age)));
                    return float4(ember * light * input.weight, 0);
                }
                float pathDistance = input.uv.x;
                float edge = abs(input.uv.y - 0.5) * 2.0;
                float trailAge = _Age - pathDistance / 20.0;
                float reveal = smoothstep(-0.015, 0.020, trailAge);
                float decay = 1.0 - smoothstep(0.14, 0.62, trailAge);
                float hot = exp(-9.5 * max(0.0, trailAge));
                float core = exp(-58.0 * edge * edge);
                float halo = exp(-4.8 * edge * edge);
                float grain = 0.86 + 0.14 * sin(pathDistance * 29.0 + sin(pathDistance * 76.0));
                float3 ember = float3(0.90, 0.035, 0.11);
                float3 flame = lerp(ember, float3(1.0, 0.80, 0.54), hot);
                float3 glow = (flame * core * 1.12 + ember * halo * 0.31) * grain;
                return float4(glow * reveal * decay * input.weight, 0);
            }
            ENDCG
        }
    }
}
