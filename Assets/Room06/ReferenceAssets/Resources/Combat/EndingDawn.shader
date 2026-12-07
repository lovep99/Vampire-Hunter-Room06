Shader "ThroneRoom/Ending Dawn"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            float terrain(float x)
            {
                return sin(x) * 0.012 + sin(x * 2.31 + 1.7) * 0.006
                    + sin(x * 5.97 - 0.8) * 0.0025 + sin(x * 15.1) * 0.0015;
            }

            float4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float height = saturate((uv.y - 0.27) * 1.9);
                float3 sky = lerp(float3(0.86, 0.48, 0.28), float3(0.15, 0.21, 0.33), height);
                float2 fromSun = (uv - float2(0.544, 0.324)) * float2(1.846, 1);
                float distanceToSun = length(fromSun);
                float halo = exp(-distanceToSun * distanceToSun * 45.0);
                sky = lerp(sky, float3(1.0, 0.69, 0.43), halo * 0.75);
                sky += float3(0.69, 0.63, 0.45) * (1.0 - smoothstep(0.036, 0.041, distanceToSun));

                float clouds = sin(uv.y * 187.0 + sin(uv.x * 28.0) * 0.9) * 0.5 + 0.5;
                float band = exp(-pow((uv.y - 0.41 - 0.017 * sin(uv.x * 14.0)) * 28.0, 2.0));
                sky = lerp(sky, float3(0.72, 0.43, 0.37), pow(clouds, 4.0) * band * 0.28);

                float distant = 0.234 + terrain(uv.x * 22.0);
                float middle = 0.214 + terrain(uv.x * 36.0 + 1.5);
                float near = 0.188 + terrain(uv.x * 48.0 + 3.4);
                sky = lerp(float3(0.61, 0.40, 0.40), sky, smoothstep(distant - 0.018, distant + 0.002, uv.y));
                sky = lerp(float3(0.42, 0.31, 0.37), sky, smoothstep(middle - 0.012, middle + 0.002, uv.y));
                sky = lerp(float3(0.22, 0.23, 0.30), sky, smoothstep(near - 0.008, near + 0.001, uv.y));
                return float4(sky, 1.0);
            }
            ENDCG
        }
    }
}
