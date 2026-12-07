Shader "Vampire Hunter/Dodge Echo"
{
    Properties { _Fade ("Opacity", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Fade;
            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Fragment { float4 pos : SV_POSITION; float rim : TEXCOORD0; };
            Fragment vert(Vertex v)
            {
                Fragment o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.rim = pow(1 - saturate(dot(UnityObjectToWorldNormal(v.normal),normalize(_WorldSpaceCameraPos-world))),2);
                return o;
            }
            fixed4 frag(Fragment f) : SV_Target
            {
                return float4(lerp(float3(.045,.095,.14),float3(.46,.80,.93),f.rim), _Fade * (.22+.55*f.rim));
            }
            ENDCG
        }
    }
}
