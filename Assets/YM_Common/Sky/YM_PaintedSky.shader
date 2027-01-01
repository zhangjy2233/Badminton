Shader "YM/PaintedSky"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Sky painting", 2D)="white" {}
        _Heading("Horizontal orientation (cos, sin)", Vector)=(1,0,0,0)
        _Horizon("Image height at horizon", Range(0,0.45))=0.14
        _PitchScale("Vertical scale", Range(.5,2))=1.3
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Heading;
                float _Horizon, _PitchScale;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                // URP's camera sky pass already cancels camera translation.
                o.position = TransformObjectToHClip(position);
                o.ray = position;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                // Fold the non-tiling panorama gently at the sides. The same
                // world direction always samples the same pixel, also at high lob.
                float u = .5 + .5 * dot(d.xz, _Heading.xy) / max(.7,length(d.xz));
                float v = _Horizon + _PitchScale * asin(clamp(d.y, -1, 1));
                return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(float2(u,v))).rgb, 1);
            }
            ENDHLSL
        }
    }
}
