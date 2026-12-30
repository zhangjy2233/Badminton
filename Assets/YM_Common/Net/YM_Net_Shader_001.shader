Shader "YM/NetPosts"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; half3 color : COLOR; };
            Varyings Vert(float3 p:POSITION, half4 color:COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.color = color.rgb;
                return o;
            }
            half4 Frag(Varyings i):SV_Target { return half4(i.color,1); }
            ENDHLSL
        }
    }
}
