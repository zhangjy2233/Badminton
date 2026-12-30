Shader "YM/CourtLines"
{
    Properties
    {
        _Line ("Lines", Color) = (.936,1,.98,1)
        [MainTexture] _BaseMap ("Venue", 2D) = "gray" {}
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
            half4 _Line;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 projection : TEXCOORD1;
                float3 local : TEXCOORD2;
                float4 backdrop : TEXCOORD3;
            };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.local = p;
                o.uv = uv;
                // Fixed art camera in venue space. Interpolate before dividing by depth,
                // independent of the live camera, so the ground stays fixed in a rally.
                float3 delta = p - float3(.12,4.025,-9.05);
                o.projection = float2(delta.x*1.53960072, .93969262*delta.z-.34202014*delta.y);

                // Fit the upper edge of the illustrated wall to a high-lob view.
                // At the floor y=0 this second projection meets the first exactly.
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float tangent = abs(rcp(UNITY_MATRIX_P._m11));
                float slope = forward.y / max(.01,length(forward.xz));
                float2 heading = forward.xz / max(.01,length(forward.xz));
                float yawWidth = abs(heading.x/UNITY_MATRIX_P._m00) / max(.05,length(forward.xz)-tangent*forward.y);
                float farDepth = (p.z-_WorldSpaceCameraPos.z)/max(.1,heading.y-yawWidth);
                float top = _WorldSpaceCameraPos.y + farDepth*(tangent+slope) / max(.01,1-tangent*slope);
                float artTop = 4.025 + .176327 * delta.z;
                float fit = saturate(artTop / max(.1, top));
                float width = abs(3.0792014 / UNITY_MATRIX_P._m00);
                // Split the extra width of a landscape window between a vertical
                // crop and wider margins, retaining scale in the middle.
                float y = p.y * fit * rsqrt(clamp(width,1,1.29)) - 4.025;
                o.backdrop = float4((.93969262*y + .34202014*delta.z)*.8660254,
                                     .93969262*delta.z - .34202014*y,
                                     min(1,width)*(.68+.32*fit), clamp(width,1,1.9));
                return o;
            }

            half3 venue(Varyings i)
            {
                // Below the bottom of the art plate, fold the material in metres,
                // before projection. Repeating projected UVs would fan out the wood
                // grain and paving at long camera distances.
                float nearEdge = max(0,-5.65-i.local.z);
                float depth = max(i.projection.y + (2*.93969262)*nearEdge, .1);
                float2 uv = float2(i.projection.x/depth,
                    (i.backdrop.x + (2*.34202014*.8660254)*nearEdge)
                    / max(i.backdrop.y + (2*.93969262)*nearEdge, .1)) + .5;
                // Place distant scenery behind the court with limited parallax.
                // A tilted home view or lateral follow must never mirror the skyline.
                float x = GetNormalizedScreenSpaceUV(i.pos).x;
                float dx = 2*x-1;
                float spread = sqrt(i.backdrop.w / (1+(i.backdrop.w-1)*dx*dx));
                float pan = clamp(uv.x-x,-.42,.42)*.12*(1-dx*dx);
                float farX = .5 + .5*dx*i.backdrop.z*spread + pan;
                // Cross-fade behind the baseline rather than bending the flooring
                // to follow the background as the camera moves left or right.
                float wall = smoothstep(6.75,8.2,i.local.z);
                float tileX = (1-abs(4*frac((i.local.x-.12)/5.88+.25)-2))*1.47;
                float2 rim = float2(.5 + tileX*1.53960072/depth, uv.y);
                float blend = smoothstep(.405,.499,abs(uv.x-.5));
                // Reduce fine surface shimmer under the moving camera. The lines
                // are drawn separately below, so their edge coverage stays intact.
                half3 main = SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,saturate(uv),.55).rgb;
                half3 fill = SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,saturate(rim),.55).rgb;
                half3 scenery = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,saturate(float2(farX,uv.y))).rgb;
                float shade = smoothstep(2.6,7.5,abs(i.local.x)) + smoothstep(5.6,10,-i.local.z);
                return lerp(lerp(main,fill,blend) * (1-.125*shade),scenery,wall);
            }

            // Pixel footprint is taken before abs/min. A distant stripe may be thinner
            // than one pixel, especially in the oblique home and end cameras.
            float stripe(float distanceToAxis, float radius, float pixel)
            {
                float halfPixel = max(.4, pixel*.68);
                return saturate((min(radius,distanceToAxis+halfPixel)
                    - max(-radius,distanceToAxis-halfPixel))/(2*halfPixel));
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
                // Net and post contact shadows. The surrounding mesh uses zero UVs.
                float2 post = (q-float2(429,4))/float2(29,22);
                float contact = .11 * exp2(-abs(q.y-12)*.10) + .40*exp2(-dot(post,post));
                float2 f = i.local.xz;
                float2 shadow = float2(abs(f.x-.29*f.y)-3.52,f.y);
                float cast = (1-smoothstep(.02,.16,abs(shadow.x))) * smoothstep(-1.45,-.95,f.y)*step(f.y,0);
                floorColor *= 1 - contact - .20*cast - .055*exp2(-38*(f.y+1.14)*(f.y+1.14))*step(abs(f.x+.32),3.52);
                return half4(lerp(floorColor,_Line.rgb,coverage),1);
            }
            ENDHLSL
        }
    }
}
