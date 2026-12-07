Shader "Vampire Hunter/Awakening Portrait"
{
    Properties
    {
        _Strength ("Portrait strength", Float) = 0
        _Beat ("Cut accent", Float) = 0
        _ShotTime ("Cut time", Float) = 0
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Strength, _Beat, _ShotTime;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varying vert(Input input)
            {
                Varying o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.uv = input.uv;
                return o;
            }

            float4 frag(Varying input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2.0;
                float edge = smoothstep(0.31, 1.15, length(p * float2(1.18, 0.82)));
                float side = smoothstep(0.39, 1.03, abs(p.x));
                float skew = p.y + 0.39 * p.x;
                float angle = sin(skew * 18.0 + 0.27 * sin(p.x * 6.2) + _ShotTime * 0.9);
                float fibers = pow(saturate(angle), 14.0) * side;
                float swipe = exp(-abs(skew + 0.15 - 0.12 * p.x) * 20.0) * _Beat * side;
                float crimson = fibers * 0.23 + swipe * 0.61 + edge * 0.12;
                float3 ink = lerp(float3(0.017, 0.006, 0.013), float3(0.56, 0.027, 0.065), crimson);
                return float4(ink, saturate(0.11 + edge * 0.78 + swipe * 0.41) * _Strength);
            }
            ENDCG
        }
    }
}
