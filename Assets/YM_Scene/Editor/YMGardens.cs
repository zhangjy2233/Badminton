using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    void Gazebo(float x,float z)
    {
        At(x,0,z,-17,()=>
        {
            const int wood=0x805134;
            Pole(0,.013f,0,1.677f,.28f,0x876F5C,8);
            Pole(0,.285f,0,1.583f,.19f,0xC0AB95,8);
            for(int j=0;j<8;j++)
            {
                float a=j*Tau/8,b=(j+1)*Tau/8;
                V u=P(M.Sin(a),0,M.Cos(a)),v=P(M.Sin(b),0,M.Cos(b));
                Pole(u.x*1.328f,.375f,u.z*1.328f,.087f,2.366f,wood,8,Timber);
                if(j!=3 && j!=4)
                {
                    Bar(u*1.328f+Y*1.13f,v*1.328f+Y*1.13f,.101f,.081f,wood);
                    Bar(u*1.328f+Y*.69f,v*1.328f+Y*.69f,.091f,.114f,wood);
                }
                Bar(u*1.446f+Y*2.568f,v*1.446f+Y*2.568f,.14f,.15f,wood);
                V rim=u*1.941f+Y*2.713f;
                Tri(rim,v*1.941f+Y*2.713f,Y*3.954f,j%2==0?0x605D57:0x746659);
                Rod(rim,Y*3.954f,.067f,wood,6);
                Bar(rim,v*1.941f+Y*2.713f,.14f,.125f,wood);
            }
            Pole(0,3.92f,0,.159f,.356f,0x54402B,9,Metal,.037f);
            Shade(0,0,2.94f,2.697f,.61f);
        });
    }

    void MaplePark()
    {
        Atmosphere();
        Hills();
        Group("Promenade curbs and grass",()=>
        {
            foreach(int d in Sides)
            {
                Box(d*17.31f,.042f,40.7f,28.14f,.096f,59.4f,0xA8894A);
                Box(d*15.947f,.04f,-3.52f,22.15f,.099f,29.13f,0xB4904E);
                Box(d*3.256f,.097f,43.7f,.133f,.175f,59.6f,0xB19B85);
                for(int j=0;j<21;j++)
                    Box(d*5.032f,.078f,-14.45f+j*1.309f,.173f,.172f,1.29f,0xB19B85);
            }
        });
        Group("Maple avenue",()=>
        {
            foreach(int side in Sides)
            {
                for(int i=0;i<12;i++)
                {
                    float z=16.24f+i*4.22f;
                    Tree(side*4.853f,z,Rand(4.47f,6.43f),i%3==0?Red:Gold,false,-side*.577f);
                    if (i<6) Shrub(side*4.18f,.037f,z-1.27f,1.15f,i%2==0?Gold:Red);
                }
                for(int j=0;j<11;j++)
                    Tree(side*Rand(10,17),Rand(0,51),Rand(5.7f,8.15f),j%2==0?Gold:Red);
            }
        });
        Group("Overhanging autumn canopy",()=>
        {
            foreach (int d in Sides)
            {
                Tree(5.815f*d,7.568f,7.31f,d<0?Red:Gold,true,-.44f*d);
                Tree(6.41f*d,-2.079f,6.95f,d<0?Gold:Red,true,-.761f*d);
                Tree(5.46f*d,-10.414f,6.448f,Red);
                for(int j=0;j<7;j++)
                    Shrub(5.778f*d,.04f,-4.09f+2.31f*j,.697f,j%3==0?Red:Gold,j%2==0);
            }
            Tree(-5.971f,12.662f,6.23f,Red,true);
            Litter(170);
        },true);
        Group("Far hedges and sloped park lawns",()=>
        {
            // Low planting beyond the avenue keeps its vanishing point open.
            for(int i=-6;i<=6;i++)
            {
                float x=i*2.241f;
                Oval(x,.42f,62.16f+M.Cos(i*2),2.011f,Rand(.78f,1.47f),2,Pick(0xB36233,0xBD8748,0xA5582D),Leaf,7,4,.145f);
            }
            foreach(int d in Sides)
            {
                for(int i=0;i<12;i++)
                {
                    float z=-8.21f+4.736f*i;
                    Oval(d*12.49f,-.73f,z,5.74f,1.465f,3.97f,Pick(0x9A8C4C,0xA5954D,0xB38948),Leaf,9,4,.111f);
                    Oval(d*8.584f,.384f,z,1.56f,.866f,1.946f,Pick(0xD28528,0xB6682C,0x9C9632),Leaf,8,4,.165f);
                }
            }
        });
        Group("Park pavilion",()=>Gazebo(4.638f,12.479f),true);
        Group("Park lamps and benches",()=>
        {
            Bench(-4.023f,9.287f,36);
            StreetLamp(-3.363f,10.687f,1.033f);
            foreach(int d in Sides)
            {
                Bench(d*4.59f,3.56f,d*90);
                Bench(d*4.59f,-5.319f,d*90);
                StreetLamp(d*4.98f,-1.097f,.96f);
                for(int j=0;j<3;j++) StreetLamp(d*3.559f,20.32f+j*11,.87f);
            }
        },true);
    }

    void SchoolBlock(float x,float z,float yaw,int bays)
    {
        At(x,0,z,yaw,()=>
        {
            float width=2.62f*bays;
            Box(0,4.036f,2.21f,width,8.12f,4.37f,0xE99461,Stone);
            Box(0,8.22f,2.039f,width+.426f,.284f,5.243f,0xFFF1D5);
            Box(0,7.991f,-.294f,width+.219f,.154f,.339f,0xAE5937);
            for(int k=0;k<3;k++)
            {
                float y=k*2.63f;
                Box(0,y+.09f,-.537f,width,.217f,1.36f,0xDACFB4);
                for(int j=0;j<bays;j++)
                {
                    float cx=(j+.5f-bays*.5f)*2.62f;
                    Window(cx,y+1.465f,-.074f,2.104f,1.628f,0x345868,0x44839E,3,2);
                    Box(cx,y+2.399f,-.091f,2.266f,.147f,.245f,0xFFDBAE);
                    if (k==0)continue;
                    for (int n=-4;n<=4;n++) Box(cx+n*.274f,y+.55f,-1.109f,.036f,.72f,.036f,0xB2CFCA);
                }
                if (k>0)
                {
                    Box(0,y+.92f,-1.109f,width,.084f,.099f,0x3E6D77);
                    Box(0,y+.36f,-1.109f,width,.228f,.131f,0xBDDCDD);
                }
            }
            for(int j=0;j<=bays;j++) Box((j-bays*.5f)*2.62f,4.003f,-1.076f,.26f,8.09f,.316f,0xFFE2B7);
        });
    }

    void Campus()
    {
        Atmosphere();
        At(0,0,12.8f,0,SchoolBuildings,.768f);
        Schoolyard();
    }

    void SchoolBuildings()
    {
        Group("Classrooms and galleries",()=>
        {
            foreach(int d in Sides)
            {
                SchoolBlock(7.777f*d,21.8f,0,4);
                SchoolBlock(12.849f*d,12.634f,d*76,6);
                SchoolBlock(17.93f*d,-5.66f,d*90,7);
            }
            Box(0,-.143f,28,62,.246f,21,0x5C9A51);
        });
        Group("Clock tower and entrance",()=>
        {
            Box(0,4.66f,21.219f,5.057f,9.426f,4.117f,0xDF885A,Stone);
            foreach(int d in Sides)
                Box(d*2.243f,4.527f,19.051f,.378f,9.284f,.428f,0xFFF2CE);
            Box(0,9.342f,21.1f,5.56f,.286f,4.98f,0xFFF3D7);
            Box(0,9.068f,19.013f,5.19f,.181f,.283f,0xFFF2BE);
            Rod(P(0,7.51f,19.176f),P(0,7.51f,18.993f),1.116f,0xAD673D,32);
            Rod(P(0,7.51f,18.965f),P(0,7.51f,18.857f),1.005f,0xFFF4DB,32,Lamp);
            for(int j=0;j<12;j++)
            {
                V ray=P(M.Sin(Tau*j/12),M.Cos(Tau*j/12),0);
                V center=P(0,7.51f,18.792f);
                Rod(center+ray*.764f,center+ray*.923f,.035f,0x633D30,6);
            }
            Rod(P(0,7.51f,18.712f),P(.442f,7.847f,18.712f),.058f,0x4C3832,6);
            Rod(P(0,7.51f,18.712f),P(-.482f,7.964f,18.712f),.049f,0x4C3832,6);
            Window(0,4.345f,19.077f,3.06f,1.875f,0x36505A,0x528596,4,2);
            Window(0,1.55f,19.079f,3.58f,2.373f,0x3C5655,0x618F95,4,2);
            Box(0,2.922f,18.35f,4.489f,.248f,1.807f,0xFFE5BF);
            for(int i=0;i<3;i++)
                Box(0,.033f+i*.069f,17.448f+i*.372f,4.94f-i*.1f,.072f,1.15f,0xD7C4AD);
        });
    }

    void Schoolyard()
    {
        Group("Running lanes and flower beds",()=>
        {
            Box(0,.014f,12.628f,28,.028f,5.47f,0xC55D45);
            for(int k=0;k<15;k++) Box(0,.038f,15.767f+k*.727f,3.866f,.076f,.709f,0xD7C8A3);
            for(int i=-2;i<=2;i++) Box(0,.031f,12.62f+1.174f*i,27.97f,.005f,.046f,0xFCE6CE);
            foreach(int d in Sides)
            {
                Box(d*6.109f,.206f,16.251f,7.06f,.419f,1.222f,0xF3DFB7,Stone);
                Box(d*6.48f,.044f,21.772f,9.08f,.113f,11.4f,0x689F48);
                Box(d*1.927f,.092f,21.726f,.125f,.194f,11.53f,0xEDD1A1);
                for(int k=0;k<4;k++)
                {
                    float z=17.7f+2.246f*k;
                    Box(d*4.891f,.156f,z,.68f,.313f,.666f,0xB58864,Stone);
                    Shrub(d*4.891f,.287f,z,.829f,Green);
                    Shrub(d*2.74f,.102f,z,.717f,Green,k%2==1);
                }
                Box(d*6.093f,.093f,1.62f,2.565f,.192f,16.19f,0x50994B);
                Box(d*4.84f,.144f,1.62f,.128f,.286f,16.23f,0xEEE3C5);
                for(int i=0;i<7;i++)
                {
                    Shrub(d*(3.03f+.985f*i),.377f,16.251f,.682f,Green,true);
                    Shrub(5.694f*d,.109f,-4.9f+i*2.07f,.77f,Green,true);
                }
            }
        });
        Group("Camphor trees",()=>
        {
            foreach(int d in Sides)
            {
                Tree(d*5.84f,8.795f,7.238f,Green,true,-.21f*d);
                Tree(d*5.853f,-2.358f,6.618f,Green,true);
                Tree(d*7.799f,-10.494f,7.31f);
                Tree(d*9.98f,8.621f,8.1f,Green);
                Bench(d*4.303f,6.035f,d*90);
            }
        },true);
    }

    void Cabin(float x,float z,float yaw)
    {
        At(x,0,z,yaw,()=>
        {
            Box(0,1.61f,0,5.24f,3.28f,5.2f,0x8D5231,Timber);
            for(int k=0;k<13;k++)
                Rod(P(-2.821f,.131f+k*.244f,-2.606f),P(2.821f,.131f+k*.244f,-2.606f),
                    .128f,k%2==0?0x9D5937:0xA4673F,7,Timber);
            foreach(int d in Sides)
            {
                Box(2.483f*d,1.53f,-2.748f,.17f,3.187f,.22f,0x5D372D,Timber);
                Window(d*1.56f,1.786f,-2.73f,1.029f,1.248f,0x603A27,0xFFB542,2,2,true);
                Box(d*1.56f,1.16f,-2.947f,1.249f,.148f,.267f,0xE2F4FF,Snow);
                At(P(1.509f*d,4.032f,0),Q.Euler(0,0,-d*36.5f),()=>
                {
                    Box(0,0,0,3.97f,.343f,6.607f,0x52312B,Timber);
                    Box(0,.255f,0,4.073f,.314f,6.79f,0xF1FAFF,Snow);
                    for(int j=0;j<10;j++)
                        Oval(d*1.918f,.21f,j*.697f-3.06f,.237f,.214f,.476f,0xEAF6FF,Snow,7,4);
                });
            }
            Tri(P(-2.63f,3.06f,-2.637f),P(0,5.124f,-2.637f),P(2.63f,3.06f,-2.637f),0x7D4831,Timber);
            Tri(P(2.63f,3.06f,2.637f),P(0,5.124f,2.637f),P(-2.63f,3.06f,2.637f),0x7D4831,Timber);
            Window(0,3.849f,-2.693f,.922f,.886f,0x603A27,0xFFA432,2,2,true);
            Box(0,1.18f,-2.782f,1.12f,2.32f,.16f,0x583423,Timber);
            Box(0,.189f,-3.08f,1.615f,.374f,1.157f,0xCCA078);
            Box(1.29f,4.944f,.34f,.619f,2.048f,.756f,0x834D3B,Stone);
            Box(1.29f,5.972f,.34f,.877f,.179f,.984f,0xE8F6FF,Snow);
            Shade(0,-2.9f,3.8f,2,.64f);
        });
    }

    // Off-axis winter trees are bare; branches carry small caps of snow.
    void WinterBirch(float x,float z,float h)
    {
        V root=P(x,0,z),fork=root+Y*(h*.37f);
        Rod(root,fork,h*.017f,0xAB9181,8,Matte,h*.013f);
        Rod(fork,fork+P(.385f,h*.596f,.088f),h*.014f,0xC2A599,7,Matte,.019f);
        for(int j=0;j<10;j++)
        {
            float a=j*2.39996f;
            V dir=P(M.Sin(a),0,M.Cos(a));
            float e=j*.091f;
            V start=fork+P(.385f,h*.596f,.088f)*(e*.93f);
            V elbow=start+h*(dir*(.143f-.084f*e)+Y*.074f);
            V end=elbow+h*(dir*(.101f-.074f*e)+Y*(.178f-.075f*e));
            Rod(start,elbow,.047f,0x8D786B,6,Matte,.038f);
            Rod(start+Y*.037f,elbow+Y*.026f,.05f,0xF5FBFF,5,Snow,.041f);
            Rod(elbow,end,.041f,0x968475,6,Matte,.014f);
            for(int q=0;q<3;q++)
            {
                V branch=V.Lerp(elbow,end,.22f*q);
                Rod(branch,branch+h*(dir*(q==1?-.054f:.053f)+Y*.102f+Z*.02f),.025f,0xB9A294,5,Matte,.007f);
                Oval(branch.x,branch.y+.044f,branch.z,.167f,.093f,.116f,0xEFF6FF,Snow,6,3,.07f);
            }
        }
    }

    void Winter()
    {
        Atmosphere();
        MountainBelt();
        Group("Log cabins and chimneys",()=>
        {
            foreach(int d in Sides)
            {
                Cabin(6.31f*d,21.941f,18*d);
                Cabin(11.672f*d,3.78f,84*d);
                Cabin(12.47f*d,-6.03f,93*d);
            }
        });
        Group("Snow covered fence and drifts",()=>
        {
            foreach(int d in Sides)
            {
                for(int k=0;k<11;k++)
                {
                    float x=d*(1.61f+1.295f*k);
                    Box(x,.58f,11.048f,.145f,1.159f,.166f,0x7E563A,Timber);
                    Oval(x,1.165f,11.046f,.168f,.118f,.184f,0xEDF8FF,Snow,7,4);
                    Oval(x,.031f,11.18f,Rand(.393f,.984f),Rand(.178f,.31f),.755f,0xC5DDF6,Snow,8,4,.07f);
                }
                for(int j=0;j<2;j++)
                {
                    Box(8.04f*d,.425f+.443f*j,11.1f,13.19f,.17f,.142f,0x926848,Timber);
                    Box(8.04f*d,.531f+.443f*j,11.09f,13.177f,.094f,.165f,0xE5F4FF,Snow);
                }
                for(int k=0;k<12;k++)
                    Oval(d*Rand(5.4f,8.32f),-.037f,Rand(-9,12),Rand(.725f,2.117f),
                         Rand(.233f,.823f),Rand(.674f,1.68f),0xE4F4FF,Snow,10,5,.102f);
                Bench(4.29f*d,8.61f,37*d,true);
            }
            StreetLamp(-3.029f,11.524f,.99f);
        },true);
        Group("Snow laden firs",()=>
        {
            foreach(int d in Sides)
            {
                Pine(d*5.68f,9.799f,7.723f,true);
                Pine(d*5.783f,2.21f,6.341f,true);
                Pine(d*6.934f,-5.654f,7.139f,true);
                Pine(d*5.092f,27.032f,6.291f);
                WinterBirch(d*3.836f,d<0?14.059f:17.017f,d<0?7.021f:5.334f);
                for(int k=0;k<33;k++)
                    Pine(Rand(4.35f,27)*d,Rand(26,48),Rand(3.85f,8.3f));
            }
        },true);
        Group("Snow meadow",()=>
        {
            Oval(-2,-.07f,45,28,1.356f,12.35f,0xDAF1FC,Snow,27,7,.11f);
            foreach(int d in Sides)
            {
                for(int j=0;j<10;j++)
                    Pine((3.13f+j*1.31f)*d,35.91f+Rand(-4.5f,4.5f),Rand(2.73f,5.11f));
                Oval(d*17.2f,.068f,32,16,1.547f,17.9f,0xF1F9FF,Snow,21,9,.087f);
                Oval(d*11.204f,.046f,19.1f,8.39f,.576f,7.104f,0xE4F3FF,Snow,17,8,.085f);
                for(int j=0;j<12;j++)
                    Oval(d*Rand(2,13),.052f,Rand(14,34),Rand(.73f,1.953f),Rand(.28f,.738f),1.699f,0xEFF9FF,Snow,8,4,.085f);
            }
        });
    }
}
