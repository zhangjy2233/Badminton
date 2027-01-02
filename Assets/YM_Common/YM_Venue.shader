Shader "YM/Venue"
{
    Properties
    {
        _Horizon("Horizon",Color)=(.85,.94,1,1)
        _Evening("Evening",Range(0,1))=0
        _BakedLight("Depth and light",2D)="black" {}
        _Venue("Venue number",Float)=1
        _Mist("Distance haze",Range(0,2))=1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Horizon;
            half _Evening, _Mist;
            float _Venue;
            CBUFFER_END
            TEXTURE2D(_BakedLight); SAMPLER(sampler_BakedLight);

            struct Input
            {
                float3 p : POSITION;
                float3 n : NORMAL;
                half4 c : COLOR;
                float2 surface : TEXCOORD0;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half4 color : COLOR;
                half3 normal : TEXCOORD1;
                float2 surface : TEXCOORD2;
            };
            Varyings Vert(Input input)
            {
                Varyings o;
                o.world=TransformObjectToWorld(input.p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(input.n);
                o.surface=input.surface;
                o.color=half4(SRGBToLinear(input.c.rgb),1);
                return o;
            }

            float randomCell(float2 v)
            {
                float3 p=frac(v.xyx * float3(.1031,.11369,.13787));
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            float fieldNoise(float2 p)
            {
                float2 baseCell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(randomCell(baseCell),randomCell(baseCell+float2(1,0)),f.x),
                            lerp(randomCell(baseCell+float2(0,1)),randomCell(baseCell+1),f.x),f.y);
            }

            half occlusion(float3 w)
            {
                float2 uv=(w.xz+w.y*float2(.59,.39))/48+float2(.5,.30);
                const float t=.44/512;
                float4 tap;
                tap.x=SAMPLE_TEXTURE2D_LOD(_BakedLight,sampler_BakedLight,uv+float2(t,t),0).a;
                tap.y=SAMPLE_TEXTURE2D_LOD(_BakedLight,sampler_BakedLight,uv+float2(-t,t),0).a;
                tap.z=SAMPLE_TEXTURE2D_LOD(_BakedLight,sampler_BakedLight,uv+float2(t,-t),0).a;
                tap.w=SAMPLE_TEXTURE2D_LOD(_BakedLight,sampler_BakedLight,uv-float2(t,t),0).a;
                float fade=saturate(9*(.5-max(abs(uv.x-.5),abs(uv.y-.5))));
                return dot(smoothstep(.13,.43,tap*(255.0/14.0)-w.y),float4(.25,.25,.25,.25))*fade;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 n=SafeNormalize(i.normal);
                half3 eye=normalize(GetCameraPositionWS()-i.world);
                half3 r=reflect(-eye,n);
                half3 c=i.color.rgb;
                float3 w=i.world;
                float kind=floor(i.surface.x+.5);
                half up=saturate(.5+.5*n.y);
                half sun=saturate(dot(n,half3(-.48,.82,-.31)));
                // Shared warm key, cool bounce and a soft terminator. Use the
                // same light direction in timber, foliage, brick and hardware.
                half3 ambient=lerp(half3(.286,.257,.34),half3(.90,.974,1.05),up);
                half wrap=smoothstep(.01,.76,sun);
                half3 lit=ambient+half3(.73,.584,.347)*(.58*sun+.42*wrap);
                half edge=1-saturate(dot(n,eye));
                edge=edge*edge*edge;
                half rim=edge*up*(.18+.82*sun);
                lit+=half3(.16,.114,.064)*rim;
                half3 rgb=c*lit*i.surface.y;
                float dist=distance(GetCameraPositionWS(),w);
                float2 faceUV=abs(n.z)>.5 ? w.xy : w.zy;
                if (abs(n.y)>.65) faceUV=w.xz;

                if (kind==1) // window panes
                {
                    half light=saturate(.48+r.y*1.28+.075*sin(w.x*.61+w.z*.53));
                    float pane=faceUV.x*.61+faceUV.y*.85+dot(r.xz,float2(.75,.67));
                    float band=frac(pane*.43);
                    float aa=min(.16,fwidth(pane)*.25+.01);
                    half streak=smoothstep(.022-aa,.022+aa,band)*(1-smoothstep(.18-aa,.18+aa,band));
                    streak+=.74*smoothstep(.242-aa,.242+aa,band)*(1-smoothstep(.268-aa,.268+aa,band));
                    half3 skyTint=lerp(half3(.33,.73,1),half3(.44,.32,.68),_Evening);
                    rgb=lerp(c*half3(.47,.52,.66),c*1.08+skyTint*.24,light);
                    rgb*=.96+.08*sin(.96*w.y+faceUV.x*.49);
                    rgb+=_Horizon.rgb*(.143*streak*(1-.64*_Evening)+.11*edge);
                }
                else if (kind==2 || kind==11)
                {
                    rgb=c*lerp(1.08,1.48,_Evening);
                    if (_Venue==7) rgb*=.77+.24*abs(sin(1.81*w.y+w.x*.38+w.z*.65));
                    if (kind==11)
                    {
                        // Warm paper shades fade to deeper red at the rims.
                        half belt=1-saturate(abs(n.y));
                        rgb*=.67+.41*belt;
                        rgb+=half3(.25,.106,.024)*(.24+.76*belt);
                    }
                }
                else if (kind==3)
                {
                    half shine=saturate(dot(r,half3(-.63,.71,-.31)));
                    rgb+=.185*c*up+half3(.98,.935,.81)*(.32*pow(shine,14)+.093*rim);
                    rgb+=_Horizon.rgb*.075*edge;
                }
                else if (kind==4 || kind==10)
                {
                    rgb=lerp(rgb,c,kind==4?.15:.31);
                    if (kind==4)
                    {
                        float2 leaves=w.xy+w.zy*float2(.41,.33);
                        float cluster=fieldNoise(leaves*4.1);
                        float fleck=fieldNoise(leaves*14.4);
                        half detail=saturate(1-max(fwidth(leaves.x),fwidth(leaves.y))*9);
                        half flecks=smoothstep(.58,.79,cluster*.67+fleck*.33)*detail;
                        rgb*=.84+.28*cluster+.077*fleck;
                        rgb=lerp(rgb*half3(.81,.89,1.04),rgb*half3(1.12,1.066,.94),up);
                        rgb+=half3(.122,.092,.016)*flecks*up;
                        rgb+=edge*up*c*.20;
                    }
                    else
                    {
                        rgb=lerp(rgb*half3(.67,.787,.975),rgb*half3(.98,.992,1),.13+.87*sun);
                        rgb+=half3(.10,.115,.165)*rim;
                        rgb=lerp(rgb,min(1.06,.684+.33*rgb),smoothstep(.58,1.13,rgb));
                    }
                }
                else if (kind==8 || kind==9)
                {
                    if (kind==8)
                    {
                        float2 block=faceUV*float2(1.32,2.78);
                        block.x+=.5*frac(.5*floor(block.y))*2;
                        float2 edge=abs(frac(block)-.5);
                        float2 width=max(.001,fwidth(block));
                        float2 mortar=saturate((edge-.478)/width+.5);
                        rgb*=.91+.18*randomCell(floor(block))-.17*max(mortar.x,mortar.y);
                    }
                    else
                    {
                        float2 grainUV=faceUV*float2(2.16,21.64);
                        float bend=1.74*sin(grainUV.x+sin(faceUV.y*1.46))+sin(grainUV.y*.79);
                        half detail=saturate(1-.47*fwidth(grainUV.y));
                        rgb*=1+(.054*sin(grainUV.y*1.84+bend)+.023*sin(grainUV.y*3.84+2*bend))*detail;
                    }
                }
                if (kind!=2 && kind!=11)
                {
                    // Indoor gym fixtures and walls project across the stands.
                    // Keep the baked vertex contact lighting without that sun pass.
                    half shade=0;
                    if (_Venue!=1) shade=occlusion(w);
                    rgb*=1-shade*half3(.447,.363,.231);
                    rgb+=c*half3(.054,.031,.013)*saturate(1-.33*w.y)*(1-shade*.75);
                    if (_Venue==1 || _Venue==5)
                    {
                        float sunbeam=smoothstep(.25,.6,sin(.87*w.x-.73*w.y+.36*w.z));
                        rgb+=half3(.145,.091,.036)*sunbeam*(.35+.65*sun)*(1-shade);
                    }
                    if (_Venue==7)
                    {
                        float lantern=sin(.999*w.z+.7)*.5+.5;
                        float pool=saturate(1-abs(w.y-2.12)*.4);
                        rgb*=half3(.73,.58,.89);
                        rgb+=half3(.22,.051,.008)*pool*pool*lantern;
                    }
                    if (_Venue==10)
                        rgb+=half3(.059,.035,.10)*pow(saturate(dot(n,eye)),3)*(.47+.48*sin(w.x*1.81));
                }
                half fog=saturate((dist-13)*.0122*_Mist);
                fog=fog*fog*(2.4-1.5*fog);
                rgb=lerp(rgb,_Horizon.rgb,fog);
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}

