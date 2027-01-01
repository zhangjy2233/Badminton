Shader "YM/Water"
{
    Properties
    {
        _Reflection ("Reflected geometry", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Reflection;
            CBUFFER_END

            struct Input
            {
                float3 pos : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                float2 surface : TEXCOORD0;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 color : COLOR;
                float depth : TEXCOORD1;
            };

            // The riverbed pass reuses a few existing meshes with a negative
            // vertical scale. It needs neither a second camera nor a render target.
            Varyings Vert(Input i)
            {
                Varyings o;
                float3 p=TransformObjectToWorld(i.pos);
                o.depth=0;
                half3 color=SRGBToLinear(i.color.rgb);
                if (_Reflection>.5)
                {
                    float level=TransformObjectToWorld(float3(0,0,0)).y*.5;
                    float d=level-p.y;
                    o.depth=d;
                    float t=_Time.y;
                    float amount=saturate(d*1.75);
                    p.x+=amount*(.061*sin(8*p.y+3.8*p.z+t)+.032*sin(5.3*p.x+4.1*p.y-t));
                    p.y+=amount*.066*sin(2.6*p.x+5.2*p.y-.9*t);
                    // Original, pre-reflection normals preserve the sunny side.
                    half sun=saturate(dot(i.normal,half3(-.48,.82,-.31)));
                    color*=i.surface.y*(.67+sun*.54+i.normal.y*.18);
                    color=lerp(color,half3(.29,.53,.68),saturate(distance(GetCameraPositionWS(),p)*.005));
                }
                o.world=p;
                o.pos=TransformWorldToHClip(p);
                o.color=color;
                return o;
            }

            float seed(float2 p)
            {
                float3 q=frac(p.xyx*float3(.087,.126,.138));
                q+=dot(q,q.zxy+31.24);
                return frac((q.x+q.y)*q.z);
            }
            float noiseAt(float2 p)
            {
                float2 base=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(seed(base),seed(base+float2(1,0)),f.x),
                            lerp(seed(base+float2(0,1)),seed(base+1),f.x),f.y)-.5;
            }

            half4 Frag(Varyings i):SV_Target
            {
                if (_Reflection>.5)
                {
                    clip(i.depth);
                    return half4(i.color,1);
                }
                float2 p=i.world.xz;
                float time=_Time.y;
                float eddy=noiseAt(p*float2(1.09,.79)+time*float2(.098,-.23));
                float a=p.x*2+p.y*.7+eddy*5.18;
                float tide=sin(11*p.y+sin(a+time)*1.4+time*.9);
                float ripple=sin(23*p.y+2*sin(.5*a-time*.62)-time*1.3);
                float longWave=noiseAt(p*float2(1.17,2.36)+float2(.23*time,eddy+time*.56));
                float footprint=max(fwidth(p).x,fwidth(p).y);
                float detail=saturate(1.27-footprint*2.94);
                float wave=lerp(longWave+eddy,eddy+.44*tide+.38*ripple,detail);
                half glint=smoothstep(1.49,2.12,tide+ripple+eddy*.6)*detail;
                half fresnel=pow(1-saturate(normalize(GetCameraPositionWS()-i.world).y),4);
                half3 color=i.color*(.84+.11*wave);
                color+=half3(.26,.41,.45)*glint+half3(.023,.051,.069)*fresnel;
                half opacity=saturate(.865-.14*fresnel+.095*wave+.18*glint);
                return half4(color,opacity);
            }
            ENDHLSL
        }
    }
}
