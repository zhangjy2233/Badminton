Shader "YM/WovenNet"
{
    Properties {  }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv;
                o.col=color;
                return o;
            }
            // Smooth footprint with a fixed integrated thread width.
            half4 Frag(Varyings i):SV_Target
            {
                float2 grid = i.uv * float2(112,12);
                float2 width = fwidth(grid);
                float2 radius = clamp(width*1.14,.106,.5);
                float2 distance = abs(frac(grid+.5)-.5);
                float2 threads = (1-smoothstep(0,radius,distance))*(.106/radius);
                threads = lerp(threads,.106,smoothstep(.32,.65,width));
                float ink = threads.x + threads.y - threads.x*threads.y;
                return half4(i.col.rgb,.055+.82*ink);
            }
            ENDHLSL
        }
    }
}
