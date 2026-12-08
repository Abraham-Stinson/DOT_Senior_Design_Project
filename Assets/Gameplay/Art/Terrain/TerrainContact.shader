Shader "PirateGame/Terrain Contact"
{
    Properties
    {
        _Wood ("Footing wood", Color) = (.57,.35,.19,1)
        _ShadowOpacity ("Contact shadow opacity", Range(0,1)) = .22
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Wood;
                half _ShadowOpacity;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.world = TransformObjectToWorld(input.positionOS).xy;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings p) : SV_Target
            {
                float across = max(0,1 - abs(p.uv.x * 2 - 1));
                if (p.uv.y < 0)
                {
                    float shadow = smoothstep(0,.40,across) * smoothstep(0,1,-p.uv.y - 1);
                    return half4(.15h,.09h,.045h,shadow * _ShadowOpacity);
                }
                float grin = sin(p.world.y * 99 + sin(p.world.x*27)) * .045 + sin(p.world.y*176 - p.world.x*13) * .038;
                float board = smoothstep(.84,.99,frac(p.world.y*12 + sin(p.world.x*16)*.046));
                float bevel = smoothstep(.76,.98,p.uv.y) * .18 + smoothstep(0,.30,across) * .11;
                half3 wood = _Wood.rgb * (.64 + bevel + grin - .19 * board + .22 * p.uv.y);
                wood *= 1 - .18 * (1 - smoothstep(.00,.12,across));
                return half4(wood, smoothstep(0,.16,p.uv.y) * (.80 + .20 * smoothstep(0,.15,across)));
            }
            ENDHLSL
        }
    }
}
