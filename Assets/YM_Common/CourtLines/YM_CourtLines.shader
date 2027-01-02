Shader "YM/CourtLines"
{
    Properties
    {
        _Line ("Lines", Color) = (.936,1,.98,1)
        [MainTexture] _BaseMap ("Ground lighting", 2D) = "black" {}
        _Floor ("Floor colour", Color) = (.91,.66,.35,1)
        _Venue ("Venue number", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Line, _Floor;
            float _Venue;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 local : TEXCOORD1;
            };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.local = p;
                o.uv = uv;
                return o;
            }

            float cell(float2 v)
            {
                float3 p=frac(v.xyx*float3(.1031,.11369,.13787));
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            float grain(float2 p)
            {
                float2 g=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(cell(g),cell(g+float2(1,0)),f.x),
                            lerp(cell(g+float2(0,1)),cell(g+1),f.x),f.y)-.5;
            }
            float joint(float2 tiles,float2 footprint,float width)
            {
                float2 edge=.5-abs(frac(tiles)-.5);
                float2 coverageXY=saturate((width-edge)/max(.0001,footprint)+.5)
                           *saturate(2*width/max(.0001,footprint));
                return max(coverageXY.x,coverageXY.y);
            }

            half3 venue(Varyings i)
            {
                // The centre and the extension meet exactly in court metres.
                // The only texture contains lighting data, never a projected picture.
                float2 p=i.local.xz;
                half4 lighting=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p/32+.5);
                float pixel=max(fwidth(p).x,fwidth(p).y);
                half coarse=grain(p*8)*saturate(1-4*pixel);
                half fine=grain(p*54)*saturate(1-32*pixel);
                half3 c=_Floor.rgb*(1+.036*coarse+.04*fine);
                half sun=lighting.g;
                half warm=lighting.b;
                if (_Venue==1 || _Venue==5)
                {
                    float2 plank=_Venue==5?p.yx:p;
                    float2 board=plank/float2(.24,1.82);
                    float2 footprint=fwidth(board);
                    board.y+=cell(float2(floor(board.x),13));
                    float tint=cell(floor(board));
                    float strand=sin(51*board.x+4*tint+sin(3*board.y)+sin(board.x*11));
                    float fibre=sin(97*board.x+sin(17*board.x)+4*tint);
                    c*=.91+.17*tint+(.019*strand+.014*fibre)*saturate(1-11*footprint.x);
                    c*=1-.15*joint(board,footprint,.006);
                    float shafts=sin(.79*p.x+.28*p.y);
                    c+=half3(.11,.075,.036)*smoothstep(.14,1,shafts)*smoothstep(-6,6,p.y);
                }
                else if (_Venue==4 || _Venue==7 || _Venue==8 || _Venue==9)
                {
                    float2 tiles=p/(_Venue==4?float2(1.4,.8):float2(1.08,1.08));
                    float2 footprint=fwidth(tiles);
                    if (_Venue==4) tiles.x+=.5*floor(tiles.y);
                    c*=.955+.09*cell(floor(tiles))-.27*joint(tiles,footprint,.009);
                    c+=.014*pow(abs(sin(.84*p.y-.55*p.x)),8)*saturate(1-2*pixel);
                    if (_Venue==7)
                    {
                        float reflected=pow(saturate(sin(p.x*2.3+p.y*.33)),4);
                        c+=half3(.091,.028,.008)*reflected*(.65+coarse*.45+fine*.31);
                    }
                }
                else if (_Venue==3 || _Venue==11)
                {
                    // Low-frequency mottling fades naturally along the distant path.
                    c*=1+.075*coarse+.105*grain(p*.49)+.074*grain(p*1.73)*saturate(1-1.65*pixel);
                }
                else
                {
                    c*=1+.112*fine+.038*coarse;
                }
                float vignette=smoothstep(2.8,9,abs(p.x))+.55*smoothstep(3.5,11,-p.y);
                c*=1-.11*vignette;
                c*=1-lighting.r*.66;
                c*=1-sun*half3(.42,.35,.21);
                if (_Venue==3 || _Venue==6 || _Venue==8 || _Venue==4)
                {
                    float dapple=grain(p*2.9)+.43*coarse;
                    c+=half3(.134,.129,.069)*sun*smoothstep(-.05,.3,dapple);
                }
                if (_Venue==3 || _Venue==7 || _Venue==8 || _Venue==11)
                {
                    half haze=smoothstep(17,68,p.y);
                    half3 tint=_Venue==7?half3(.24,.112,.29):_Venue==11?half3(.81,.93,1):half3(.634,.746,.815);
                    c=lerp(c,tint,haze*.81);
                }
                c+=warm*half3(.36,.15,.038);
                return c;
            }

            // Pixel footprint is taken before abs/min. A distant stripe may be thinner
            // than one pixel, especially in the oblique home and end cameras.
            float stripe(float distanceToAxis, float radius, float pixel)
            {
                float halfPixel = max(.4, pixel*.68);
                return saturate((min(radius,distanceToAxis+halfPixel)
                    - max(-radius,distanceToAxis-halfPixel))/(2*halfPixel));
            }

            // Both floor meshes share local metres, but the surround has no court UVs.
            // Use millimetres so stripe's minimum filter width stays sub-millimetre.
            float outerLine(float2 metres)
            {
                float2 pixel = fwidth(metres) * 1000;
                const float radius = 308;
                float2 corner = abs(metres) * 1000 - (float2(3875,7453) - radius);
                float2 normal = max(corner,0);
                float arc = length(normal);
                float distance = arc + min(max(corner.x,corner.y),0) - radius;
                float width = arc > .01 ? dot(pixel,normal) / max(arc,.01)
                                        : (corner.x > corner.y ? pixel.x : pixel.y);
                return stripe(abs(distance),26,width);
            }

            half4 Frag(Varyings i):SV_Target
            {
                // Each half mirrors the original 1024px UV island at the net.
                float2 p = float2(i.uv.x,1-i.uv.y)*1024;
                float2 q = abs(p - float2(514.5,1014.74135));
                float2 corner = q - (float2(345,896.24135)-15.5);
                float border = length(max(corner,0)) + min(max(corner.x,corner.y),0) - 15.5;
                float service = min(abs(p.y-221.5),abs(p.y-744.5));
                float2 pixel = fwidth(p);
                float center = stripe(abs(p.x-514),4,pixel.x)*step(p.y,744.5);
                float horizontal = stripe(min(service,q.y),3.5,pixel.y);
                float2 normal = max(corner,0);
                float edgeWidth = dot(pixel,normal)/max(.001,length(normal));
                edgeWidth = max(edgeWidth,corner.x>corner.y?pixel.x:pixel.y);
                float coverage = max(stripe(abs(border),3.5,edgeWidth),
                                     step(border,0)*max(center,horizontal));
                half3 floorColor = venue(i);
                // The apron has zero mesh UVs. Compute the net shadow in metres
                // on both meshes so it cannot darken the entire surround.
                float2 f = i.local.xz;
                coverage = max(coverage,outerLine(f));
                float2 post = (abs(f) - float2(3.52,.03)) / float2(.238,.164);
                float contact = .11 * exp2(-abs(abs(f.y)-.09)*13.4) + .40*exp2(-dot(post,post));
                float2 shadow = float2(abs(f.x-.29*f.y)-3.52,f.y);
                float cast = (1-smoothstep(.02,.16,abs(shadow.x))) * smoothstep(-1.45,-.95,f.y)*step(f.y,0);
                floorColor *= 1 - contact - .20*cast - .055*exp2(-38*(f.y+1.14)*(f.y+1.14))*step(abs(f.x+.32),3.52);
                return half4(lerp(floorColor,_Line.rgb,coverage),1);
            }
            ENDHLSL
        }
    }
}
