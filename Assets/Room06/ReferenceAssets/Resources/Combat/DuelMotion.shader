Shader "Vampire Hunter/Duel Motion"
{
    Properties
    {
        _Tint ("Color and opacity", Color) = (1, 1, 1, 1)
        _Shape ("Ribbon, wave, or flash", Float) = 0
        _Reveal ("Sweep progress", Float) = 1
        _BladeLayer ("Hero blade styling", Float) = 0
        _ChargedEdge ("Counterattack highlights", Float) = 0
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

            float4 _Tint;
            float _Shape;
            float _Reveal;
            float _BladeLayer;
            float _ChargedEdge;

            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varying vert(Input input)
            {
                Varying result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.uv = input.uv;
                result.color = input.color * _Tint;
                return result;
            }

            float4 frag(Varying input) : SV_Target
            {
                float2 uv = input.uv;
                float edge;
                float glow;
                if (_Shape > 4.5)
                {
                    float2 p = (uv - 0.5) * 2.0;
                    float radius = length(p);
                    float angle = atan2(p.y, p.x + 0.00001);
                    float falloff = saturate(1.0 - radius);
                    float streak = exp(-abs(p.y + p.x * 0.28) * 24.0);
                    float crossRay = exp(-abs(p.x - p.y * 0.43) * 36.0);
                    float shard = pow(saturate(cos(angle * 9.0 + 0.5 * sin(angle * 3.0))), 22.0);
                    float distance = (radius - lerp(0.10, 0.68, _Reveal)) * 24.0;
                    edge = (streak * 1.25 + 0.52 * crossRay) * falloff * falloff
                         + pow(falloff, 16.0);
                    glow = 0.68 * streak * falloff + 0.32 * exp(-distance * distance)
                         + 0.82 * shard * falloff * smoothstep(0.08, 0.45, radius);
                }
                else if (_Shape > 3.5)
                {
                    float2 p = (uv - 0.5) * 2.0;
                    float radius = length(p);
                    float angle = atan2(p.y, p.x + 0.00001);
                    float radiusTarget = 0.76 + 0.045 * sin(angle * 9.0 + _Reveal * 4.0);
                    float primary = (radius - radiusTarget) * 42.0;
                    float trailing = (radius - radiusTarget + 0.17) * 27.0;
                    float scuff = smoothstep(-0.49, 0.68, cos(angle * 8.0 + sin(angle * 15.0)));
                    float bead = pow(saturate(cos(angle * 16.0)), 33.0);
                    edge = exp(-primary * primary) * (0.38 + 0.62 * scuff)
                         + 0.56 * bead * exp(-trailing * trailing);
                    glow = (0.55 * exp(-0.11 * primary * primary) +
                            0.39 * exp(-trailing * trailing)) * scuff;
                }
                else if (_Shape > 1.5 && _Shape < 2.5)
                {
                    float2 p = (uv - 0.5) * 2.0;
                    float fade = saturate(1.0 - length(p));
                    float rays = 1.70 * exp(-67.0 * abs(p.y)) + 0.72 * exp(-80.0 * abs(p.x + p.y * 0.27));
                    float radius = length(p);
                    float ringDelta = (radius - lerp(0.12,0.84,_Reveal)) / 0.037;
                    float ring = exp(-ringDelta * ringDelta) * (1.0 - _Reveal);
                    float angle = atan2(p.y,p.x + 0.00001);
                    float shards = pow(saturate(cos(angle * 7.0 + sin(angle * 3.0))), 26.0);
                    rays += shards * smoothstep(0.07,0.22,radius) * 2.0;
                    float echoDelta = (radius - lerp(0.06, 0.67, _Reveal)) * 43.0;
                    float echo = exp(-echoDelta * echoDelta) * _Reveal;
                    glow = (ring * (0.72 + 0.22 * sin(angle * 7.0)) + 0.26 * echo)
                         + fade * fade * (0.35 + 0.45 * rays);
                    edge = pow(fade, 8.0) + rays * fade * 0.47;
                }
                else if (_Shape < 0.5)
                {
                    // A bright cutting edge and fine lines follow the sampled blade surface.
                    float taper = smoothstep(0.0, 0.24, uv.x);
                    float tip = (uv.y - 0.91) / 0.033;
                    float body = (uv.y - 0.76) / 0.22;
                    float strand = uv.y - 0.65 + 0.035 * sin(uv.x * 13.0);
                    float skippedStrand = smoothstep(0.15, 0.48, sin(uv.x * 27.0 + uv.y * 6.0));
                    edge = exp(-tip * tip) * taper;
                    glow = (0.49 * exp(-body * body)
                          + 0.38 * exp(-850.0 * strand * strand) * skippedStrand) * taper;
                    if (_BladeLayer > 2.5)
                    {
                        // Three thin claw marks recede independently along the actual swing.
                        float curve = 0.072 * (1.0 - uv.x) * (1.0 - uv.x);
                        float first = (uv.y - 0.88 + curve) * 30.0;
                        float second = (uv.y - 0.65 + curve * 1.7) * 38.0;
                        float third = (uv.y - 0.43 + curve * 2.5) * 43.0;
                        float breakup = smoothstep(-0.18, 0.72, sin(uv.x * 23.0 + uv.y * 14.0));
                        edge = taper * (exp(-first * first) * 1.17
                            + exp(-second * second) * 0.72 + exp(-third * third) * 0.58);
                        glow = (0.24 * exp(-first * first * 0.18) + 0.16 * exp(-second * second * 0.22)) * taper * breakup;
                    }
                    else if (_BladeLayer > 0.5)
                    {
                        float echo = (uv.y - 0.52 + 0.085 * sin(uv.x * 8.0)) * 33.0;
                        float sparks = pow(saturate(sin(uv.x * 78.0 - uv.y * 31.0)), 20.0);
                        float veil = (uv.y - 0.66) * 4.3;
                        edge += 0.44 * exp(-echo * echo) * taper;
                        glow += (0.20 * exp(-veil * veil) + 0.67 * sparks * exp(-body * body)) * taper;
                        glow *= lerp(1.0, 0.65 + 0.35 * cos(uv.x * 11.0), step(1.5, _BladeLayer));
                        float highlight = (uv.y - 0.34 - 0.11 * cos(uv.x * 9.0)) * 35.0;
                        float brokenTail = smoothstep(-0.3, 0.82, sin(uv.x * 40.0 + uv.y * 12.0));
                        edge += _ChargedEdge * brokenTail * exp(-highlight * highlight) * taper;
                        glow += _ChargedEdge * (0.55 * exp(-veil * veil) + 0.33 * sparks) * taper;
                    }
                }
                else if (_Shape < 1.5)
                {
                    float angle = uv.x * 6.2831853;
                    float wobble = 0.04 * sin(angle * 7.0) + 0.018 * sin(angle * 23.0 + _Reveal * 3.0);
                    float outer = (uv.y - 0.85 + wobble) * 15.0;
                    float inner = (uv.y - 0.38 - 0.06 * sin(angle * 11.0)) * 19.0;
                    float gaps = smoothstep(-0.65, 0.48, sin(angle * 13.0 + sin(angle * 5.0)));
                    edge = exp(-outer * outer) * (0.52 + 0.48 * gaps);
                    glow = 0.53 * exp(-0.16 * outer * outer) + 0.46 * exp(-inner * inner) * gaps;
                    glow *= smoothstep(0.0, 0.28, uv.y);
                }
                else
                {
                    float variation = sin(uv.x * 93.0 + uv.y * 13.0 - _Time.y * 19.0);
                    float band = uv.y - 0.80 + 0.035 * variation;
                    edge = exp(-470.0 * band * band);
                    glow = smoothstep(0.10, 0.67, uv.y) * (1.0 - smoothstep(0.81, 1.0, uv.y));
                    glow *= 0.49 + variation * 0.15 + 0.14 * sin(uv.y * 32.0 - uv.x * 19.0);
                    if (_Shape > 2.5)
                    {
                        // Broken parallel filaments run with the stroke and taper away at its tail.
                        float strands = 0.5 + 0.5 * sin(uv.y * 103.0 + 2.5 * sin(uv.x * 8.0));
                        float ink = smoothstep(0.78,0.98,strands) * smoothstep(0.12,0.8,uv.y);
                        glow = glow * 0.57 + ink * (0.24 + 0.42 * uv.x);
                        float secondary = (uv.y - 0.36 - 0.07 * sin(uv.x * 8.3)) / 0.028;
                        float filament = exp(-secondary * secondary);
                        // A broad coloured fringe stays visible as the thin strands recede.
                        float fringe = (uv.y - 0.63) / 0.22;
                        glow += 0.55 * exp(-fringe * fringe);
                        float hotTip = saturate(1.0 - abs(uv.x - _Reveal + 0.16) * 4.0);
                        filament += hotTip * exp(-48.0 * band * band);
                        edge = edge * 1.28 + filament * 0.77;
                        glow += exp(-secondary * secondary * 0.05) * 0.45;
                    }
                    if (_Shape > 0.5)
                    {
                        float roll = _Shape > 2.5
                            ? smoothstep(0.0, 0.22, uv.x) * (1.0 - smoothstep(_Reveal - 0.14, _Reveal, uv.x))
                            : 0.45 + 0.38 * sin(uv.x * 25.1327 + _Time.y * 8.0);
                        glow *= roll;
                        edge *= roll;
                    }
                }
                float3 core = lerp(input.color.rgb, float3(1, 0.95, 0.86), 0.56);
                return float4((input.color.rgb * glow + core * edge * 0.79) * input.color.a, 0);
            }
            ENDCG
        }
    }
}
