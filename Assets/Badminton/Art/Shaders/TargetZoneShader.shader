Shader "Shader Graphs/TargetZoneShader"
{
    Properties
    {
        _Size ("Size", Float) = 1.08
        _Color ("Color", Color) = (1, 1, 1, 0.75)
        _BorderWidth ("Border Width", Range(0.01, 0.5)) = 0.12
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Size;
                half4 _Color;
                float _BorderWidth;
                float4 _MainTex_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = (IN.uv - 0.5) * 2.0;
                float dist = length(centered);
                float radius = saturate(1.0 / max(_Size, 0.01));
                float outer = 1.0 - smoothstep(radius - 0.03, radius, dist);
                float inner = smoothstep(radius - _BorderWidth - 0.03, radius - _BorderWidth, dist);
                float ring = outer * max(inner, 0.22);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = _Color * IN.color * tex;
                col.a *= ring;
                return col;
            }
            ENDHLSL
        }
    }
}
