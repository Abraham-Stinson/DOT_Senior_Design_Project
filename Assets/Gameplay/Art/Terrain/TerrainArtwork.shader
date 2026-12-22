Shader "PirateGame/Terrain Artwork"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork RGBA", 2D) = "white" {}
        [PerRendererData] _VisibilityMask ("Runtime visibility", 2D) = "white" {}
        [PerRendererData] _CutRock ("Shade rock on newly exposed edges", Float) = 0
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

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_VisibilityMask); SAMPLER(sampler_VisibilityMask);
            half _CutRock;

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 art = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half2 cut = SAMPLE_TEXTURE2D(_VisibilityMask, sampler_VisibilityMask, input.uv).rg;
                art.a *= cut.r;
                half3 fracture = art.rgb * half3(0.39, 0.28, 0.20) + half3(0.035, 0.013, 0.005);
                art.rgb = lerp(art.rgb, fracture, cut.g * cut.r * _CutRock);
                return art;
            }
            ENDHLSL
        }
    }
}
