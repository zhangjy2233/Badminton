Shader "Badminton/FireShader3D"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Flame Shape", 2D) = "white" {}
        [HDR] _Color ("Flame Color", Color) = (1.5, 0.75, 0.12, 1)
        _Speed ("Scroll Speed", Vector) = (0.35, -0.5, 0, 0)
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent+5"
            "RenderPipeline"="UniversalPipeline"
            "IgnoreProjector"="True"
        }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Fire3DAdditive"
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
                float4 _MainTex_ST;
                half4 _Color;
                float4 _Speed;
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
                float t = _Time.y;
                // Gentle dancing flame wave anchored at base (v=0) and flickering smoothly toward tips (v=1)
                float2 uv = IN.uv;
                float sway = sin(uv.y * 8.0 - t * 6.5 + uv.x * 6.2831853) * 0.045 * uv.y;
                float2 uvA = float2(frac(uv.x + t * 0.28 + sway), saturate(uv.y));
                float2 uvB = float2(frac(uv.x - t * 0.19 - sway * 0.7), saturate(uv.y * 0.92 + 0.04));

                half4 texA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvA);
                half4 texB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvB);
                half maskA = max(texA.r, max(texA.g, texA.b));
                half maskB = max(texB.r, max(texB.g, texB.b));
                half flame = saturate(maskA * 0.72 + maskB * 0.45);
                // Smooth fade at top tip so edges never clip
                flame *= smoothstep(1.0, 0.72, uv.y);

                half3 rgb = _Color.rgb * IN.color.rgb * flame;
                half alpha = saturate(flame * _Color.a * IN.color.a);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
