Shader "YM/Venue"
{
    Properties
    {
        _Horizon("Horizon",Color)=(.85,.94,1,1)
        _HighSky("Zenith",Color)=(.18,.53,.93,1)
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
            half4 _Horizon, _HighSky;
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
                half3 ambient=lerp(half3(.32,.31,.42),half3(.93,1,1.08),up);
                half3 lit=ambient+half3(.76,.61,.35)*sun;
                half3 rgb=c*lit*i.surface.y;
                float dist=distance(GetCameraPositionWS(),w);
                float2 faceUV=abs(n.z)>.5 ? w.xy : w.zy;
                if (abs(n.y)>.65) faceUV=w.xz;

                if (kind==5)
                {
                    // World-space sky dome. The clouds and horizon silhouettes
                    // are separate volumes in front of it.
                    half h=saturate(-eye.y*2.75+.08);
                    half3 sky=lerp(_Horizon.rgb,_HighSky.rgb,1-pow(1-h,2.2));
                    half glint=saturate(dot(-eye,half3(-.41,.30,.86)));
                    return half4(sky+half3(1,.89,.63)*pow(glint,28)*.19*(1-_Evening),1);
                }
                if (kind==1) // window panes
                {
                    half light=saturate(.45+r.y*.95+.11*sin(w.x*.85+w.z*.31));
                    half gleam=smoothstep(.72,.94,sin(faceUV.x*.87+faceUV.y*1.74));
                    rgb=lerp(c*.57,c*1.18+_Horizon.rgb*.16,light);
                    rgb=rgb*(.87+.14*sin(.95*w.y+faceUV.x*.55))+.085*gleam;
                    rgb+=.13*pow(saturate(1-dot(n,eye)),3);
                }
                else if (kind==2 || kind==11)
                {
                    rgb=c*lerp(1.08,1.48,_Evening);
                    if (_Venue==7) rgb*=.77+.24*abs(sin(1.81*w.y+w.x*.38+w.z*.65));
                    if (kind==11) rgb+=half3(.27,.10,.02)*(.55+.45*n.y);
                }
                else if (kind==3)
                {
                    rgb+=.22*c*up+.30*pow(saturate(dot(r,half3(-.63,.71,-.31))),12);
                }
                else if (kind==4 || kind==10)
                {
                    rgb=lerp(rgb,c,kind==4?.15:.31);
                    if (kind==4)
                    {
                        float2 leaves=w.xy+w.zy*float2(.41,.33);
                        float cluster=fieldNoise(leaves*5.2);
                        float fleck=fieldNoise(leaves*17.1);
                        rgb*=.83+.28*cluster+.13*fleck;
                        rgb+=half3(.134,.101,.019)*smoothstep(.56,.79,cluster*.6+fleck*.4)*up;
                    }
                    rgb+=pow(saturate(1-dot(eye,n)),3)*up*c*.22;
                }
                else if (kind==7)
                {
                    rgb=lerp(_Horizon.rgb,c,.27+.72*up)*(.85+.16*sun);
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
                        rgb*=1+.05*sin(faceUV.y*36+2*sin(faceUV.x*2)+sin(faceUV.y*17));
                    }
                }
                if (kind!=2 && kind!=11 && kind!=7)
                {
                    half shade=occlusion(w);
                    rgb*=1-shade*half3(.42,.355,.235);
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
                if (kind==7) fog*=.18;
                rgb=lerp(rgb,_Horizon.rgb,fog);
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}

