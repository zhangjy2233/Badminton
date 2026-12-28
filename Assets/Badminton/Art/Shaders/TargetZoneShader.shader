Shader "Badminton/TargetZoneShader"
{
    Properties
    {
        _Color ("Color", Color) = (0, 0, 0, 0.5)
        _Size ("Size", Float) = 1.0
        _CircleSize ("CircleSize", Float) = 1.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "TargetZoneCircle"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Size;
                float _CircleSize;
                float _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Procedural anti-aliased soft circular disc on Unity Plane UV [0..1]x[0..1]
                float2 centered = (IN.uv - 0.5) * 2.0;
                float dist = length(centered);

                float outerR = clamp(min(_Size, _CircleSize), 0.1, 1.0);
                float feather = max(0.04, _Smoothness * outerR);
                float innerR = max(0.0, outerR - feather);

                // Smooth radial falloff from center (1) to outer edge (0)
                float mask = 1.0 - smoothstep(innerR, outerR, dist);
                // Soften peak falloff nicely for high smoothness values (authentic soft floor shadow)
                mask = pow(saturate(mask), lerp(1.0, 1.35, _Smoothness));

                half alpha = _Color.a * (half)mask;
                if (alpha <= 0.002h) discard;
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
