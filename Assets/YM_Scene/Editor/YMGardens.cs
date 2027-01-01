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
                Pole(u.x*1.328f,.375f,u.z*1.328f,.092f,2.366f,wood,8,Timber);
                Pole(u.x*1.328f,.469f,u.z*1.328f,.141f,.262f,0xC7975E,8,Metal,.123f);
                Pole(u.x*1.328f,2.297f,u.z*1.328f,.12f,.209f,0xD39754,8,Timber,.204f);
                Bar(u*1.328f+Y*2.035f,(u*.789f+v*.54f)+Y*2.545f,.096f,.113f,wood,Timber);
                Bar(v*1.328f+Y*2.035f,(v*.789f+u*.54f)+Y*2.545f,.096f,.113f,wood,Timber);
                if(j!=3 && j!=4)
                {
                    Bar(u*1.328f+Y*1.13f,v*1.328f+Y*1.13f,.101f,.081f,wood);
                    Bar(u*1.328f+Y*.69f,v*1.328f+Y*.69f,.091f,.114f,wood);
                    Bar(u*1.33f+Y*.729f,v*1.33f+Y*.729f,.327f,.085f,0xAC6D3B,Timber);
                    for(int k=1;k<5;k++)
                    {
                        V rail=V.Lerp(u,v,k*.2f)*1.328f;
                        Pole(rail.x,.722f,rail.z,.028f,.411f,0xB78043,6,Timber);
                    }
                }
                Bar(u*1.446f+Y*2.568f,v*1.446f+Y*2.568f,.14f,.15f,wood);
                V rim=u*1.941f+Y*2.713f;
                V Point(V beam,float t)=>beam*(1.941f*(1-t))+Y*(2.713f+1.241f*M.Pow(t,1.37f));
                for(int k=0;k<5;k++)
                {
                    float t=k*.2f,f=t+.2f;
                    int hue=k%2==0?0x416561:0x517872;
                    if(k==4) Tri(Point(u,t),Y*3.954f,Point(v,t),hue);
                    else Face(Point(u,t),Point(u,f),Point(v,f),Point(v,t),hue);
                    Rod(Point(u,t),Point(u,f),.051f,0x9C6533,6);
                    Bar(Point(u,t)+Y*.016f,Point(v,t)+Y*.016f,.063f,.038f,0x31534C);
                }
                Rod(rim-Y*.052f,v*1.941f+Y*2.661f,.038f,0xCE9041,7,Metal);
                Bar(rim,v*1.941f+Y*2.713f,.14f,.125f,wood);
            }
            Pole(0,3.92f,0,.159f,.356f,0x54402B,9,Metal,.037f);
            Oval(0,4.271f,0,.099f,.123f,.099f,0xE7AA54,Metal,9,5);
            foreach (int d in Sides)
                Chamfer(0,.09f+.078f*(d+1),-1.735f+.195f*d,1.44f,.173f,.473f,.044f,0xC19672,Stone);
            Shade(0,0,2.94f,2.697f,.61f);
        });
    }

    void ParkFountain()
    {
        At(0,0,42.1f,0,()=>
        {
            const int pale=0xDEC99F, stone=0x9B8069, water=0x419FA5;
            Pole(0,-.063f,0,3.19f,.192f,stone,24,Stone,3.086f);
            Pole(0,.107f,0,2.814f,.489f,0xB49269,24,Stone,2.96f);
            Pole(0,.582f,0,3.043f,.139f,pale,24);
            Pole(0,.713f,0,2.758f,.023f,water,24,Glass);
            Pole(0,.724f,0,.525f,1.899f,0x857463,12,Stone,.218f);
            for (int j=0;j<2;j++)
            {
                float y=1.281f+.867f*j,r=1.391f-.545f*j;
                Pole(0,y,0,r*.371f,.375f,0xA58A60,18,Stone,r);
                Pole(0,y+.368f,0,r*1.024f,.111f,pale,18);
                Pole(0,y+.479f,0,r*.93f,.024f,water,18,Glass);
                for(int k=0;k<12;k++)
                {
                    float a=k*Tau/12;
                    V dir=P(M.Cos(a),0,M.Sin(a));
                    V Lip(float t)=>dir*(r*(.89f+.337f*t))+Y*(y+.498f+.107f*t-(1.164f-j*.199f)*t*t);
                    for(int u=0;u<3;u++)
                        Rod(Lip(u/3f),Lip((u+1)/3f),.037f,0xC1E9E6,5,Glass,.03f);
                }
            }
            Pole(0,2.575f,0,.257f,.364f,0x916C44,10,Metal,.115f);
            Oval(0,2.987f,0,.221f,.217f,.221f,0xE8B55C,Metal);
        });
    }

    void AvenueDetails()
    {
        foreach(int s in Sides)
        {
            for (int j=0;j<18;j++)
            {
                float z=14.64f+j*1.32f;
                Box(3.553f*s,.115f,z,.513f,.126f,1.277f,j%2==0?0xDCB589:0xD4B187,Stone);
                Box(3.226f*s,.182f,z,.162f,.038f,1.279f,0xECD2A1);
            }
            // Dry leaves gather at the curbs, outside the playable lines.
            for(int k=0;k<46;k++)
            {
                float z=7.99f+23.43f*(.5f+.5f*M.Sin(k*2.38f+s));
                float x=s*(2.765f+.37f*M.Cos(k*.74f+2.15f*s));
                int color=k%2==0?0xDA622E:0xF1A82F;
                At(x,.012f,z,k*112.8f,()=>
                {
                    float radius=.087f+.04f*M.Sin(3.747f*k);
                    for(int q=-2;q<=2;q++)
                    {
                        float a=q*.654f;
                        V far=P(M.Sin(a),.238f,M.Cos(a))*radius*(1-.117f*M.Abs(q));
                        V l=P(M.Sin(a-.427f),0,M.Cos(a-.427f))*radius*.56f;
                        V r=P(M.Sin(a+.427f),0,M.Cos(a+.427f))*radius*.56f;
                        Tri(V.zero,l,far,color,Leaf);
                        Tri(V.zero,far,r,Tone(color,.86f),Leaf);
                    }
                });
            }
        }
        ParkFountain();
    }

    void MaplePark()
    {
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
            AvenueDetails();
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
        At(0,0,12.8f,0,SchoolBuildings,.768f);
        Schoolyard();
    }

    // The two cloth tails hang forward of the wall. Give them a shallow
    // crease so the edge still reads from the side of the running track.
    void CampusBanner(float x,float y,float z,int fabric)
    {
        const int cream=0xFFF6D8;
        Rod(P(x-.668f,y,z),P(x+.668f,y,z),.062f,0x7F593A,8,Timber);
        foreach(int d in Sides)
        {
            Rod(P(x+.527f*d,y,z),P(x+.527f*d,y,z+.527f),.053f,0x4C6470,6,Metal);
            Oval(x+.669f*d,y,z,.079f,.078f,.078f,0xDB9D3A,Metal,8,4);
            Face(P(x,y-.052f,z-.026f),P(x+.536f*d,y-.052f,z),
                P(x+.536f*d,y-2.514f,z-.068f),P(x,y-2.191f,z-.126f),
                d<0?fabric:Tone(fabric,.897f),Matte,1,.92f);
            Box(x+.473f*d,y-1.201f,z-.082f,.036f,2.341f,.03f,cream);
            Bar(P(x,y-2.076f,z-.145f),P(x+.473f*d,y-2.373f,z-.094f),.044f,.057f,cream);
        }
        Box(x,y-.269f,z-.046f,.998f,.062f,.024f,cream);
        ShuttleMark(x,y-1.133f,z-.167f,.825f,-24,cream,0xFFC14E);
        for(int k=0;k<3;k++) Box(x,y-1.728f-.084f*k,z-.152f,.516f-.125f*k,.038f,.038f,0xFFE9A6);
    }

    void SchoolFront()
    {
        foreach(int d in Sides)
        {
            CampusBanner(3.861f*d,7.864f,20.316f,d<0?0x137E89:0xC44A39);
            Chamfer(d*1.755f,1.412f,17.898f,.204f,2.769f,.215f,.027f,0x2E666D,Metal);
            Box(d*.247f,1.335f,18.923f,.054f,.685f,.11f,0xE0AE5D,Metal);
            Box(d*1.196f,1.115f,18.925f,1.024f,.237f,.073f,0x418792,Metal);
            Box(d*1.755f,.552f,17.898f,.321f,.51f,.304f,0xEDD4A8,Stone);
            Bar(P(d*1.76f,2.285f,17.91f),P(d*1.76f,2.844f,18.422f),.092f,.092f,0x2E666D,Metal);
            // Chalk wall board with a projecting rain cap.
            Box(3.799f*d,1.49f,17.482f,2.027f,1.412f,.182f,0x895D3E,Timber);
            Box(3.799f*d,1.491f,17.369f,1.847f,1.219f,.102f,0x24726E);
            for(int k=-1;k<=1;k++)
            {
                float sheet=3.799f*d+k*.545f;
                Box(sheet,1.543f,17.307f,.438f,.76f,.036f,k%2==0?0xFFEFCA:0xFFD397);
                Box(sheet,1.756f,17.279f,.316f,.114f,.021f,k%2==0?0x2A91A1:0xD97845);
                for(int row=0;row<3;row++)
                    Box(sheet,1.532f-row*.1f,17.282f,.266f-.047f*row,.023f,.018f,0x79665B);
                Box(3.799f*d+k*.835f,.437f,17.502f,.122f,.899f,.139f,0x78543A,Timber);
            }
            Chamfer(3.799f*d,2.22f,17.483f,2.24f,.183f,.424f,.036f,0x4C796F,Metal);
        }
        Box(0,2.89f,17.407f,4.528f,.182f,.13f,0x23626E,Metal);
        for(int k=-4;k<=4;k++)
            Box(k*.474f,3.046f,18.38f,.061f,.107f,1.817f,0x4A8590,Metal);
        Rod(P(0,7.51f,18.76f),P(0,7.51f,18.654f),.098f,0xC85B35,10);
        Hoop(P(0,7.51f,18.86f),1.019f,.052f,0xE1A347,Metal,32);
        // A shallow green roof breaks the rectangular outline around the clock.
        Box(0,9.554f,21.12f,5.23f,.168f,4.562f,0x23656B,Metal);
        for(int j=0;j<4;j++)
            Box(0,9.683f+j*.134f,21.12f,4.936f-.517f*j,.151f,4.32f-.41f*j,0x508783,Metal);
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
            SchoolFront();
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
            for(int i=0;i<4;i++)
            {
                float cx=-3.634f+i*.426f,z=10.864f+1.174f*i;
                Box(cx,.034f,z,.124f,.007f,1.113f,0xFDECCE);
                Tri(P(cx+.406f,.036f,z+.215f),P(cx+.777f,.036f,z),P(cx+.406f,.036f,z-.215f),0xFFD667);
            }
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

    void LodgeEntry()
    {
        const int trim=0xF3CF95, sprucetone=0x205C5B;
        // Uprights and a recessed red plank door with a wreath.
        Chamfer(0,1.369f,-2.896f,1.034f,1.959f,.113f,.035f,0x9B4034,Timber);
        for(int k=-2;k<=2;k++)
            Box(.197f*k,1.311f,-2.954f,.024f,1.82f,.019f,0x703227,Timber);
        foreach(int d in Sides)
        {
            Box(.617f*d,1.289f,-2.869f,.144f,2.28f,.228f,trim,Timber);
            foreach(int side in Sides)
            {
                float x=1.56f*d+.733f*side;
                Box(x,1.79f,-2.821f,.342f,1.378f,.128f,sprucetone,Timber);
                for(int k=0;k<4;k++)
                    Box(x,1.264f+.337f*k,-2.892f,.324f,.078f,.056f,0x4C8880);
            }
            Rod(P(d*2.83f,3.134f,-3.372f),P(0,5.266f,-3.372f),.084f,trim,8,Timber);
            for(int j=1;j<=9;j++)
            {
                float x=j*.302f,y=5.225f-x*.746f;
                float drip=.063f+.19f*(.5f+.5f*M.Sin(2.64f*j+d));
                Pole(x*d,y-drip-.078f,-3.277f,.006f,drip+.12f,0xBFDFF3,6,Snow,.053f);
            }
            Box(1.56f*d,2.468f,-2.816f,1.265f,.101f,.208f,trim,Timber);
            Oval(1.56f*d,2.521f,-2.853f,.721f,.079f,.133f,0xF6FCFF,Snow,8,4);
        }
        Chamfer(0,2.426f,-2.998f,1.735f,.168f,.731f,.045f,sprucetone,Timber);
        Oval(0,2.537f,-3.018f,.876f,.129f,.426f,0xFCFDFF,Snow,12,5);
        BandedRing(P(0,1.713f,-3.025f),.254f,.079f,0x2B7252,0x559347,Leaf);
        foreach(int d in Sides)
            Oval(.066f*d,1.479f,-3.108f,.096f,.054f,.045f,0xEB3F29,Matte,7,4);
        Oval(.39f,1.174f,-3.011f,.074f,.077f,.094f,0xEFAA52,Metal,8,4);
        Chamfer(0,.1f,-3.858f,1.937f,.197f,.49f,.059f,0x956442,Timber);
        Box(0,.198f,-4.016f,1.937f,.033f,.177f,0xE6F3FF,Snow);
        foreach (int d in Sides)
            for(int j=0;j<3;j++)
                Oval(d*(.92f+j*.48f),.107f,-3.257f+j*.157f,.664f,.33f+.055f*j,.459f,0xDAEBFF,Snow,8,5);
    }

    void Snowman()
    {
        // Keep the warm hat and scarf just inside the fence and well clear of
        // the playing area. A small footprint ties the figure to the drift.
        At(2.899f,0,10.227f,21,()=>
        {
            const int white=0xEDF7FF, red=0xD84230, coal=0x362D39;
            Oval(0,.105f,0,.664f,.148f,.498f,white,Snow,12,5);
            Oval(0,.507f,0,.497f,.526f,.464f,white,Snow,14,8);
            Oval(0,1.217f,0,.368f,.37f,.368f,0xFBFDFF,Snow,16,9);
            for(int j=0;j<3;j++)
            {
                float y=j*.182f+.343f;
                Oval(0,y,-.452f+.88f*(y-.50f)*(y-.5f),.043f,.045f,.041f,coal,Matte,7,5);
            }
            Oval(0,.963f,0,.397f,.121f,.366f,red,Matte,14,5);
            At(P(.231f,.795f,-.367f),Q.Euler(-12,0,17),()=>
            {
                Chamfer(0,0,0,.174f,.495f,.085f,.032f,red);
                Box(0,-.156f,-.003f,.179f,.048f,.088f,0xFFCF6D);
            });
            foreach(int d in Sides)
            {
                V a=P(.365f*d,.644f,0),b=P(.672f*d,.889f,0);
                Rod(a,b,.039f,0x825038,7,Timber,.027f);
                Rod(V.Lerp(a,b,.73f),b-X*d*.076f+Y*.092f,.026f,0x80563A,6,Timber,.014f);
                Oval(.128f*d,1.257f,-.342f,.04f,.049f,.036f,coal,Matte,8,4);
                Oval(.184f*d,1.164f,-.309f,.055f,.032f,.029f,0xF29B87,Matte,7,4);
            }
            Rod(P(0,1.19f,-.338f),P(-.076f,1.166f,-.561f),.067f,0xFF7828,8,Matte,.006f);
            for(int j=-2;j<=2;j++)
                Oval(j*.041f,1.085f+.008f*j*j,-.345f+.004f*j*j,.014f,.016f,.014f,coal,Matte,5,3);
            At(P(0,1.463f,0),Q.Euler(0,0,-11),()=>
            {
                Oval(0,.099f,0,.304f,.28f,.309f,red,Matte,14,7);
                Pole(0,-.041f,0,.366f,.122f,0xA6232E,16,Matte,.328f);
                Pole(0,.025f,0,.355f,.023f,0xFFD57E,16);
                Oval(.02f,.396f,0,.102f,.101f,.104f,0xFFCC74,Matte,9,5);
            });
            Shade(0,0,.99f,.717f,.661f);
        });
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
            LodgeEntry();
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
            V elbow=start+h*(dir*(.146f-.086f*e)+Y*.074f);
            V end=elbow+h*(dir*(.101f-.074f*e)+Y*(.178f-.075f*e));
            Rod(start,elbow,.047f,0x8D786B,6,Matte,.038f);
            Rod(start+Y*.037f,elbow+Y*.026f,.05f,0xF5FBFF,5,Snow,.041f);
            Rod(elbow,end,.041f,0x968475,6,Matte,.014f);
            for(int q=0;q<3;q++)
            {
                V branch=V.Lerp(elbow,end,.228f*q);
                float spread=.053f+.017f*M.Sin(j*1.958f+q);
                Rod(branch,branch+h*(dir*(q==1?-spread:spread)+Y*(.084f+.011f*q)+Z*.02f),.028f,0xA88A74,5,Matte,.008f);
                // A narrow mantle follows the limb. No floating balls of snow.
                V along=end-elbow;
                At(branch+along*.094f+Y*.029f,Q.FromToRotation(X,along),()=>
                    Oval(0,0,0,along.magnitude*.143f,.047f,.054f,0xEFF6FF,Snow,6,3,.07f));
            }
        }
    }

    void Winter()
    {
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
                    Chamfer(x,.58f,11.048f,.145f,1.159f,.166f,.024f,0x7E563A,Timber);
                    Box(x,1.072f,11.048f,.182f,.082f,.191f,0x55515B,Metal);
                    foreach(int m in new[]{0,1})
                        Rod(P(x,.425f+.443f*m,10.954f),P(x,.425f+.443f*m,10.933f),.027f,0xECC289,6,Metal);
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
            Snowman();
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
