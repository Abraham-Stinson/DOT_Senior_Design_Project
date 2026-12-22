Shader "Hidden/BoomAndBalloon/Muted Environment Preview"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _VisibilityMask ("Terrain visibility", 2D) = "white" {}
        _Grade ("RGB gain and saturation", Vector) = (1, 1, 1, 0.8)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_VisibilityMask); SAMPLER(sampler_VisibilityMask);
            CBUFFER_START(UnityPerMaterial)
                half4 _Grade;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 art = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                art.a *= SAMPLE_TEXTURE2D(_VisibilityMask, sampler_VisibilityMask, input.uv).r;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                art.rgb = LinearToSRGB(art.rgb);
                #endif
                half luma = dot(art.rgb, half3(0.2126, 0.7152, 0.0722));
                art.rgb = saturate(lerp(luma.xxx, art.rgb, _Grade.a) * _Grade.rgb);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                art.rgb = SRGBToLinear(art.rgb);
                #endif
                return art;
            }
            ENDHLSL
        }
    }
}
