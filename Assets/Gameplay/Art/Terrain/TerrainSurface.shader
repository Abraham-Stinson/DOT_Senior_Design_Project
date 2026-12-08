Shader "PirateGame/Terrain Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Terrain data", 2D) = "white" {}
        _SoilTile ("Soil and rock RGB", 2D) = "white" {}
        _GrassTile ("Grass RGB", 2D) = "white" {}
        _CutTile ("Cut RGB", 2D) = "white" {}
        _Grass ("Grass", Color) = (0.48,0.67,0.23,1)
        _Loam ("Loam", Color) = (0.73,0.50,0.30,1)
        _Stone ("Stone", Color) = (0.88,0.68,0.43,1)
        _Cut ("Cut", Color) = (0.34,0.19,0.105,1)
        _Surface ("Grass, damage width, strength, tile size", Vector) = (0.16,0.24,0.8,2.56)
        _GrassShape ("Blade height, drape, foreground, rock scale", Vector) = (0.085,0.12,0.82,1)
        _Foreground ("Foreground pass", Float) = 0
        _TileWeights ("Soil, grass, cut", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_SoilTile); SAMPLER(sampler_SoilTile);
            TEXTURE2D(_GrassTile); SAMPLER(sampler_GrassTile);
            TEXTURE2D(_CutTile); SAMPLER(sampler_CutTile);
            CBUFFER_START(UnityPerMaterial)
                half4 _Grass, _Loam, _Stone, _Cut, _Surface, _TileWeights, _GrassShape;
                half _Foreground;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.world = TransformObjectToWorld(input.positionOS).xy;
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            half3 Earth(float2 world, half altitude)
            {
                float2 p = world * _GrassShape.w;
                float course = p.y + .12 * Noise(p * float2(2.9, 1.2)) + .10 * Noise(p * .46);
                float strata = Noise(float2(p.x * 1.32, course * 6.2));
                float paint = Noise(p * 9.5) * .63 + Noise(p * 25) * .37;
                float density = Noise(p * float2(1.10, 1.74));
                float2 sites = float2(p.x * 1.75, course * 3.6);
                float2 cell = floor(sites);
                float face = 0, rim = 0, hue = 0, slope = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 id = cell + float2(x,y);
                    float pick = Hash(id + 71);
                    float2 center = id + float2(Hash(id), Hash(id + 23)) * float2(.82,.46) + float2(.09,.27);
                    float2 axes = float2(.20 + .56 * Hash(id + 14), .17 + .32 * Hash(id + 9));
                    float2 f = (sites - center) / axes;
                    f.x += f.y * (pick - .5) * .32;
                    float shape = pow(abs(f.x), 2.6) + pow(abs(f.y), 2.35) + (paint - .5) * .25;
                    float present = smoothstep(.21,.53,pick + (density - .5) * .53);
                    float candidate = (1 - smoothstep(.58,1.0,shape)) * present;
                    if (candidate > face)
                    {
                        face = candidate;
                        hue = Hash(id + 33);
                        slope = saturate(.53 - f.y * .34 - f.x * .14);
                    }
                    rim = max(rim, (1 - smoothstep(.8,1.35,shape)) * present);
                }
                float pebbles = smoothstep(.67,.90,Noise(float2(p.x * 12, course * 24))) * (1 - face);
                half3 clay = _Loam.rgb * (.82 + .24 * strata + .12 * paint);
                half3 rock = _Stone.rgb * (.71 + .16 * hue + .23 * slope + .10 * paint);
                half3 earth = clay * (1 - .19 * rim) + _Stone.rgb * pebbles * .16;
                return lerp(earth, rock, face) * lerp(.57h,1.09h,saturate(altitude * 1.5h));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 data = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float depth = data.r * (52.0 / 64.0) - (12.5 / 64.0);
                float damageDistance = (1 - data.g) * (25.0 / 64.0);
                float damage = 1 - smoothstep(.008, max(.025, _Surface.y), damageDistance);
                float2 p = input.world;
                float clump = Noise(float2(p.x * 8.6, p.y * 2.0));
                float swath = Noise(float2(p.x * 3.0, p.y * 1.15));
                float lean = depth * lerp(-13.5, 17, clump) + depth * depth * 15;
                float blades = Noise(float2(p.x * 48 + lean, p.y * 3.1));
                float tips = Noise(float2(p.x * 81 + lean, p.y * 4.7));
                float height = _GrassShape.x * (.23 + .50 * clump + .29 * swath + .21 * tips);
                float drape = _Surface.x * (.64 + .53 * swath + .22 * clump) +
                    _GrassShape.y * saturate(blades*.8 + tips*.55);
                float above = smoothstep(-height - .012, -height + .012, depth);
                float hanging = 1 - smoothstep(drape - .012, drape + .019, depth);
                float grassMask = above * hanging * step(.91, data.b) *
                    (1 - smoothstep(.03,.44,damage)) * (1 - step(.985,data.g));
                float solid = smoothstep(.19,.81,data.a);
                float shade = saturate(depth / max(drape,.05));
                half3 leaf = _Grass.rgb * lerp(1.34h,.59h,shade) * (.82 + .14 * blades + .20 * tips + .14 * clump);
                leaf = lerp(leaf, leaf * half3(1.09,1.08,.84), (1 - shade) * swath * .68);
                if (_TileWeights.y > 0)
                    leaf = lerp(leaf, SAMPLE_TEXTURE2D(_GrassTile, sampler_GrassTile,
                        float2(p.x / _Surface.w, shade)).rgb, _TileWeights.y);

                if (_Foreground > .5)
                {
                    // Split coverage at the contact level. Only varying tips cross an object's base.
                    half coverage = grassMask * _GrassShape.z *
                        (1 - smoothstep(.12,.24,depth)) * lerp(.52,.99,smoothstep(.26,.65,blades));
                    clip(coverage - .022h);
                    return half4(leaf * (.89 + .15 * clump), coverage);
                }

                half alpha = max(solid,grassMask);
                clip(alpha - .02h);
                if (solid < .02h) return half4(leaf,grassMask);
                float2 tiled = p / _Surface.w;
                half3 soil = Earth(p, input.uv.y);
                if (_TileWeights.x > 0)
                    soil = lerp(soil, SAMPLE_TEXTURE2D(_SoilTile, sampler_SoilTile, tiled).rgb *
                        lerp(.54h,1.03h,saturate(input.uv.y * 1.42h)), _TileWeights.x);

                half3 exposed = _Cut.rgb * (.78 + .33 * Noise(p * float2(12, 20))) + soil * .22h;
                if (_TileWeights.z > 0)
                    exposed = lerp(exposed, SAMPLE_TEXTURE2D(_CutTile, sampler_CutTile, tiled).rgb, _TileWeights.z);
                half3 bed = lerp(soil, exposed, damage * _Surface.z);
                return half4(lerp(bed * (1 - .11 * grassMask),leaf,grassMask), alpha);
            }
            ENDHLSL
        }
    }
}
