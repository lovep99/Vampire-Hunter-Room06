Shader "Vampire Hunter/Pact Fire"
{
    Properties
    {
        _Surface ("Skinned surface layer", Float) = 0
        _Energy ("Fire strength", Float) = 0
        _PactTime ("Transfer time", Float) = 0
        _IgnitionHeight ("Ignition height", Float) = 0
        _ActorFloor ("Actor floor", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Surface, _Energy, _PactTime, _IgnitionHeight, _ActorFloor;

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 data : TEXCOORD1;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 data : TEXCOORD3;
            };

            Varying vert(Input input)
            {
                Varying output;
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.normal = _Surface > 0.5 ? UnityObjectToWorldNormal(input.normal) : float3(0, 0, 1);
                output.world += output.normal * (_Surface * 0.007);
                output.position = UnityWorldToClipPos(output.world);
                output.uv = input.uv;
                output.data = input.data;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 w = frac(p);
                w = w * w * (3.0 - 2.0 * w);
                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), w.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), w.x);
                return lerp(bottom, top, w.y);
            }

            float4 BurningCloth(Varying input)
            {
                float y = input.world.y - _ActorFloor;
                float spread = smoothstep(-0.08, 0.25, _IgnitionHeight - y);
                float2 flow = float2(input.world.x + 0.63 * input.world.z, y - _PactTime * 0.83);
                float turbulence = Noise(flow * float2(9.4, 5.2));
                float streak = smoothstep(0.53, 0.77, Noise(flow * float2(21.0, 7.4) + turbulence * 0.95));
                float rim = pow(1.0 - saturate(abs(dot(normalize(input.normal),
                    normalize(_WorldSpaceCameraPos.xyz - input.world)))), 2.1);
                float ash = smoothstep(0.27, 0.79, turbulence);
                float strength = _Energy * spread;
                float3 color = lerp(float3(0.29, 0.021, 0.70), float3(1.24, 0.08, 0.17), streak);
                color = color * (0.29 * rim + 0.23 * streak + 0.16 * ash);
                return float4(color * strength, (0.085 + 0.13 * ash + 0.13 * rim) * strength);
            }

            float4 FlamePlume(Varying input)
            {
                float2 uv = input.uv;
                float strength = input.data.x;
                float seed = input.data.y;
                if (seed >= 1.0)
                {
                    float2 p = (uv - 0.5) * 2.0;
                    float ember = smoothstep(1.0, 0.0, length(p)) * strength;
                    float3 color = lerp(float3(0.86, 0.075, 0.60), float3(1.7, 0.55, 0.24), (seed - 1.0));
                    return float4(color * (ember * 1.6), ember * 0.45);
                }

                float y = uv.y;
                float x = uv.x * 2.0 - 1.0;
                float2 flow = float2(x * 3.5 + seed * 14.0, y * 5.1 - _PactTime * (5.4 + seed * 2.2));
                float turbulence = Noise(flow);
                float grains = Noise(flow * 2.25 + seed * 6.0);
                float drift = y * (0.29 * sin(y * 10.0 - _PactTime * 10.5 + seed * 23.0) + 0.29 * (turbulence - 0.5));
                float width = lerp(0.92, 0.10, pow(y, 0.87)) * lerp(0.83, 1.12, grains);
                float core = 1.0 - saturate(abs(x - drift) / width);
                float tip = 1.0 - smoothstep(0.52 + turbulence * 0.24, 0.98, y);
                float body = smoothstep(0.0, 0.13, y) * tip * strength;
                float flame = smoothstep(0.05, 0.76, core)
                    * (0.43 + 0.57 * smoothstep(0.19, 0.75, turbulence + 0.13 * grains));
                float hot = smoothstep(0.51, 0.98, core * (0.57 + turbulence * 0.43)) * (1.0 - y);
                float3 violet = float3(0.33, 0.017, 0.83);
                float3 crimson = float3(1.38, 0.061, 0.18);
                float3 orange = float3(1.8, 0.57, 0.19);
                float3 color = lerp(violet, crimson, flame) * flame + orange * hot;
                float haze = smoothstep(0.0, 0.68, core) * (0.27 * grains + 0.12) * tip;
                color += violet * haze * 0.48;
                return float4(color * body * 0.92, (flame * 0.42 + haze * 0.28) * body);
            }

            float4 frag(Varying input) : SV_Target
            {
                return _Surface > 0.5 ? BurningCloth(input) : FlamePlume(input);
            }
            ENDCG
        }
    }
}
