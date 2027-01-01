using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    internal const string SurfaceName="Water surface";
    const string Bridge="Stone moon bridge", Sampan="Boat with woven awning";
    const string Ferry="River cruiser", SkylineName="Pudong skyline", Quay="Huangpu and quay";
    internal static bool Reflected(string name)
        => name==Bridge || name==Sampan || name==Ferry || name==SkylineName || name==Quay;

    internal static float Level(int number)
    {
        if(number==4) return -.432f;
        if(number==9) return -.642f;
        throw new System.ArgumentOutOfRangeException(nameof(number));
    }

    void River(float width,float start,float end,int water)
    {
        float y=Level(id);
        Group(SurfaceName,()=>Face(P(-width,y,start),P(-width,y,end),P(width,y,end),P(width,y,start),water,Water));
    }

    // Keel and gunwales follow a curved hull. Boats stay below the quay and
    // never share a surface or collider with the game court.
    void Hull(float length,float width,float height,int color,int trim)
    {
        V Rib(int i,int side,bool top)
        {
            float x=i/9f, beam=width*(1-M.Pow(M.Abs(x),3)*.955f);
            return P(x*length,(top?height:-.119f)+M.Pow(x,4)*height*.456f,side*beam*(top?1:.69f));
        }
        for(int i=-9;i<9;i++)
        {
            foreach(int d in Sides)
            {
                V a=Rib(i,d,true),b=Rib(i+1,d,true);
                if (d<0) Face(Rib(i,d,false),a,b,Rib(i+1,d,false),color,Matte,.58f,1);
                else Face(Rib(i+1,d,false),b,a,Rib(i,d,false),color,Matte,.58f,1);
                Rod(a,b,height*.084f,trim,6);
            }
            Face(Rib(i,-1,true),Rib(i,1,true),Rib(i+1,1,true),Rib(i+1,-1,true),trim);
            Face(Rib(i+1,-1,false),Rib(i+1,1,false),Rib(i,1,false),Rib(i,-1,false),color);
        }
        foreach(int d in Sides)
            Face(Rib(d*9,-1,false),Rib(d*9,-1,true),Rib(d*9,1,true),Rib(d*9,1,false),color);
    }

    void Canal()
    {
        Atmosphere();
        Hills();
        River(44.5f,8,72,0x167D8C);
        Group("Canal and granite embankments",()=>
        {
            Box(0,-.412f,9.036f,42,.81f,1.129f,0x817F78,Stone);
            for(int j=-9;j<=9;j++)
            {
                float x=j*1.37f;
                Box(x,.368f,9.302f,.22f,.742f,.251f,0xA4A8A5,Stone);
                Box(x,.773f,9.302f,.313f,.136f,.322f,0xD3CEBC);
                Oval(x,.868f,9.302f,.099f,.136f,.099f,0xC3C0B4,Matte,6,4);
                if (j==9)continue;
                Box(x+.688f,.523f,9.302f,1.38f,.099f,.185f,0xBCBBB0);
                Box(x+.688f,.166f,9.302f,1.38f,.114f,.206f,0xA6A7A0);
                for(int n=0;n<4;n++)
                    Box(x+.255f+n*.289f,.331f,9.302f,.082f,.31f,.136f,0x8E9294);
            }
            foreach(int d in Sides)
            {
                Box(15.368f*d,-.384f,30,22,.927f,43,0x6A7775,Stone);
                Box(15.36f*d,.136f,30,22.21f,.146f,43,0xBAAC93,Stone);
                Box(5.45f*d,.137f,0,2.063f,.276f,17.976f,0xA79E8A,Stone);
            }
        },true);
        Group(Bridge,()=>
        {
            const float z=26.7f;
            // A true curved deck above the boat passage.
            V Point(int j,float y,float dz) => P(j*.4375f,3.214f-.0414f*j*j+y,z+dz);
            for(int j=-8;j<8;j++)
            {
                V a=Point(j,0,-.94f),b=Point(j+1,0,-.94f);
                V c=Point(j,0,.94f),d=Point(j+1,0,.94f);
                Face(a,c,d,b,0xC3B9A6,Stone);
                V drop=Y*.566f;
                Face(a-drop,b-drop,d-drop,c-drop,0x776B64);
                foreach(int side in Sides)
                {
                    V u=Point(j,0,side*.94f),v=Point(j+1,0,side*.94f);
                    Face(u-drop,u,v,v-drop,j%2==0?0xA79D8C:0xB4A793,Stone);
                    Bar(u+Y*.56f,v+Y*.56f,.092f,.111f,0xCDC0A5);
                    Bar(u+Y*.29f,v+Y*.29f,.081f,.067f,0xA69981);
                    if (j%2==0)
                        Box(u.x,u.y+.338f,u.z,.128f,.71f,.15f,0xC5B9A2);
                }
            }
            foreach(int side in Sides)
            {
                Box(4.239f*side,.003f,z,1.588f,1.17f,2.04f,0x968D7E,Stone);
                Box(3.473f*side,.069f,z,.492f,1.393f,2.18f,0xB4A894,Stone);
                Box(3.47f*side,.954f,z-.94f,.126f,.744f,.143f,0xCFBDA0);
            }
        });
        foreach(int side in Sides)
        {
            int d=side;
            Group(d<0?"West canal houses":"East canal houses",()=>
            {
                for(int i=0;i<6;i++)
                {
                    float z=12.88f+i*6.35f;
                    TraditionalHouse(6.17f*d,z,d*90,false,6.166f,i%3==1?1:2,i<=3);
                    Shrub(d*4.96f,.21f,z-1.21f,.79f,Green,i%2==0);
                }
            });
        }
        Group(Sampan,()=>
        {
            At(2.11f,-.447f,14.977f,28,()=>
            {
                Hull(1.974f,.653f,.399f,0x76442C,0xC2844B);
                for(int j=-1;j<=1;j++)
                    foreach(int d in Sides)
                        Pole(j*.85f,.377f,d*.417f,.043f,.796f,0x542814,6);
                for(int j=0;j<10;j++)
                {
                    float a=M.PI*j/10,b=M.PI*(j+1)/10;
                    V p=P(0,1.074f+.416f*M.Sin(a),.572f*M.Cos(a));
                    V q=P(0,1.074f+.416f*M.Sin(b),.572f*M.Cos(b));
                    Face(p-X,p+X,q+X,q-X,j%2==0?0xBF9259:0xCE9E62,Timber);
                    for(int k=-1;k<=1;k++) Rod(p+X*k,q+X*k,.033f,0x694322,5);
                }
                Rod(P(-1.266f,.747f,-.45f),P(-2.42f,-.096f,-1.132f),.034f,0x6B4124,6);
                Lantern(.874f,.851f,-.435f,.125f);
            });
        });
        Group("Willows and spring flowers",()=>
        {
            Tree(-5.144f,7.454f,8.971f,Willow,true,.458f);
            Tree(5.257f,7.833f,8.36f,Pink,true,-.38f);
            foreach(int d in Sides)
            {
                Tree(5.34f*d,.736f,6.948f,Green);
                Tree(5.546f*d,20.429f,6.97f,Willow,false,-.14f*d);
                Tree(5.16f*d,-6.546f,6.571f,Green);
                for(int k=0;k<9;k++) Shrub(d*4.91f,.185f,-6.91f+k*1.789f,.961f,Green,true);
                for(int k=0;k<5;k++) Tree(d*Rand(5.7f,10.6f),35+3.59f*k,Rand(5,9),Green);
            }
        },true);
    }

    void PearlTower(float x,float z)
    {
        At(x,0,z,0,()=>
        {
            for(int i=0;i<3;i++)
            {
                V ray=P(M.Sin(i*Tau/3),0,M.Cos(i*Tau/3));
                Rod(ray*2.69f,P(0,4.14f,0),.324f,0xE1CAB6,9,Metal,.157f);
                Rod(ray*.539f+Y*3.74f,ray*.409f+Y*10.318f,.169f,0xDCD2C8,9,Metal);
            }
            foreach(float h in new[]{4.12f,9.43f,11.697f})
            {
                float r=h>11?.434f:h>8?1.11f:1.588f;
                Oval(0,h,0,r,r*.976f,r,0xD9516A,Metal,18,10);
                Pole(0,h-.09f,0,r*1.033f,.198f,0xF0D9C4,18,Metal);
                Pole(0,h+r*.216f,0,r*.998f,.139f,0x6B5773,18,Metal);
            }
            Pole(0,9.907f,0,.268f,2.146f,0xD3C8B6,10,Metal,.132f);
            Pole(0,11.856f,0,.114f,2.457f,0xBD4D5C,8,Metal,.046f);
        });
    }

    void Riverside()
    {
        Atmosphere();
        River(89,12,83,0x196CA4);
        Group(Quay,()=>
        {
            Box(0,-.59f,13.126f,48,1.155f,1.736f,0x76859A,Stone);
            Box(0,-.511f,54.443f,185,1.705f,23.1f,0x718097);
            Box(0,.359f,44.173f,184,.206f,3.028f,0xBCBCB3);
            // The observation tower stands on a stepped quay jutting into the river.
            Pole(-9.011f,-1.21f,44.857f,4.81f,1.802f,0x697B87,24,Stone,4.429f);
            Pole(-9.011f,.57f,44.857f,4.469f,.187f,0xD6D1B9,24);
            Pole(-9.011f,.748f,44.857f,3.09f,.606f,0x688B9F,24,Glass,2.791f);
            Pole(-9.011f,1.342f,44.857f,2.867f,.142f,0xEAE1D4,24);
            for(int k=0;k<91;k++)
            {
                float x=-88.216f+k*1.951f;
                if (M.Abs(x+9.011f)<3.2f) continue;
                Oval(x,.753f,44.667f,1.64f,.829f,1.585f,0x448477,Leaf,7,4,.192f);
            }
        });
        Group(SkylineName,()=>
        {
            At(0,0,18,0,()=>Skyline(52,false,28),.636f);
            At(0,0,19,0,()=>Skyline(66,false,26),.683f);
            At(-9.011f,.57f,44.857f,0,()=>PearlTower(0,0),.758f);
            At(7.354f,0,47.248f,-17,()=>
            {
                Box(0,4.676f,0,2.743f,9.744f,2.36f,0x4686BA,Glass);
                foreach(int d in Sides)
                {
                    Bar(P(d*1.207f,.132f,0),P(d*.793f,11.985f,0),.445f,2.419f,0x9CBFCB,Metal);
                    Box(d*1.028f,10.382f,0,.368f,3.314f,2.381f,0x6497BF);
                }
                Box(0,11.846f,0,2.028f,.418f,2.386f,0x96BEDF);
            },.835f);
            for (int j=0;j<16;j++)
                At(11.184f,.728f*j+.383f,49.713f,j*3.92f,()=>
                {
                    float w=3.612f-.057f*j;
                    Box(0,0,0,w,.69f,w*.81f,0x538AB5,Glass);
                    Box(0,-.324f,0,w+.084f,.075f,w*.841f,0xBAD5E0,Metal);
                });
        });
        Group(Ferry,()=>
        {
            At(5.073f,-.656f,30.205f,-11,()=>
            {
                Hull(2.856f,.773f,.417f,0xEFEDE5,0x30597D);
                for(int j=0;j<2;j++)
                {
                    float w=3.572f-j*.796f,y=.616f+j*.441f;
                    Box(-.154f,y,0,w,.447f,1.069f,0xF1F4F1);
                    Box(-.154f,y+.229f,0,w+.206f,.104f,1.224f,0xF9F9EE);
                    Box(-.154f,y+.046f,-.545f,w-.132f,.216f,.057f,0x386386,Glass);
                    for(int k=-3;k<=3;k++) Box(k*w/7-.154f,y+.016f,-.588f,.059f,.342f,.038f,0xFFFFFF);
                }
                Pole(-.3f,1.274f,0,.032f,.596f,0xD3CFB9);
                Box(-.158f,1.724f,0,.269f,.164f,.038f,0xD1392C);
            });
        });
        Group("Steel balustrades",()=>
        {
            At(0,0,13.849f,0,()=>Rail(16,10,1.098f));
            foreach(int d in Sides)
                At(8.003f*d,0,-1.941f,d*90,()=>Rail(31.57f,20,1.074f));
        },true);
        Group("Shade canopies",()=>
        {
            foreach(int d in Sides)
            for(int k=0;k<3;k++)
            {
                float z=9.667f-9.457f*k;
                Pole(d*6.672f,0,z,.163f,5.196f,0xCAD9E2,10,Metal);
                Bar(P(d*6.675f,3.19f,z),P(d*(k==2?4.774f:4.218f),5.507f,z),.159f,.17f,0xCED5DE,Metal);
                At(P(d*(k==2?6.764f:6.156f),5.554f,z),Q.Euler(0,0,-d*10),()=>
                {
                    Box(0,0,0,4.799f,.161f,6.194f,0xE5EAF0);
                    for(int j=-2;j<=2;j++)
                        Box(0,-.124f,j*1.473f,4.91f,.13f,.109f,0xBBC9D8);
                    Box(-d*2.39f,-.13f,0,.14f,.214f,6.36f,0xEBF0F5);
                });
            }
        },true);
        Group("Planters and waterfront seats",()=>
        {
            foreach(int d in Sides)
            {
                for(int j=-2;j<=2;j++)
                {
                    float z=j*5.16f;
                    float x=5.253f*d;
                    Box(x,.342f,z,1.342f,.701f,1.66f,0xD2D9DE,Stone);
                    Box(x,.679f,z,1.405f,.121f,1.766f,0xF4F2F0);
                    Shrub(x,.706f,z,.84f,Dark,j%2==0);
                    Shade(x,z,1.278f,1.611f,.6f);
                }
                Bench(5.2f*d,7.848f,d*90);
                Bench(5.2f*d,-2.381f,d*90);
            }
        },true);
    }
}
