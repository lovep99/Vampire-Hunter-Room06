Shader "Vampire Hunter/Landing Dust"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            Varying vert(Input input)
            {
                Varying v;
                v.position = UnityObjectToClipPos(input.vertex);
                v.uv = input.uv * 2.0 - 1.0;
                v.color = input.color;
                return v;
            }

            fixed4 frag(Varying input) : SV_Target
            {
                float2 p = input.uv;
                float variation = 0.77 + 0.13 * sin(p.x * 12.0 + p.y * 5.0)
                    + 0.10 * cos(p.y * 16.0 - p.x * 7.0);
                float falloff = 1.0 - smoothstep(0.16, 0.98, length(p));
                return fixed4(input.color.rgb, input.color.a * falloff * falloff * variation);
            }
            ENDCG
        }
    }
}
