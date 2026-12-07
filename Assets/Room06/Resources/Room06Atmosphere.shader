Shader "Room06/Chapel Atmosphere"
{
    Properties
    {
        _BaseColor("Tint",Color)=(.48,.59,.65,.12)
        _Mode("Soft Shape",Float)=0
        _Speed("Drift",Float)=.025
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Mode;
            float _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float fog:TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.uv=input.uv;
                output.color=input.color;
                output.fog=ComputeFogFactor(output.positionCS.z);
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453); }
            float Noise(float2 p)
            {
                float2 cell=floor(p),blend=frac(p);
                blend=blend*blend*(3-2*blend);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),blend.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+1),blend.x),blend.y);
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 centered=input.uv*2-1;
                float radial=saturate(1-dot(centered,centered));
                float edge=radial*radial;
                float noise=Noise(input.uv*5+float2(_Time.y*_Speed,0));
                float density=_Mode>.5 ? edge*edge : edge*lerp(.12,1,noise);
                half4 color=_BaseColor*input.color;
                color.rgb=MixFog(color.rgb,input.fog);
                color.a*=density;
                return color;
            }
            ENDHLSL
        }
    }
}
