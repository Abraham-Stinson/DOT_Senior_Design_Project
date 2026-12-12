Shader "PirateGame/UI/ObjectiveSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Hole ("Center and half extent in UI units", Vector) = (0,0,0,0)
        _Area ("Area and feather", Vector) = (1920,1080,24,20)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _Hole, _Area;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Output Vert(Input input)
            {
                Output output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            fixed4 Frag(Output input) : SV_Target
            {
                float2 pixelPosition = (input.uv - .5) * _Area.xy;
                float radius = min(_Area.w, min(_Hole.z, _Hole.w));
                float2 d = abs(pixelPosition - _Hole.xy) - _Hole.zw + radius;
                float distance = length(max(d, 0)) + min(max(d.x, d.y), 0) - radius;
                fixed4 color = input.color;
                color.a *= _Hole.z > 0 ? smoothstep(0, _Area.z, distance) : 1;
                return color;
            }
            ENDCG
        }
    }
}
