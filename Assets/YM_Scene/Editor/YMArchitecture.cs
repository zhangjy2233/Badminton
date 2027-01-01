using System;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    // Window frame sits proud of the wall with a separate inset pane and sill.
    void Window(float x,float y,float z,float w,float h,int frame,int glass,int columns=2,int rows=2,bool on=false)
    {
        Box(x,y,z,w,h,.092f,frame);
        Box(x,y,z-.053f,w-.10f,h-.105f,.038f,glass,on?Lamp:Glass);
        for(int k=1;k<columns;k++)
            Box(x-w*.5f+w*k/columns,y,z-.081f,.05f,h,.043f,frame);
        for(int k=1;k<rows;k++)
            Box(x,y-h*.5f+h*k/rows,z-.084f,w,.052f,.045f,frame);
        // Distant frames retain the same sill and window divisions. Do not
        // bake bevels and two sub-pixel highlights so far from the court.
        V world=matrix.MultiplyPoint3x4(P(x,y,z));
        if(world.z>20 || world.z< -6 || M.Abs(world.x)>14)
        {
            Box(x,y-h*.5f-.026f,z-.065f,w+.17f,.102f,.232f,frame);
            return;
        }
        // Common sill, reveal and a shaded header set the glazing back.
        Chamfer(x,y-h*.5f-.026f,z-.065f,w+.17f,.102f,.232f,.015f,frame);
        Box(x,y+h*.5f-.067f,z-.085f,w-.08f,.049f,.046f,Tone(frame,.71f));
        Box(x,y-h*.5f+.033f,z-.137f,w+.051f,.027f,.103f,Tone(frame,1.33f));
    }

    void Skyline(float z,bool night=false,int count=27)
    {
        for(int j=0;j<count;j++)
        {
            float x=(j-(count-1)*.5f)*3.9f+Rand(-.7f,.7f);
            if(night) x+=x<0?-8.25f:8.25f;
            float dz=z+Rand(0,15),w=Rand(2.45f,5.5f),h=Rand(4.9f,14.2f);
            int c=night ? Pick(0x2F3056,0x393065,0x414468) : Pick(0x6695B4,0x8AB0CC,0x96A5B7,0x637DA2,0x5184AB);
            Box(x,h*.5f-1,dz,w,h,4,c);
            Box(x,h-.84f,dz,w*.79f,.43f,3.2f,Tone(c,1.12f));
            if(j%3==0)
            {
                Box(x-.12f*w,h-.15f,dz,w*.38f,1.3f,2.35f,Tone(c,1.11f));
                Pole(x,h+.4f,dz,.055f,1.17f,0xCBD0D5,5);
            }
            if(j%2==0 && !night)
            {
                for(int k=0;k<5;k++)
                    Box(x+w*(k-2)*.191f,(h-1)*.5f,dz-2.03f,w*.1f,h-1,.075f,Tone(c,.78f),Glass);
            }
            else
            {
                for(float y=1;y<h-1.3f;y+=.93f)
                {
                    Box(x,y,dz-2.02f,w-.29f,.46f,.055f,Tone(c,.72f),Glass);
                    if (night && Rand(0,1)<.56f)
                        Box(x+Rand(-.3f,.3f)*w,y,dz-2.06f,w*.22f,.31f,.071f,0xFFB55C,Lamp);
                }
            }
        }
    }

    // The far bank and market lane end in the same tiled houses. Only the
    // visible faces need a deep eave and large, readable window groups here.
    void DistantHouses(float z,bool night)
    {
        for(int j=-3;j<=3;j++)
        {
            if(night && j==0) continue;
            float x=j*4.18f,depth=z+M.Abs(j)*.56f;
            float h=j%2==0?3.891f:2.871f;
            int wall=night?0x672F47:0xF0DBB8;
            int timber=night?0x512031:0x7A4D39;
            int roof=night?0x3B2646:0x3F5463;
            Box(x,h*.5f,depth+1.507f,4.216f,h,3.09f,wall);
            Box(x,h-.19f,depth-.168f,4.331f,.181f,.339f,timber,Timber);
            foreach(int side in Sides)
            {
                At(P(x,h+.321f,depth+1.457f+side*1.052f),Q.Euler(side*19,0,0),()=>
                {
                    // The ridge lies along X, with the second pitch behind it.
                    Box(0,0,0,4.53f,.17f,2.319f,roof);
                });
                Box(x+side*1.947f,h*.5f,depth-.103f,.109f,h,.174f,timber);
                Box(x+side*1.168f,h-1.039f,depth-.091f,1.153f,1.077f,.147f,timber);
                for(int k=-1;k<=1;k++)
                    Box(x+side*1.168f+k*.333f,h-1.03f,depth-.192f,.261f,.863f,.062f,
                        night?0xFF9A4C:0x709CA2,night?Lamp:Glass);
            }
            Box(x,h+.707f,depth+1.457f,4.619f,.176f,.234f,roof);
            if(night)Box(x,h-.179f,depth-.36f,4.063f,.042f,.068f,0xF8A03A,Lamp);
        }
    }

    // Ridge roof with a curved profile, z-depth, ridge finials, round tile ends
    // and two upturned corners on each eave.
    void TileRoof(float x,float y,float z,float halfWidth,float halfDepth,float rise,int tiles=0x405268,
                  int wood=0x6F3B29,bool ornate=false)
    {
        At(x,y,z,0,()=>
        {
            int strips=M.Clamp(M.RoundToInt(halfWidth*7),12,72);
            // Keep tile colours and the seeded layout for every roof. The
            // shallow back slope needs fewer sections than a prominent eave.
            V world=matrix.MultiplyPoint3x4(V.zero);
            bool far=!ornate && world.z>20;
            int facets=far?3:5;
            foreach(int d in Sides)
            {
                V Point(int j,int k)
                {
                    float u=2f*j/strips-1, v=k/(float)facets;
                    float curl=M.Pow(M.Abs(u),5)*v*v*(ornate?.59f:.24f);
                    float profile=M.Pow(1-v,1.62f)*rise;
                    return P(u*(halfWidth-.37f*(1-v)),profile+curl,v*d*halfDepth);
                }
                for(int j=0;j<strips;j++)
                {
                    int tile=Tone(tiles,Rand(.9f,1.08f));
                    for(int k=0;k<facets;k++)
                    {
                        V a=Point(j,k),b=Point(j,k+1),c=Point(j+1,k+1),f=Point(j+1,k);
                        if(d>0)Face(a,b,c,f,tile);else Face(f,c,b,a,tile);
                        if(ornate || (d<0 && j%(far?5:3)==0))
                            Rod(a+Y*.019f,b+Y*.019f,.039f,Tone(tiles,1.24f),5,caps:k==facets-1);
                    }
                    V left=Point(j,facets),right=Point(j+1,facets);
                    Bar(left-Y*.145f,right-Y*.145f,.14f,.23f,wood,Timber);
                    Rod(left,right,.063f,Tone(tiles,1.36f),6);
                    if (ornate)
                    {
                        Rod(left,left+Z*(d*.085f),.071f,0xE5AB56,7,Metal);
                        Bar(left-Y*.244f,right-Y*.244f,.15f,.053f,0xEFBA60);
                    }
                }
                foreach(int j in new[]{0,strips})
                {
                    for(int k=0;k<facets;k++)
                        Rod(Point(j,k),Point(j,k+1),.095f,tiles,7);
                    if (ornate)
                    {
                        V tip=Point(j,facets);
                        Rod(tip,tip+P(j==0?-.29f:.29f,.44f,d*.1f),.105f,0xE0A345,7,Metal,.012f);
                    }
                }
            }
            Box(0,-.2f,0,halfWidth*1.82f,.24f,halfDepth*1.89f,wood,Timber);
            Rod(P(-halfWidth+.09f,rise,0),P(halfWidth-.09f,rise,0),.136f,tiles,10);
            foreach(int side in Sides)
            {
                float dx=side*(halfWidth-.26f);
                Rod(P(dx,rise,0),P(dx+side*.27f,rise+.27f,0),.127f,ornate?0xDA9748:tiles,8,Metal,.025f);
            }
        });
    }

    void Lantern(float x,float y,float z,float r,bool gold=false)
    {
        int shade=gold?0xFFA136:0xEF3A22;
        Rod(P(x,y+r,z),P(x,y+r*1.74f,z),r*.043f,0x4F3026,5);
        // Gold threads on the smaller distant lanterns fall below one pixel.
        // Keep their warm outline, brass caps and tassel at every distance.
        V pos=matrix.MultiplyPoint3x4(P(x,y,z));
        float radius=matrix.MultiplyVector(X*r).magnitude;
        bool distant=pos.z< -3 || pos.y>8.6f || radius*95<pos.z+8;
        int ribs=distant?0:7;
        Oval(x,y,z,r,r*1.16f,r,shade,Glow,distant?8:10,distant?4:6);
        for(int j=0;j<ribs;j++)
        {
            float a=Tau*j/ribs;
            V last=P(x,y-r*1.145f,z),side=P(-M.Sin(a),0,M.Cos(a))*(r*.023f);
            for(int k=1;k<=5;k++)
            {
                float v=k*M.PI/5;
                V u=P(x+M.Cos(a)*M.Sin(v)*r*1.03f,y-M.Cos(v)*r*1.16f,z+M.Sin(a)*M.Sin(v)*r*1.03f);
                Face(last-side,u-side,u+side,last+side,0xFFB039,Lamp);
                last=u;
            }
        }
        int sides=distant?6:9;
        Pole(x,y+r,z,r*.39f,r*.24f,0xA65321,sides,Metal);
        Pole(x,y-r*1.22f,z,r*.39f,r*.24f,0xF9B531,sides,Lamp);
        Pole(x,y-r*2.04f,z,r*.128f,r*.95f,0xF79321,distant?5:7,Lamp,r*.08f);
    }

    // Solid masonry around a walk-through arch. The soffit continues through
    // the full depth, so the opening reveals real scenery behind the gate.
    void Arch(float z,float width,float depth,float radius,float spring,float top,int color,int trim)
    {
        float left=z-depth*.5f, right=z+depth*.5f;
        foreach(int d in Sides)
            Box(d*(width*.25f+radius*.5f),top*.5f,z,width*.5f-radius,top,depth,color,Stone);
        const int count=24;
        for(int i=0;i<count;i++)
        {
            float a=M.PI*i/count,b=M.PI*(i+1)/count;
            V p=P(M.Cos(a),M.Sin(a),0),q=P(M.Cos(b),M.Sin(b),0);
            V o=P(0,spring,left);
            V u=o+radius*p,v=o+radius*q,up=P(u.x,top,left),vp=P(v.x,top,left);
            Face(v,vp,up,u,color,Stone);
            Face(u+Z*depth,up+Z*depth,vp+Z*depth,v+Z*depth,color,Stone);
            Face(u,v,v+Z*depth,u+Z*depth,Tone(color,.77f),Stone);
            Face(vp,vp+Z*depth,up+Z*depth,up,trim);
            foreach(float face in new[]{left-.032f,right+.032f})
            {
                V c=P(0,spring,face);
                float ext=i==count/2?.4f:.29f;
                Face(c+q*radius,c+q*(radius+ext),c+p*(radius+ext),c+p*radius,
                    Tone(trim,i%2==0?1:.93f));
            }
        }
        foreach(int d in Sides)
        {
            Box(d*(radius+.141f),spring*.5f,left-.04f,.28f,spring,.12f,trim);
            Box(d*(radius+.141f),spring,left-.068f,.42f,.159f,.175f,trim);
        }
    }

    void TraditionalHouse(float x,float z,float yaw,bool market,float w=6.3f,int floors=2,bool close=true)
    {
        int wood=market?0x923F2B:0x693F2E,wall=market?0x803441:0xFBF1D8;
        At(x,0,z,yaw,()=>
        {
            float h=floors*3.08f+.38f;
            Box(0,h*.5f-.18f,2.32f,w,h+.33f,4.64f,wall,market?Stone:Matte);
            Box(0,.29f,-.035f,w+.18f,.62f,.26f,market?0x553144:0x858991,Stone);
            foreach(int d in Sides)
                Pole(d*(w*.5f-.14f),.07f,-.15f,.137f,h,wood,8,Timber);
            for(int k=0;k<floors;k++)
            {
                float y=.29f+k*3.08f;
                int glass=market?0xFFAB45:0x758F94;
                for(int n=-1;n<=1;n++)
                {
                    float xx=n*w*.287f;
                    if(n==0 && k==0)
                    {
                        Box(0,1.30f,-.104f,w*.253f,2.55f,.134f,wood,Timber);
                        Window(0,1.64f,-.195f,w*.2f,1.01f,wood,glass,4,2,market);
                        Box(0,.113f,-.354f,w*.30f,.22f,.74f,0xA89F98);
                        if(close)
                        {
                            int stain=market?0x722529:0x563124;
                            Box(0,1.303f,-.322f,.066f,2.294f,.082f,stain,Timber);
                            foreach(int d in Sides)
                            {
                                float dx=w*.059f*d;
                                Box(dx,.647f,-.196f,w*.102f,.682f,.061f,stain,Timber);
                                Box(dx,.647f,-.232f,w*.082f,.547f,.043f,wood,Timber);
                                Rod(P(.138f*d,1,-.242f),P(.138f*d,1,-.329f),.062f,0xD7984F,7,Metal);
                                Box(w*.127f*d,1.433f,-.211f,.096f,2.426f,.143f,stain,Timber);
                                Box(w*.127f*d,.316f,-.228f,.154f,.277f,.203f,0x8B776C,Stone);
                            }
                            Chamfer(0,2.447f,-.213f,w*.277f,.209f,.238f,.027f,stain,Timber);
                            Box(0,2.422f,-.343f,w*.223f,.036f,.042f,0xD7A855,Metal);
                        }
                    }
                    else Window(xx,y+1.39f,-.096f,w*.246f,1.49f,wood,glass,close?5:2,2,market);
                }
                Box(0,y+2.66f,-.173f,w+.08f,.24f,.27f,wood);
                if (k>0)
                {
                    Box(0,y-.22f,-.46f,w+.32f,.22f,1.2f,wood,Timber);
                    Box(0,y+.43f,-.86f,w,.096f,.11f,wood);
                    for(int j=-9;j<=9;j++)
                        Box(w*.051f*j,y+.09f,-.86f,.062f,.73f,.073f,wood);
                }
            }
            if(close)
            {
                TileRoof(0,h,2.23f,w*.495f,3.05f,1.16f,market?0x3B3154:0x3C4C59,wood);
                if (market)
                {
                    foreach(int d in Sides) Lantern(d*(w*.5f-.38f),2.31f,-.7f,.29f);
                    Shade(0,-.5f,3.35f,3.1f,.84f,true);
                }
                else
                {
                    // Bracketed entry canopy and hanging lamps along the canal.
                    At(P(0,2.719f,-.517f),Q.Euler(-12,0,0),()=>
                    {
                        Box(0,0,0,2.73f,.112f,1.041f,0x3C4C59);
                        for(int j=-6;j<=6;j++)
                            Rod(P(j*.214f,.054f,.487f),P(j*.214f,.054f,-.564f),.042f,0x5F6D75,5);
                        Box(0,-.094f,-.486f,2.782f,.113f,.104f,wood,Timber);
                    });
                    foreach(int d in Sides)
                    {
                        Bar(P(d*1.022f,2.195f,-.056f),P(d*1.022f,2.576f,-.71f),.073f,.093f,wood,Timber);
                        Lantern(d*1.156f,2.229f,-.94f,.177f);
                        Box(d*w*.287f,2.543f,-.187f,w*.269f,.113f,.213f,wood,Timber);
                        for(int m=-2;m<=2;m++)
                            Box(d*w*.287f+m*.279f,2.332f,-.209f,.212f,.133f,.047f,0x875537,Timber);
                    }
                }
            }
            else
            {
                Box(0,h,2,w+.55f,.39f,5.79f,0x42435C);
                Box(0,h+.38f,2,w+.25f,.45f,4.5f,0x363558);
            }
            Shade(0,-.1f,w*.72f,1.67f,.54f);
        });
    }
}
