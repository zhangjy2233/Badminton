using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    void Apartments(float x,float z,float yaw,int color,int floors,bool stairs=false)
    {
        At(x,0,z,yaw,()=>
        {
            const float w=6.36f;
            const int sash=0xF2CDA5,iron=0x424358;
            float h=floors*2.91f+.41f;
            Box(0,h*.5f-.05f,3,w,h+.1f,6,color,Stone);
            Box(0,h,3,w+.47f,.231f,6.35f,sash);
            Box(0,h-.26f,2.99f,w+.224f,.119f,6.1f,Tone(color,.71f));
            Box(0,.328f,2.99f,w+.16f,.72f,6.15f,0xB79B7D,Stone);
            Box(.968f,h+.39f,2.27f,1.69f,.752f,1.63f,0xA39082);
            // Street-level canopies sit above the glazed entrances.
            if (!stairs)
            {
                for(int j=-4;j<=4;j++)
                {
                    int shade=j%2==0?0x25797A:0xF7D797;
                    At(P(j*.259f,2.613f,-.593f),Q.Euler(-16,0,0),()=>
                        Box(0,0,0,.259f,.082f,1.126f,shade));
                    Box(j*.259f,2.393f,-1.093f,.259f,.205f,.069f,shade);
                }
            }
            for(int j=0;j<floors;j++)
            {
                float y=1.71f+j*2.91f;
                for(int k=-1;k<=1;k++)
                {
                    if(k==0 && j==0)
                    {
                        Box(0,1.17f,-.099f,1.53f,2.31f,.26f,iron);
                        Window(0,1.52f,-.246f,1.27f,1.34f,iron,0x556E91);
                    }
                    else Window(1.96f*k,y,-.059f,1.04f,1.69f,iron,0x607A92,1,2);
                    Box(1.96f*k,y+.862f,-.076f,1.294f,.143f,.264f,sash);
                    foreach(int d in Sides)
                        Box(d*(w*.5f+.014f),y,2.79f+k*1.87f,.11f,1.51f,.985f,0x567287,Glass);
                }
                if (stairs && j>0)
                {
                    Box(0,y-.932f,-.638f,3.559f,.117f,1.26f,iron);
                    Box(0,y-.147f,-1.195f,3.56f,.065f,.073f,iron);
                    for(int n=-7;n<=7;n++)
                        Box(n*.245f,y-.544f,-1.196f,.031f,.76f,.03f,iron);
                    float sign=j%2==0?1:-1;
                    V lo=P(-1.43f*sign,y-3.83f,-1.4f),hi=P(1.43f*sign,y-.91f,-1.4f);
                    Bar(lo,hi,.069f,.119f,iron);
                    Bar(lo+Y*.75f,hi+Y*.75f,.051f,.06f,iron);
                    for(int n=0;n<12;n++)
                    {
                        V q=V.Lerp(lo,hi,n/12f);
                        Box(q.x,q.y,-1.19f,.254f,.066f,.59f,iron);
                        Box(q.x,q.y+.38f,-1.4f,.035f,.775f,.035f,iron);
                    }
                }
            }
        });
    }

    void WireFence(float length,float height)
    {
        const int steel=0x646F77;
        int bays=M.CeilToInt(length/3.6f);
        float w=length/bays;
        for(int j=0;j<=bays;j++)
        {
            float x=-length*.5f+j*w;
            Pole(x,0,0,.059f,height+.097f,steel,7,Metal);
            Pole(x,0,0,.117f,.125f,steel,7,Metal);
            Shade(x,0,.21f,.285f);
        }
        foreach(float y in new[]{.138f,height})
            Rod(P(-length*.5f,y,0),P(length*.5f,y,0),.048f,steel,7,Metal);
        // Individual diagonal wires. Both the view through the fence and the
        // silhouette of its top rail change with the live camera.
        for(float x=-length*.5f-height; x<length*.5f; x+=.243f)
        {
            float a=M.Max(-length*.5f,x),b=M.Min(length*.5f,x+height-.14f);
            if (b-a<.05f) continue;
            foreach(int d in Sides)
                Rod(P(a*d,a-x+.14f,0),P(b*d,b-x+.14f,0),.0105f,steel,4);
        }
    }

    void StreetBicycle()
    {
        // Full wheels, frame, pedals and a little carrier leaning on the fence.
        At(2.51f,0,9.091f,-8,()=>
        {
            const int aqua=0x139EAA,steel=0x354458,chrome=0xD0DAD7,seat=0x974629;
            V crank=P(-.093f,.352f,0),head=P(.394f,.868f,0),post=P(-.264f,.888f,0);
            foreach(int d in Sides)
            {
                V hub=P(.603f*d,.365f,0);
                BandedRing(hub,.328f,.038f,0x242937,0x242937);
                Hoop(hub,.283f,.014f,chrome,Metal,16);
                Rod(hub-Z*.091f,hub+Z*.091f,.052f,steel,8,Metal);
                for(int i=0;i<6;i++)
                {
                    V spoke=P(M.Sin(i*Tau/12),M.Cos(i*Tau/12),0)*.286f;
                    Rod(hub+spoke,hub-spoke,.006f,chrome,4,Metal);
                }
                if (d<0) Rod(hub+Z*.063f,crank,.032f,aqua,7,Metal);
                Rod(hub-Z*.063f,d<0?post:head,.034f,aqua,7,Metal);
                Rod(crank+Z*.065f*d,crank+P(.136f*d,.062f*d,.078f*d),.019f,chrome,6,Metal);
                Box(crank.x+.144f*d,crank.y+.062f*d,.144f*d,.123f,.037f,.141f,steel);
            }
            Rod(post,crank,.041f,aqua,9,Metal);
            Rod(head,crank,.047f,aqua,8,Metal);
            Rod(head,post-Y*.228f,.034f,0xF7B642,7,Metal);
            Rod(post,post+Y*.106f,.023f,chrome,6,Metal);
            Oval(post.x,post.y+.106f,0,.184f,.047f,.084f,seat,Matte,9,4);
            Rod(head,head+Y*.211f,.027f,chrome,6,Metal);
            Rod(head+Y*.211f-Z*.252f,head+Y*.211f+Z*.252f,.029f,steel,7,Metal);
            Rod(crank,crank-Z*.107f,.109f,0x5A6572,12,Metal);
            Rod(crank-Z*.11f,crank-Z*.131f,.073f,chrome,10,Metal);
            Chamfer(.597f,.868f,0,.272f,.228f,.348f,.039f,0xD69444,Timber);
            Box(.597f,.958f,0,.304f,.043f,.365f,0xFFDE85);
            Box(.597f,.982f,0,.235f,.009f,.294f,0x855339);
            Rod(crank+Z*.026f,P(-.331f,.019f,.229f),.018f,steel,6,Metal);
            Shade(0,0,1.129f,.332f,.73f);
        });
    }

    void StreetCourt()
    {
        Group("Downtown skyline",()=>At(0,0,22,0,()=>Skyline(40),.58f));
        Group("Brownstones and exterior stairs",()=>
        {
            foreach(int d in Sides)
            {
                for(int j=0;j<5;j++)
                    Apartments(d*7.15f,14.28f-j*6.53f,90*d,
                        Pick(0xBC7048,0xE2BB8C,0xAC5D48,0xD79459),3+j%3,j==0 || j==2);
                At(0,0,13,0,()=>Apartments(d*7.08f,20.24f,0,d<0?0xE1A157:0xB96646,3,d>0),.695f);
                Apartments(d*5.98f,35.33f,0,0xBFA18A,2);
            }
            Box(0,-.176f,32,42,.34f,29,0x757988);
            Box(0,.011f,25.632f,5.42f,.039f,29.29f,0x536271);
            for(int j=0;j<10;j++)
                Box(0,.038f,12.676f+j*2.85f,.108f,.011f,1.41f,0xEFBD50);
            foreach(int d in Sides)
            {
                Box(d*2.78f,.083f,25.523f,.235f,.193f,28.78f,0xBBB1A4);
                Box(d*4.749f,.043f,25.523f,3.714f,.213f,28.78f,0xA49682,Stone);
                for(int j=0;j<5;j++)
                    Box(d*(.365f+j*.474f),.037f,19.031f,.222f,.011f,1.237f,0xE9DDD1);
            }
            Box(0,-.21f,-21,38,.36f,6,0x8B919B);
        });
        Group("Water tower and power lines",()=>
        {
            At(4.77f,6.34f,28.15f,0,()=>
            {
                foreach (int d in Sides)foreach(int f in Sides)
                    Bar(P(d*1.09f,0,f*1.09f),P(d*.68f,2.3f,f*.68f),.095f,.114f,0x3B3942);
                Pole(0,2,0,1.22f,2.42f,0x816451,14,Timber);
                for(int j=0;j<4;j++) Pole(0,2.11f+j*.72f,0,1.254f,.072f,0x4F5159,14,Metal);
                Pole(0,4.41f,0,1.47f,.75f,0x5B6A74,14,Metal,.04f);
            },.465f);
            for(int k=0;k<3;k++)
            {
                float z=15.53f+8.06f*k;
                Pole(-3.3f,0,z,.087f,6.33f,0x734B3A,7,Timber);
                Box(-3.3f,6.04f,z,1.1f,.127f,.126f,0x764632);
                foreach(int s in Sides)
                {
                    Pole(-3.3f+s*.4f,6.041f,z,.067f,.262f,0x5A757E,7,Metal);
                    Pole(-3.3f+s*.4f,6.203f,z,.091f,.064f,0xB8CCB4,7);
                }
                if(k==0)
                {
                    Chamfer(-3.279f,3.43f,z-.226f,.491f,.704f,.296f,.071f,0x688193,Metal);
                    Pole(-3.3f,1.431f,z,.112f,.537f,0xF7BE46,9,Metal);
                    Pole(-3.3f,1.651f,z,.114f,.103f,0x424763,9,Metal);
                }
                if(k==2)continue;
                foreach(int side in Sides)Cable(P(-3.3f+side*.4f,6.05f,z),P(-3.3f+side*.4f,6.05f,z+8.06f),.44f,.024f,0x413B4E);
            }
            Cable(P(-6.52f,6.47f,12.24f),P(6.52f,7.18f,10.58f),1.54f,.017f,0x424256);
        });
        Group("Chain link enclosure",()=>
        {
            At(0,0,9.67f,0,()=>WireFence(11.64f,2.74f));
            At(0,0,-17.65f,180,()=>WireFence(11.64f,2.74f));
            foreach(int d in Sides)At(5.82f*d,0,-4.04f,d*90,()=>WireFence(27.3f,2.74f));
        },true);
        Group("Courtside trees and benches",()=>
        {
            foreach(int d in Sides)
            {
                Tree(d*3.84f,14.9f,d==1?5.1f:4.68f,Green,true);
                Tree(d*5.98f,5,5.13f,Green);
                Tree(d*5.8f,-6,6,Green);
                Shrub(d*3.54f,0,10.88f,1.16f);
                Bench(d*5.16f,2.54f,d*90);
            }
            StreetBicycle();
            Bench(-4.38f,8.39f,0);
            Pole(-3.02f,0,8.94f,.307f,.836f,0x496A57,14,Metal,.352f);
            Pole(-3.02f,.838f,8.94f,.397f,.12f,0x406851,14,Metal);
            Pole(-3.02f,.952f,8.94f,.302f,.061f,0x355350,14,Metal);
            Pole(-3.02f,1.01f,8.94f,.244f,.015f,0x26363F,14);
            for(int j=0;j<12;j++)
            {
                float a=j*Tau/12;
                Pole(-3.02f+.325f*M.Cos(a),.084f,8.94f+.325f*M.Sin(a),.021f,.693f,0x305449,5,Metal);
            }
            Hoop(P(-2.45f,.39f,9.14f),.336f,.112f,0x31313D,Matte,15);
        },true);
        Group("Painted lightning wall",()=>
        {
            At(5.24f,0,7.35f,64,()=>
            {
                Box(0,1.68f,0,4.39f,3.35f,.26f,0xD9BD92,Stone);
                Chamfer(0,3.39f,0,4.49f,.154f,.37f,.044f,0xB29673);
                Box(0,.207f,-.032f,4.404f,.401f,.342f,0x82736D,Stone);
                foreach(int s in Sides)
                {
                    Box(0,1.591f+s*1.112f,-.146f,3.876f,.071f,.033f,0x367788);
                    for (int k=0;k<5;k++)
                        Box(s*(1.58f-.225f*k),1.614f+s*1.235f,-.154f,.163f,.044f,.035f,0xF7E1A7);
                }
                for(int i=-1;i<=1;i++)
                {
                    int c=i<0?0xD94C6F:i==0?0x25C9D6:0xFFBD27;
                    V v=P(i,0,-.286f-.033f*i);
                    Bar(v+P(.5f,2.56f,0),v+P(-.47f,1.45f,0),.047f,.367f,c);
                    Bar(v+P(-.47f,1.45f,0),v+P(.47f,1.73f,0),.05f,.311f,c);
                    Bar(v+P(.47f,1.73f,0),v+P(-.43f,.67f,0),.05f,.344f,c);
                }
            });
        },true);
    }

    void Cart(float x,float z,float angle)
    {
        At(x,0,z,angle,()=>
        {
            const int timber=0x7F3925,brass=0xDA8845;
            Chamfer(0,.677f,0,2.33f,.834f,1.077f,.046f,timber,Timber);
            Box(0,.72f,-.567f,2.174f,.532f,.062f,0x56222B,Timber);
            for (int k=-4;k<=4;k++)
                Box(k*.216f,.72f,-.608f,.188f,.452f,.031f,k%2==0?0xAD5233:0x9C4027,Timber);
            Box(0,.941f,-.62f,2.13f,.041f,.054f,0xFFC96E,Lamp);
            Box(0,.487f,-.62f,2.13f,.041f,.054f,0xC77F38,Metal);
            Box(0,1.097f,0,2.534f,.12f,1.258f,brass);
            foreach(int d in Sides)
            {
                Hoop(P(d*.767f,.368f,-.704f),.32f,.066f,0x4E2424,Timber,14);
                for(int j=0;j<4;j++)
                {
                    float t=Tau*j/8;
                    V q=P(.316f*M.Cos(t),.316f*M.Sin(t),0),v=P(d*.767f,.37f,-.704f);
                    Rod(v-q,v+q,.024f,brass,5);
                }
                Rod(P(d*.767f,.37f,-.567f),P(d*.767f,.37f,-.781f),.072f,brass,8,Metal);
                Box(d*1.02f,1.696f,.252f,.098f,1.48f,.1f,timber);
            }
            for(int j=-5;j<=5;j++)
                At(P(j*.234f,2.325f,0),Q.Euler(-18,0,0),()=>
                {
                    int c=j%2==0?0xFFCF8B:0xDD3929;
                    Box(0,0,0,.234f,.094f,1.77f,c);
                    Box(0,-.136f,-.84f,.234f,.28f,.099f,c);
                    Oval(0,-.271f,-.84f,.117f,.086f,.049f,c,Matte,8,4);
                });
            Box(0,1.982f,0,1.86f,.077f,.271f,0xFFB75A,Glow);
            bool tea=x>0;
            // Steamers, tea jars, skewers and a small lit counter have distinct
            // shapes even at match distance. Keep the previous layout seed.
            for(int k=0;k<10;k++)
            {
                float xx=(k%5-2)*.184f-.533f+Rand(-.022f,.022f);
                float depth=k<5?-.23f:-.013f;
                float zz=depth+Rand(-.031f,.031f);
                float h=Rand(.19f,.286f);
                int c=Pick(0xFFD68D,0xF5A234,0xE45932);
                if(tea)
                {
                    Pole(xx,1.151f,zz,.072f,h,k%2==0?0x80B7A5:0xE9B778,7,Matte,.085f);
                    Pole(xx,1.15f+h,zz,.087f,.028f,0xFFEACC,7);
                }
                else
                    Oval(xx,1.303f+.047f*(k/5),zz,.096f,h*.31f,.086f,c,Matte,7,4);
            }
            if(!tea) Chamfer(-.534f,1.214f,-.131f,.992f,.112f,.532f,.03f,0xD79B5A,Timber);
            Pole(.497f,1.152f,-.107f,.251f,.163f,0xC98239,12,Timber);
            Pole(.497f,1.295f,-.107f,.264f,.039f,0xF2BC5C,12,Metal);
            for(int j=-1;j<=1;j++)
            {
                V origin=P(.498f+.067f*j,1.259f,-.122f);
                V dir=P(.142f*j,.583f,.067f*j);
                Rod(origin,origin+dir,.017f,0xFFEF9C,5,Timber);
                for(int k=0;k<3;k++)
                {
                    V p=origin+dir*(.221f+.25f*k);
                    Oval(p.x,p.y,p.z,.083f,.084f,.079f,tea?0xFFA232:0xF34021,Matte,7,4);
                }
            }
            Lantern(.967f,1.774f,-.367f,.121f,tea);
            Shade(0,0,2,.87f,.69f);
            Shade(0,-.42f,2.8f,2.54f,.74f,true);
        });
    }

    void LanternMarket()
    {
        Hills(true);
        Group("Dusk skyline",()=>
        {
            At(0,0,20,0,()=>Skyline(52,true),.72f);
            DistantHouses(54.129f,true);
            At(0,0,26,0,()=>
            {
                Pole(0,0,49,.318f,10.5f,0x443F6E,10,Metal,.26f);
                for(int i=0;i<4;i++)
                {
                    Box(0,1.05f+i*1.803f,48.136f,4.123f-.619f*i,1.84f,3.017f,0x5C284A);
                    for(int j=-2;j<=2;j++)
                        Box(j*(.71f-.098f*i),1.33f+i*1.808f,46.607f,.478f-.066f*i,.72f,.19f,0xFF8342,Lamp);
                    float y=1.96f+i*1.8f,half=2.671f-.315f*i;
                    Box(0,y,48.13f,2*half,.272f,4.26f,0x342341);
                    for(int k=-4;k<4;k++)
                    {
                        V RoofPoint(float t)=>P(t*half,y+.302f*t*t*t*t,45.965f);
                        V a=RoofPoint(k*.25f),b=RoofPoint((k+1)*.25f);
                        Face(a,a+Y*.447f+Z*1.437f,b+Y*.447f+Z*1.437f,b,0x352242);
                        Bar(a,b,.103f,.073f,0xF88A46,Lamp);
                    }
                }
                Pole(0,7.51f,48.19f,2.133f,1.73f,0x63314E,8,Matte,.224f);
                Pole(0,9.12f,48.19f,.113f,2.46f,0xFFAC59,8,Lamp,.017f);
                for(int j=0;j<3;j++)
                    Oval(0,9.301f+j*.374f,48.19f,.356f-j*.074f,.146f,.35f-j*.078f,0xFE9058,Lamp,9,4);
            },.65f);
        });
        foreach(int side in Sides)
        {
            int d=side;
            Group(d<0?"West arcade":"East arcade",()=>
            {
                for(int k=-3;k<=5;k++)
                {
                    float z=10.04f+k*6.26f;
                    TraditionalHouse((k<=0?6.05f:4.52f)*d,z,d*90,true,6.25f,k%3==0?3:2,k>=-1 && k<=2);
                    if (k>0)
                    {
                        StreetLamp(d*3.39f,z,.73f,true);
                        Shrub(d*3.41f,0,z-1.47f,.616f,Dark,true);
                    }
                }
            });
            Group(d<0?"Snack carts":"Tea carts",()=>
            {
                Cart(d*4.65f,9.84f,d*48);
                Cart(d*5.06f,.89f,d*90);
                Cart(d*3.756f,19.6f,d*77);
                Bench(d*5.099f,-4.14f,d*90);
                Tree(5.195f*d,6.05f,6.01f,d<0?Pink:Dark,false);
                Shrub(d*4.447f,0,8.01f,.56f,Dark,true);
                StreetLamp(d*4.552f,4.34f,.78f,true);
            });
        }
        Group("Lantern canopy",()=>
        {
            foreach(float z in new[]{-7.5f,2,9.32f,14.04f,20.28f,27.2f,36.6f})
            {
                float half=z>13?4.65f:6.11f, y=z<8?11.32f:7.33f+.049f*(z-9.32f);
                if (z<8) foreach(int d in Sides) Pole(d*half,5.49f,z,.057f,y-5.43f,0x6D3445,7,Timber);
                Cable(P(-half,y,z),P(half,y,z),1.29f,.029f,0x412339,22);
                for(int j=-5;j<=5;j++)
                {
                    if(z>19 && j%2==0) continue;
                    float x=j*.169f, r=j%2==0?.286f:.23f;
                    Lantern(half*x,y-1.29f*(1-x*x)-r*1.68f,z,r,j%3==0);
                }
            }
        });
        Group("Hanging shop signs",()=>
        {
            foreach(int d in Sides)
            for(int j=0;j<5;j++)
            {
                float z=11.67f+j*6.25f,x=(j==0?5:3.62f)*d;
                Box(x+.206f*d,3.275f,z,1.806f,.086f,.087f,0x934424);
                Chamfer(x,2.604f,z,.61f,1.189f,.223f,.038f,0x6B2122,Timber);
                Box(x,2.606f,z-.121f,.531f,1.094f,.052f,d<0?0xB9341A:0x196066);
                foreach(int side in Sides)
                {
                    Box(x+.21f*side,3.211f,z,.048f,.189f,.058f,0xFFB547,Metal);
                    Box(x,2.606f+.497f*side,z-.158f,.477f,.041f,.074f,0xFFE796,Lamp);
                }
                if(d<0)
                {
                    Rod(P(x,2.177f,z-.198f),P(x,2.962f,z-.198f),.022f,0xFFCF7A,6,Lamp);
                    for(int i=-1;i<=1;i++)
                        Oval(x,2.675f+i*.203f,z-.191f,.118f,.096f,.06f,0xFFBE52,Lamp,7,4);
                }
                else
                {
                    Pole(x,2.353f,z-.215f,.11f,.272f,0xFFD266,8,Lamp,.183f);
                    for(int k=-1;k<=1;k++)
                        Rod(P(x+.077f*k,2.696f,z-.19f),P(x+.077f*k-.021f,2.829f,z-.19f),.016f,0xFFE4A2,5,Lamp);
                }
                Pole(x,1.734f,z,.094f,.298f,0xF7A531,7,Glow,.038f);
            }
        });
    }

    void FitnessStation(float x,float z)
    {
        At(x,0,z,-18,()=>
        {
            foreach(int d in Sides)
            {
                Pole(d*.645f,0,0,.11f,1.336f,0x285C9F,10,Metal,.082f);
                Pole(d*.645f,0,0,.19f,.12f,0x2D5284);
                Rod(P(d*.645f,1.223f,0),P(d*.412f,1.695f,-.32f),.062f,0xF77818,8,Metal);
                Hoop(P(d*.42f,1.667f,-.327f),.342f,.042f,0xFF9331,Metal,12);
                Box(.32f*d,.338f,-.12f,.496f,.113f,.381f,0xF58B29);
            }
            Rod(P(-.69f,.471f,0),P(.69f,.471f,0),.069f,0x245B98,8);
            Shade(0,0,1.73f,.69f,.53f);
        });
    }

    void ChangAn()
    {
        Hills();
        At(0,0,14.4f,0,Fortifications,.82f);
        PalaceGarden();
    }

    void Fortifications()
    {
        Group("City wall and open arch",()=>
        {
            Arch(20.9f,63,4.13f,1.98f,1.77f,5.93f,0xAC9175,0xD4B688);
            // Stone courses follow the existing gate opening. Side panels use
            // the same vermilion timber and aged brass as the eaves.
            Box(0,5.664f,18.768f,62.95f,.167f,.283f,0xE5B984,Stone);
            Box(0,5.412f,18.765f,62.95f,.111f,.179f,0x87513B,Timber);
            Chamfer(0,4.794f,18.716f,2.694f,.833f,.286f,.057f,0x743622,Timber);
            Box(0,4.795f,18.552f,2.435f,.643f,.087f,0x29434A);
            ShuttleMark(0,4.801f,18.425f,.501f,-25,0xFFE68A,0xD89646);
            foreach(int d in Sides)
            {
                for(int j=0;j<3;j++)
                    Box(.696f*d,4.687f+j*.106f,18.482f,.493f+.127f*(j%2),.046f,.084f,0xF5CB65,Metal);
                for(int k=0;k<5;k++)
                {
                    float x=d*(2.972f+3.235f*k);
                    Chamfer(x,2.664f,18.781f,.449f,5.392f,.454f,.044f,0x97765B,Stone);
                    Box(x,.369f,18.633f,.704f,.756f,.573f,0x726554,Stone);
                    Box(x,5.16f,18.608f,.733f,.346f,.675f,0xCD9F75);
                    if(k>2)continue;
                    Box(x,4.852f,18.181f,.127f,.143f,1.061f,0x592F2A,Timber);
                    Lantern(x,4.249f,17.779f,.343f);
                }
                // Gold borders trace the split tails, clear of the arch.
                float center=d*4.552f;
                Rod(P(center-.981f,5.24f,18.442f),P(center+.981f,5.24f,18.442f),.089f,0x5A2B25,8,Timber);
                Box(center,3.832f,18.441f,1.417f,2.764f,.105f,0xA3221A,Timber);
                foreach(int side in Sides)
                {
                    V tip=P(center+side*.708f,1.861f,18.389f);
                    V mid=P(center,2.454f,18.389f);
                    Tri(mid,P(tip.x,mid.y,tip.z),tip,0xA3221A);
                    Box(center+.628f*side,3.644f,18.362f,.061f,3.121f,.044f,0xF3B550);
                    Bar(mid-Z*.032f,tip+Y*.071f-Z*.032f,.059f,.056f,0xFFE9A3,Metal);
                }
                Hoop(P(center,4.04f,18.322f),.476f,.049f,0xDE9831,Metal,16);
                ShuttleMark(center,4.05f,18.25f,.773f,-27,0xFFE493,0x9C3021);
            }
            Box(0,6.04f,20.9f,63.21f,.26f,4.62f,0xD2B388);
            for(int k=-20;k<=20;k++)
            {
                Box(k*1.526f,6.45f,19.21f,.956f,.648f,.84f,0xBC9C78,Stone);
                Box(k*1.526f,6.8f,19.21f,1.031f,.101f,.922f,0xDBC39A);
            }
            foreach (int d in Sides)
                Box(10.34f*d,2.08f,18.76f,15.88f,.166f,.25f,0x7B634F);
        });
        Group("Two storey guard tower",()=>
        {
            for(int j=0;j<2;j++)
            {
                float w=8.46f-j*2.364f,y=6.143f+j*2.052f;
                Box(0,y+.911f,20.974f,w,1.876f,3.499f,0x882D1B,Timber);
                for(int k=-3;k<=3;k++)
                {
                    Window(k*w/7,y+1.109f,19.165f,w*.101f,.916f,0x56291C,0xB65D2A,3,1);
                    Pole(k*w/6,y-.053f,18.82f,.107f,1.97f,0xC14724,8,Timber);
                }
                Box(0,y+.345f,18.724f,w+.436f,.143f,.232f,0xCF4623);
                Box(0,y+1.702f,18.744f,w+.567f,.11f,.29f,0xEAB54B);
                TileRoof(0,y+2.026f,20.86f,w*.611f,3.083f,1.066f,0x404A54,0x963821,true);
            }
        });
    }

    void PalaceGarden()
    {
        Group("Autumn trees and planting",()=>
        {
            foreach (int d in Sides)
            {
                Tree(6.21f*d,8.617f,7.124f,Gold,true,-d*.19f);
                Tree(6.57f*d,-5.53f,6.29f,Gold);
                Tree(3.683f*d,37.467f,6.52f,d<0?Gold:Red);
                for(int k=0;k<5;k++)
                    Tree(d*(1.77f+.44f*k),39.01f+3.089f*k,Rand(4.1f,6),k%2==0?Gold:Red);
                for(int j=0;j<8;j++)
                {
                    Tree(d*(7.14f+3.345f*j),20.356f,Rand(4.16f,5.73f),j%3==0?Gold:Red);
                    Shrub(d*(3.433f+.937f*j),.303f,15.11f,Rand(.683f,.976f),j%2==0?Gold:Green);
                }
            }
            for(int j=0;j<8;j++)
                Tree((j-3.5f)*3.61f,45.12f,Rand(3.6f,5.1f),j%2==0?Gold:Red);
            for(int j=-3;j<=3;j++)
                Oval(j*1.237f,.648f,43.27f+M.Sin(j*2),1.017f,Rand(1.02f,1.49f),1.335f,j%2==0?0xA89735:0xDEA627,Leaf,8,5,.136f);
            Litter(138);
        },true);
        Group("Plaza seats and street lanterns",()=>
        {
            StreetLamp(-4.11f,10.35f,1.076f);
            StreetLamp(-4.48f,2.38f,.97f);
            foreach (int d in Sides)
            {
                for(int j=0;j<4;j++)
                {
                    float z=18.25f+j*3.19f;
                    Box(3.46f*d,.23f,z,1.44f,.46f,2.93f,0xA68975,Stone);
                    Box(3.46f*d,.454f,z,1.52f,.106f,3.0f,0xD4B692);
                    Shrub(3.46f*d,.449f,z-.59f,.843f,j%2==0?Green:Gold);
                    Shrub(3.46f*d,.449f,z+.631f,.907f,j%2==0?Gold:Green);
                    if (j%2==0) StreetLamp(d*4.47f,z,.86f);
                }
                Box(6.76f*d,.17f,15.06f,7.73f,.34f,2.14f,0x988979,Stone);
                Box(6.76f*d,.33f,15.06f,7.77f,.117f,2.16f,0xD6C6AF);
                for (int j=-2;j<=1;j++)
                    Bench(5.38f*d,j*4.9f,d*90);
            }
            Bench(-4.02f,12.68f,14);
            FitnessStation(4.18f,11.32f);
            FitnessStation(5.57f,13.1f);
        },true);
    }
}
