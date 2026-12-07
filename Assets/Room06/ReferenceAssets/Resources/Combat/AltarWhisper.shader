Shader "VampireHunter/AltarWhisper"
{
    Properties { _Color ("Glow",Color)=(0.65,0.08,0.035,0.12) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float r=length((i.uv-0.5)*2);
                float falloff=pow(saturate(1-r*r),3);
                return fixed4(_Color.rgb,_Color.a*falloff);
            }
            ENDCG
        }
    }
}
