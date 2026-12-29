Shader "Shader Graphs/Fire shader UI"
{
    Properties
    {
        _MainTex ("Fire Mask", 2D) = "white" {}
        _Noise ("Noise Texture", 2D) = "gray" {}
        _Color ("Tint", Color) = (1, 0.85, 0.35, 1)
        _Speed ("Speed", Vector) = (0, -0.7, 0, 0)
        _Intensity ("Intensity", Float) = 1.15
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
            "IgnoreProjector"="True"
            "PreviewType"="Plane"
        }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FireUI"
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
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Speed;
                float _Intensity;
                float4 _MainTex_ST;
                float4 _Noise_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Compact stylized cartoon flame peeking right above the Trophy Cup rim (matches original screenshots!)
                // Remap UV slightly downward/inward so the flame stays tight & cute right above the cup
                float2 maskUv = float2((IN.uv.x - 0.5) * 1.45 + 0.5, IN.uv.y * 1.35);
                half inBounds = step(0.0, maskUv.x) * step(maskUv.x, 1.0) * step(0.0, maskUv.y) * step(maskUv.y, 1.0);
                half baseMask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(maskUv)).r * inBounds;

                // Upward-scrolling stylized Voronoi tongues (BakedNoiseFire.png)
                float2 nUv1 = IN.uv * float2(1.7, 1.3) + _Speed.xy * (_Time.y * 1.25);
                float2 nUv2 = IN.uv * float2(2.8, 2.1) + _Speed.xy * (_Time.y * 1.7) + float2(0.41, 0.17);
                half noise = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, nUv1).r * 0.65
                           + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, nUv2).r * 0.35;

                // High threshold produces the crisp stylized cartoon flame silhouette (zero black box!)
                half shaped = baseMask * (0.45 + 0.85 * noise) - (1.0 - baseMask) * 0.35;
                half outerFlame = smoothstep(0.30, 0.52, shaped);
                half innerCore  = smoothstep(0.54, 0.78, shaped);

                half3 outerCol = IN.color.rgb * _Color.rgb;
                half3 rgb = lerp(outerCol, half3(1.0, 0.99, 0.92), innerCore) * _Intensity;
                half alpha = saturate(outerFlame * IN.color.a * _Color.a * 0.95);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
