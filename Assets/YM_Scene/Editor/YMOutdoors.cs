using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    void Hills(bool night=false)
    {
        Group("Distant hills",()=>
        {
            for(int i=0;i<28;i++)
            {
                float a=i*Tau/28;
                float h=Rand(4,10), d=Rand(81,89);
                int color=night?0x433A6A:Pick(0x629994,0x5D90A1,0x669998);
                Oval(d*M.Sin(a),-3,d*M.Cos(a),Rand(12,23),h,Rand(10,17),color,Matte,9,6,.19f);
            }
        });
    }

    const int Green=0, Gold=1, Red=2, Pink=3, Willow=4, Dark=5;
    int Foliage(int season,int level)
    {
        int c;
        switch (season)
        {
            case Gold: c=level==0?0xC87320:level==1?0xF2AB24:0xFFDF50; break;
            case Red: c=level==0?0x9B3724:level==1?0xDF5024:0xFF8A2B; break;
            case Pink: c=level==0?0xC85473:level==1?0xF2849E:0xFFBDCA; break;
            case Willow: c=level==0?0x4C8432:level==1?0x86BC3A:0xBDD949; break;
            case Dark: c=level==0?0x214D49:level==1?0x2E7451:0x62A563; break;
            default: c=level==0?0x336B42:level==1?0x64A538:0xA3D648; break;
        }
        return Tone(c,Rand(.91f,1.08f));
    }

    // Folded leaves share the canopy mesh. They are visible from both sides
    // without alpha-tested or camera-facing cards.
    void LeafTips(V center, float size, int season,int seed)
    {
        bool blossom=season==Pink;
        for (int j=0;j<12;j++)
        {
            float a=j*2.39996f+seed*.41f, y=((j*17+seed)%13)*.145f-.82f;
            float r=M.Sqrt(M.Max(.01f,1-y*y));
            V n=P(M.Sin(a)*r,y,M.Cos(a)*r);
            V p=center+size*P(n.x*1.276f,n.y*.925f,n.z);
            V side=V.Cross(Y,n).normalized;
            V up=V.Cross(n,side).normalized;
            float width=size*(blossom?.19f:.136f);
            int tint=season==Red?0xFF9633:season==Gold?0xFFDA44:blossom?0xFFD4E0:
                     season==Dark?0x55956A:0xB7D949;
            for(int k=-1;k<=1;k++)
            {
                V dir=up*(k==0?1:.57f)+side*(.82f*k);
                V shoulder=side*(k==0?.52f:.365f)-up*(.31f*k);
                V middle=p+width*(dir+n*.35f);
                V tip=p+width*(dir*1.876f+n*.31f);
                int c=Tone(tint,.83f+.055f*((j+k+12)%5));
                Face(p,middle-shoulder*width,tip,middle+shoulder*width,c,Leaf,.72f,1.09f);
            }
        }
    }

    void Tree(float x,float z,float h,int season=Green,bool detail=false,float lean=0)
    {
        int first=points.Count;
        int bark=season==Pink?0x684044:0x714835;
        float w=h*.039f;
        V root=P(x,-.05f,z),joint=P(x+lean*.32f,h*.33f,z+.05f), crown=P(x+lean,h*.72f,z+.24f);
        V trunk=matrix.MultiplyPoint3x4(root);
        bool distant=!detail && (trunk.z>18 || trunk.z< -8 || M.Abs(trunk.x)>13);
        Rod(root,joint,w*1.45f,bark,distant?7:9,Timber,w);
        Rod(joint,crown,w,bark,distant?6:8,Timber,w*.42f);
        Shade(x,z,h*.30f,h*.18f);
        int arms=detail?9:5;
        for (int j=0;j<arms;j++)
        {
            float a=j*2.39996f+.35f,zf=Rand(.71f,1);
            V dir=P(M.Cos(a),0,M.Sin(a));
            V start=V.Lerp(joint,crown,j*.69f/arms);
            V bend=start+(dir*.14f+Y*.113f)*h;
            V tip=crown+dir*(h*.255f*zf)+Y*(Rand(-.08f,.07f)*h);
            Rod(start,bend,w*.59f,Tone(bark,.92f),distant?4:6,Timber,w*.38f);
            // Trunk and canopy enclose the ends. Keep the near branches fully
            // rounded, without changing the silhouette or the random stream.
            Rod(bend,tip,w*.4f,bark,distant?4:6,Timber,w*.085f,caps:!distant);
            if (detail)
            {
                Rod(bend,tip+Y*.09f*h-dir*.13f*h,w*.24f,bark,5,Timber,.01f);
                Rod(root,root+dir*w*2.65f+Y*.11f,w*.55f,bark,5,Timber,.025f);
            }
            float r=h*Rand(.13f,.205f);
            Oval(tip.x,tip.y,tip.z,r*1.3f,r*.85f,r,Foliage(season,0),Leaf,detail?9:6,detail?5:4,.195f);
            Oval(tip.x+.1f,tip.y+r*.43f,tip.z-.04f,r*1.25f,r*.81f,r*1.02f,Foliage(season,1),Leaf,detail?9:6,detail?5:4,.155f);
            if (!detail) continue;
            LeafTips(tip+Y*(r*.38f),r,season,j);
            for(int k=0;k<6;k++)
            {
                float t=Tau*k/6;
                V u=tip+r*P(M.Cos(t)*.96f,Rand(.12f,.93f),M.Sin(t)*.86f);
                float sz=r*Rand(.34f,.61f);
                Oval(u.x,u.y,u.z,sz*1.32f,sz*.9f,sz,Foliage(season,k%3==0?2:1),Leaf,6,4,.22f);
                if(k%2==0 && season!=Willow) LeafTips(u,sz,season,k+j);
                if (season==Willow)
                {
                    for(int l=-1;l<=1;l++)
                    {
                        V tail=u+P(.22f*l,-Rand(1.341f,3.87f),Rand(-.45f,.45f));
                        Rod(u,tail,.035f,0x51743D,4,Leaf,.008f);
                        for(int q=1;q<=6;q++)
                        {
                            V p=V.Lerp(u,tail,q/6f);
                            Rod(p,p+P(Rand(-.12f,.12f),-.47f,.075f),.047f,Foliage(Willow,2),4,Leaf,0);
                        }
                    }
                }
            }
        }
        Oval(crown.x,crown.y+h*.115f,crown.z,h*.28f,h*.19f,h*.235f,Foliage(season,1),Leaf,9,5,.18f);
        Oval(crown.x-.08f,crown.y+h*.20f,crown.z,h*.21f,h*.13f,h*.19f,Foliage(season,2),Leaf,8,4,.16f);
        PruneCanopy(first,trunk);
    }

    // Trim only the inward half of a tree growing alongside the court. Use
    // one scale per tree so branch joints and folded leaf edges stay connected.
    void PruneCanopy(int first,V root)
    {
        float side=M.Sign(root.x), x=M.Abs(root.x);
        if (x<=4.08f || x>12 || root.z>12 || root.z< -19) return;
        float scale=1;
        for(int k=first;k<points.Count;k++)
        {
            V p=points[k];
            if(p.z>8.37f || p.z< -17.91f) continue;
            float limit=p.z< -3.55f?4.06f:3.69f;
            if (side*p.x<limit) scale=M.Min(scale,(x-limit)/(x-side*p.x));
        }
        if (scale>=1) return;
        for(int k=first;k<points.Count;k++)
        {
            V p=points[k];
            if (p.x*side>=x) continue;
            p.x=root.x+(p.x-root.x)*scale;
            points[k]=p;
            V n=normals[k];
            n.x/=scale;
            normals[k]=n.normalized;
        }
    }

    void MountainBelt()
    {
        Group("Snow crests",()=>
        {
            // A continuous ridge with staggered peaks, shaded gullies and an
            // irregular snowline. There are no intersecting postcard planes.
            const int count=284;
            V RingPoint(int i,int level)
            {
                float t=Tau*i/count;
                float peak=7.16f+2.41f*M.Sin(t*9+.67f)+2.11f*M.Sin(t*17-.1f)+1.38f*M.Sin(t*32);
                peak+=.512f*M.Cos(47*t+.4f)+.383f*M.Sin(73*t-.8f);
                float radius=72+4.88f*M.Cos(t*13)+2.89f*M.Cos(t*28);
                float h;
                if(level==0){ h=-2; radius-=14; }
                else if(level==1){ h=peak*(.62f+.147f*M.Cos(t*38)); radius-=4.18f; }
                else if(level==2)h=peak;
                else { h=-3; radius+=14; }
                return P(radius*M.Sin(t),h,radius*M.Cos(t));
            }
            for(int k=0;k<count;k++)
            {
                for(int j=0;j<3;j++)
                {
                    V a=RingPoint(k,j),b=RingPoint(k,j+1),c=RingPoint(k+1,j+1),d=RingPoint(k+1,j);
                    int col=j==1?0xF3F8FF:0x537BA4;
                    if (j==1 && b.y<c.y) col=0xBDD6F2;
                    Tri(a,b,c,col,Snow);
                    Tri(c,d,a,Tone(col,.945f),Snow);
                }
            }
        });
    }

    void Pine(float x,float z,float h,bool near=false)
    {
        Pole(x,-.1f,z,h*.034f,h*.84f,0x573D35,7,Timber,h*.012f);
        for(int j=0;j<5;j++)
        {
            float bottom=h*(.16f+.148f*j),r=h*(.221f-.029f*j),dy=h*(.36f-.019f*j);
            int cold=j%2==0?0x245162:0x2C6268;
            int count=near?20:10;
            V Apex=P(x,bottom+dy,z);
            V Radial(int k,int tier)
            {
                float a=k*Tau/count+j*.67f;
                float ext=(k%2==0?1:.77f)+M.Cos(3*a)*.072f;
                float drop=k%2==0?-.067f:.046f;
                if(tier==2){ext*=.973f;drop+=.16f+.064f*M.Sin(5*a);}
                if(tier==3){ext*=.653f;drop=.493f+.052f*M.Sin(3*a);}
                return P(x+r*ext*M.Sin(a),bottom+dy*drop,z+r*ext*M.Cos(a));
            }
            V root=P(x,bottom,z);
            V Edge(int i,V top)
            {
                V ray=P(top.x-x,0,top.z-z);
                float sag=.068f+.025f*M.Sin(3*i*Tau/count+j*1.47f);
                return top+.045f*ray-Y*(sag*dy);
            }
            V Recess(int k,V top)=>V.Lerp(Edge(k,top),root,.119f);

            // Use five vertices per ray across the entire tier. Keep hard
            // seams under the branches and where snow meets the needles.
            // The snow shares its shoulder ring, with normals pointing out
            // and up so the sun strikes the same side as the nearby houses.
            const int stride=5;
            int center=points.Count;
            Vertex(P(x,bottom+.21f*dy,z),-Y,cold,Leaf,.83f);
            Vertex(Apex,Y,0xF0F7FF,Snow,.96f);
            for(int k=0;k<count;k++)
            {
                V skirt=Radial(k,1),snow=Radial(k,2),shoulder=Radial(k,3);
                V radial=P(skirt.x-x,0,skirt.z-z).normalized;
                float ridge=k%2==0?1:.87f;
                V n=(radial+Y*(r/dy*.82f)).normalized;
                Vertex(skirt,-Y,cold,Leaf,.81f);
                Vertex(skirt,radial,cold,Leaf,.94f*ridge);
                // Join the needles to the inner rim below the snow. At the
                // outer rim, the dark foliage used to bleed into MSAA pixels.
                Vertex(near?Recess(k,snow):snow,radial,cold,Leaf,.85f*ridge);
                Vertex(snow,n,0xCDE0F8,Snow,.81f*ridge);
                Vertex(shoulder,n,0xEDF6FF,Snow,.953f*ridge);
            }
            for(int k=0;k<count;k++)
            {
                int left=center+2+k*stride,right=center+2+((k+1)%count)*stride;
                TriIndex(center,right,left);
                TriIndex(left+1,right+1,right+2);
                TriIndex(left+1,right+2,left+2);
                TriIndex(left+3,right+3,right+4);
                TriIndex(left+3,right+4,left+4);
                TriIndex(left+4,right+4,center+1);
                if(near)
                {
                    // Roll a continuous cap over the needles instead of placing
                    // a separate snow lump on each point of the fir.
                    int nextK=(k+1)%count;
                    V a=Radial(k,2),b=Radial(nextK,2);
                    V edge=Edge(k,a),end=Edge(nextK,b);
                    V front=edge,back=Recess(k,a),backEnd=Recess(nextK,b);
                    // One unbroken upper edge matches the shoulder exactly.
                    // Only subdivide the hanging lip. Subdividing the top on
                    // one side left fine dotted gaps in high-resolution views.
                    V Outward(V p) => P(p.x-x,0,p.z-z).normalized;
                    int u=points.Count;
                    Vertex(a,Outward(a)+Y*.094f,0xDEECFF,Snow,.973f);
                    Vertex(b,Outward(b)+Y*.094f,0xDEECFF,Snow,.973f);
                    int last=points.Count;
                    Vertex(edge,Outward(edge)-Y*.23f,0xD8E8FF,Snow,.889f);
                    for(int seg=1;seg<=3;seg++)
                    {
                        float t=seg/3f,drop=seg==3?0:.016f*dy;
                        float irregular=Rand(.64f,1.41f),bulge=Rand(.03f,.24f);
                        V next=seg==3?end:V.Lerp(edge,end,t)+drop*(bulge*Outward(front)-Y*irregular);
                        int v=points.Count;
                        Vertex(next,Outward(next)-Y*.23f,0xD8E8FF,Snow,.889f);
                        TriIndex(last,v,seg==1?u:u+1);
                        if(seg==2) TriIndex(last,u+1,u);
                        last=v;
                        if(seg==2) Face(back,backEnd,next,front,0xC5DEF5,Snow);
                        else Tri(seg==1?back:backEnd,next,front,0xC5DEF5,Snow);
                        front=next;
                    }
                }
            }
        }
        Shade(x,z,h*.32f,h*.22f);
    }

    void Shrub(float x,float y,float z,float r,int season=Green,bool flowers=false)
    {
        Oval(x,y+r*.41f,z,r,r*.72f,r*.82f,Foliage(season,0),Leaf,8,4,.18f);
        for(int k=0;k<6;k++)
        {
            float a=k*Tau/6;
            Oval(x+r*.68f*M.Sin(a),y+r*Rand(.41f,.89f),z+r*.54f*M.Cos(a),
                r*.58f,r*.55f,r*.51f,Foliage(season,k%3==0?2:1),Leaf,6,3,.15f);
        }
        if (flowers) LeafTips(P(x,y+r*.67f,z),r,season,7);
        if (flowers)
        {
            int c=Pick(0xF96796,0xFFE692,0xF2B3E5,0xFFF2E7);
            for (int j=0;j<16;j++)
            {
                float a=j*2.39996f,u=Rand(.2f,1.1f);
                float xx=x+r*u*M.Sin(a),zz=z+r*u*M.Cos(a);
                float yy=y+r*(1.38f-.46f*u+Rand(-.12f,.19f));
                Flower(P(xx,yy,zz),r*.219f,c,a);
                if(j%3==0) Sprig(P(xx,yy-r*.18f,zz),r*.267f,a,season==Dark?0x5DA881:0x99C947);
            }
        }
        Shade(x,z,r*1.64f,r*1.35f);
    }

    void Bench(float x,float z,float yaw,bool snow=false)
    {
        At(x,0,z,yaw,()=>
        {
            const int iron=0x394047;
            for(int j=0;j<4;j++)
            {
                Chamfer(0,.52f,-.27f+j*.177f,2.25f,.095f,.155f,.021f,j%2==0?0xCA8444:0xB56B32,Timber);
                Chamfer(0,.72f+j*.153f,.29f+j*.019f,2.25f,.126f,.095f,.023f,j%2==0?0xD6914F:0xBE703C,Timber);
                foreach (int s in Sides)
                {
                    V bolt=P(.92f*s,.72f+j*.153f,.244f+j*.019f);
                    Rod(bolt,bolt-Z*.018f,.021f,0xD9BE96,7,Metal);
                }
            }
            foreach(int d in Sides)
            {
                float dx=d*.92f;
                Bar(P(dx,.02f,-.32f),P(dx,.51f,-.18f),.09f,.09f,iron,Metal);
                Bar(P(dx,.02f,.32f),P(dx,.51f,.16f),.09f,.09f,iron,Metal);
                Box(dx,.419f,0,.095f,.12f,.68f,iron);
                foreach(int end in Sides)
                    Chamfer(dx,.031f,end*.32f,.19f,.062f,.191f,.016f,0x293A43,Metal);
                Rod(P(dx,.721f,-.218f),P(dx,.759f,-.215f),.057f,0xC58548,8,Metal);
                Bar(P(dx,.42f,.28f),P(dx,1.27f,.44f),.084f,.08f,iron,Metal);
                Rod(P(dx,.52f,-.2f),P(dx,.765f,-.215f),.044f,iron,8,Metal);
                Rod(P(dx,.762f,-.23f),P(dx,.84f,.32f),.056f,iron,8,Metal);
                if (snow) Oval(dx,.85f,-.04f,.1f,.055f,.28f,0xEBF9FF,Snow,6,4);
            }
            if (snow)
            {
                Chamfer(0,.596f,0,2.24f,.075f,.6f,.033f,0xF4FBFF,Snow);
                Oval(0,1.247f,.36f,1.18f,.09f,.13f,0xF2FBFF,Snow);
            }
            Shade(0,0,1.82f,.81f,.66f);
        });
    }

    void StreetLamp(float x,float z,float size=1,bool on=false)
    {
        At(x,0,z,0,()=>
        {
            const int iron=0x34404B;
            Pole(0,0,0,.27f,.16f,iron,10,Metal);
            Pole(0,.16f,0,.183f,.74f,iron,10,Metal,.118f);
            Pole(0,.83f,0,.095f,2.39f,iron,10,Metal,.061f);
            foreach (float y in new[]{.20f,.75f,.87f,1.05f,2.78f,2.93f,3.06f})
                Pole(0,y,0,y<1?.16f:.118f,.065f,0x53606B,12,Metal);
            Pole(0,3.09f,0,.12f,.205f,iron,8,Metal,.29f);
            Pole(0,3.26f,0,.22f,.64f,on?0xFFB442:0xFDE5AA,8,on?Glow:Lamp,.302f);
            for (int j=0;j<6;j++)
            {
                float a=j*Tau/6;
                V u=P(M.Sin(a),0,M.Cos(a));
                Rod(u*.236f+Y*3.26f,u*.33f+Y*3.92f,.023f,iron,5,Metal);
            }
            Pole(0,3.276f,0,.259f,.047f,0xC08B53,8,Metal);
            Pole(0,3.78f,0,.324f,.034f,iron,8,Metal);
            Pole(0,3.87f,0,.408f,.087f,iron,8,Metal);
            Pole(0,3.954f,0,.36f,.038f,0xB27B45,8,Metal);
            Pole(0,3.95f,0,.384f,.27f,iron,8,Metal,.062f);
            Oval(0,4.25f,0,.09f,.112f,.09f,0xC59152,Metal);
            Shade(0,0,.49f,.37f,.68f);
            if (on) Shade(0,0,3,3,.9f,true);
        },size);
    }

    void Rail(float width,int count,float height,int metal=0x748299)
    {
        for (int j=0;j<=count;j++)
        {
            float x=width*((float)j/count-.5f);
            Box(x,height*.5f,0,.086f,height,.09f,metal,Metal);
            Box(x,.064f,0,.22f,.128f,.225f,metal,Metal);
        }
        Box(0,height,0,width+.14f,.1f,.138f,0xBBC9CE,Metal);
        Box(0,.24f,0,width,.065f,.073f,metal,Metal);
        for(int j=0;j<3;j++)
            Rod(P(-width*.5f,.42f+j*.18f,0),P(width*.5f,.42f+j*.18f,0),.014f,0xACBEC6,6,Metal);
    }

    // Fallen maple leaves are small folded meshes, scattered outside the lines.
    void Litter(int n)
    {
        for(int j=0;j<n;j++)
        {
            float x=Rand(3.1f,7.8f)*Sides[j%2], z=Rand(-9,12), length=Rand(.056f,.149f);
            if (j%12==1 && M.Abs(z)<5.3f) { x*=.327f; length*=.77f; }
            int c=Pick(0xFBBA30,0xE08525,0xDC6224,0xF8D765);
            At(x,.008f,z,Rand(0,360),()=>
            {
                for (int k=-2;k<=2;k++)
                {
                    float t=k*.65f;
                    V tip=P(M.Sin(t),.18f,M.Cos(t))*length*(1-.095f*M.Abs(k));
                    Tri(V.zero,tip,P(M.Sin(t+.46f),0,M.Cos(t+.46f))*length*.6f,c,Leaf);
                    Tri(V.zero,P(M.Sin(t-.46f),0,M.Cos(t-.46f))*length*.6f,tip,c,Leaf);
                }
            });
        }
    }
}
