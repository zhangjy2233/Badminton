using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    void Bleachers(float x,float z,float width,int rows,int plank,bool cushions=false)
    {
        for (int j=0;j<rows;j++)
        {
            float y=.34f*(j+1);
            float depth=z+j*.59f;
            Box(x,y*.5f-.058f,depth,width,y-.04f,.584f,Tone(plank,.78f),Timber);
            Box(x,y-.016f,depth-.021f,width+.045f,.127f,.648f,Tone(plank,1+.037f*j),cushions?Matte:Timber);
            Box(x,y-.046f,depth-.352f,width,.035f,.038f,cushions?0xE99A4E:0xFFC16B);
            if (cushions)
            {
                for(int k=-3;k<=3;k++)
                    Box(x+k*width/7f,y+.05f,depth,width/7f-.022f,.13f,.58f,plank);
            }
        }
        Shade(x,z-.2f,width*.74f,1.24f,.51f);
    }

    void Pennants(float x,float y,float z,float width)
    {
        Cable(P(x-width/2,y,z),P(x+width/2,y,z),.235f,.022f,0xA77B46);
        int[] colors={0x52933E,0xE84B32,0xFFAA31,0x438BD0,0x48AB84};
        for (int j=0;j<5;j++)
        {
            float u=(j+.5f)/5, xx=x+(u-.5f)*width, top=y-.235f*4*u*(1-u);
            const float hw=.218f;
            Box(xx,top-.233f,z,.443f,.477f,.044f,colors[j]);
            Tri(P(xx-hw,top-.465f,z-.021f),P(xx+hw,top-.465f,z-.021f),P(xx,top-.635f,z-.031f),colors[j]);
            foreach(int d in Sides)
            {
                Rod(P(xx+d*hw,top,z-.025f),P(xx+d*hw,top-.46f,z-.025f),.012f,0xFFE5A5,5);
                Rod(P(xx+d*hw,top-.46f,z-.025f),P(xx,top-.636f,z-.031f),.013f,0xFFEFCA,5);
            }
            Box(xx,top-.022f,z-.026f,.44f,.024f,.024f,0xFDEBBE);
        }
    }

    void BeyondGym()
    {
        Atmosphere();
        Group("Outside the gym windows",()=>
        {
            foreach(int d in Sides)
            {
                SchoolBlock(d*7,31.54f,0,5);
                for(int j=0;j<7;j++)
                    Tree(d*(2.24f+j*3.169f),Rand(18.46f,27.13f),Rand(4.97f,7.4f),Green);
                for(int k=0;k<10;k++)
                    Tree(d*15.642f,k*4.617f-20.08f,Rand(7.58f,10.335f),Green);
            }
            Box(0,-.21f,0,62,.28f,65,0x729A53);
        });
    }

    void GymWindow(float x)
    {
        const int steel=0x537085;
        foreach(int d in Sides)
        {
            Box(x+2.731f*d,5.24f,0,.127f,2.427f,.126f,steel);
            Box(x,5.24f+d*1.183f,0,5.52f,.113f,.14f,steel);
        }
        for(int j=1;j<7;j++)
            Box(x-2.707f+j*.7734f,5.24f,-.033f,.051f,2.39f,.091f,steel,Metal);
        foreach (int d in Sides)
            Box(x,5.24f+d*.392f,-.04f,5.419f,.059f,.104f,steel,Metal);
    }

    void GymWall(int bays)
    {
        float width=bays*5.72f;
        Box(0,2.04f,.116f,width,4.07f,.24f,0xF4D097);
        Box(0,1.18f,-.065f,width,2.36f,.16f,0x35735B);
        Box(0,2.36f,-.173f,width,.139f,.18f,0x599779);
        Box(0,.1f,-.18f,width,.2f,.22f,0x754626);
        for(float x=-width*.5f;x<width*.5f;x+=.22f)
            Box(x,1.21f,-.155f,.021f,2.14f,.03f,0x275740);
        Box(0,8.78f,.1f,width,4.79f,.27f,0xF8D8AA);
        for(int j=0;j<bays;j++)
        {
            float xx=(j+.5f-bays*.5f)*5.72f;
            GymWindow(xx);
            Box(xx,3.99f,-.1f,5.5f,.085f,.32f,0xD6AA70);
            Pennants(xx,3.65f,-.29f,5.32f);
        }
        for(int j=0;j<=bays;j++)
        {
            float xx=(j-bays*.5f)*5.72f;
            Box(xx,4.16f,-.04f,.38f,8.32f,.47f,0xEFCA94);
            Box(xx,1.17f,-.24f,.43f,2.34f,.22f,0x3D8064);
            Box(xx,6.92f,-.14f,.54f,.16f,.66f,0xA98969);
        }
        Box(0,6.94f,-.16f,width+.1f,.2f,.28f,0xDDB181);
    }

    void SchoolGym()
    {
        BeyondGym();
        Group("Gym walls and pennants",()=>
        {
            At(0,0,12.9f,0,()=>GymWall(3));
            At(0,0,-22.1f,180,()=>GymWall(3));
            foreach(int d in Sides)
                At(8.57f*d,0,-4.59f,90*d,()=>GymWall(7));
        });
        Group("Steel roof trusses",()=>
        {
            const int steel=0xBCA78D;
            Box(0,11.16f,-4.59f,18,.32f,36,0x967F6E);
            for(int j=0;j<9;j++)
            {
                float z=12.11f-j*4.12f, lift=j<2?0:2.88f;
                if(j<2) for(int k=-2;k<=2;k++)
                    Box(k*3.54f,9.036f,z,.074f,4.14f,.083f,steel);
                Box(0,7.11f+lift,z,17.35f,.154f,.18f,steel);
                for(int k=-6;k<6;k++)
                {
                    float x=k*1.413f;
                    Bar(P(x,7.17f+lift,z),P(x+.706f,8.18f+lift,z),.089f,.083f,steel);
                    Bar(P(x+.706f,8.18f+lift,z),P(x+1.413f,7.17f+lift,z),.089f,.083f,steel);
                }
                for(int k=-2;k<=2;k++)
                {
                    float x=k*3.54f;
                    Box(x,7.04f+lift,z,.92f,.207f,.67f,0x77838B,Metal);
                    Box(x,6.94f+lift,z-.047f,.747f,.136f,.56f,0xFFF9D6,Lamp);
                }
            }
            for(int j=-3;j<=3;j++) Box(j*2.79f,10.55f,-2,.137f,.26f,32,steel);
        });
        Group("Timber grandstand and stair aisles",()=>
        {
            Bleachers(0,9.18f,5.25f,4,0xC77C36);
            foreach(int d in Sides)
            {
                Bleachers(5.96f*d,9.18f,4.7f,4,0xBD7130);
                for(int j=0;j<8;j++)
                    Box(3.112f*d,(j+1)*.085f,9.08f+j*.297f,.92f,(j+1)*.17f,.295f,0x9B9290);
                At(7.08f*d,0,.8f,90*d,()=>Bleachers(0,0,14.3f,2,0xBE7E3D));
            }
            Bleachers(0,-20.26f,11,3,0xBA7831);
        },true);
        Group("Courtside benches and equipment",()=>
        {
            foreach(int d in Sides)
            {
                Bench(d*5.07f,8.11f,-d*5);
                Bench(d*6.05f,2.68f,d*90);
                Bench(d*6.05f,-3.17f,d*90);
                Box(d*6.1f,.39f,5.66f,.83f,.77f,1.63f,0x335C70);
                for(int i=0;i<5;i++)
                    Oval(6.1f*d+Rand(-.22f,.25f),.79f,5.06f+i*.28f,.168f,.167f,.168f,0xF7B64C,Matte,9,5);
                Shade(6*d,5.55f,.84f,1.4f);
            }
        },true);
    }

    void LionMask(float x, float z, int d)
    {
        At(x,0,z,d*14,()=>
        {
            const int cream=0xFFF2C8,red=0xDE3429,black=0x301824,gold=0xFFBA32;
            int fur=d<0?0xEF482A:0xFFAD18;
            Box(0,.35f,.1f,1.28f,.7f,1.04f,0x8F3021,Timber);
            Box(0,.66f,.1f,1.4f,.123f,1.16f,0xF7BE50,Metal);
            Box(0,.13f,.1f,1.4f,.114f,1.15f,0xF7AE3B,Metal);
            for(int j=-2;j<=2;j++)
                Pole(j*.149f,.72f,-.46f,.057f,.52f,0xF2CA87,7,Matte,.099f);
            Oval(0,1.84f,0,.84f,.84f,.7f,fur,Matte,16,10);
            Oval(0,1.39f,-.476f,.79f,.401f,.4f,red,Matte,14,8);
            Oval(0,1.42f,-.58f,.69f,.302f,.37f,black);
            Oval(0,1.26f,-.791f,.43f,.15f,.162f,0xF0646D);
            for(int j=-3;j<=3;j++)
                Box(j*.14f,1.578f-.011f*j*j,-.894f,.123f,.163f,.087f,cream);
            foreach(int side in Sides)
            {
                Oval(side*.79f,2.4f,0,.34f,.42f,.226f,cream);
                Oval(side*.807f,2.42f,-.11f,.251f,.29f,.17f,red);
                Oval(side*.39f,2.12f,-.557f,.404f,.443f,.223f,cream);
                Oval(side*.39f,2.12f,-.76f,.29f,.302f,.1f,0x225548);
                Oval(side*.39f,2.12f,-.838f,.218f,.235f,.079f,black);
                Oval(side*.395f-.057f,2.186f,-.907f,.07f,.071f,.032f,0xFFFFFF,Lamp);
                for(int k=0;k<9;k++)
                {
                    float a=k*.41f-.25f;
                    Oval(side*(.395f+.345f*M.Cos(a)),2.11f+.43f*M.Sin(a),-.666f,.123f,.13f,.126f,
                        k%3==0?gold:cream,Matte,7,4,.11f);
                }
                Oval(side*.326f,1.723f,-.71f,.442f,.153f,.244f,cream);
                Oval(side*.696f,1.801f,-.397f,.208f,.215f,.137f,0x26AC94);
                Oval(side*.721f,1.794f,-.503f,.153f,.166f,.073f,gold);
            }
            Oval(0,1.90f,-.832f,.219f,.194f,.17f,red);
            Oval(0,2.43f,-.55f,.172f,.208f,.123f,0x1AB18C);
            Rod(P(0,2.55f,0),P(0,2.996f,-.123f),.182f,gold,9,Metal,.022f);
            Shade(0,.03f,1.48f,.97f,.62f);
        });
    }

    void LionHall()
    {
        Group("Carved pillars and pavilion shell",()=>
        {
            Box(0,6.39f,12.62f,17.42f,12.86f,.35f,0xB79372,Stone);
            Box(0,6.38f,-24.4f,17.42f,12.86f,.38f,0xA77D61,Stone);
            foreach (int d in Sides)
            {
                Box(d*8.56f,6.38f,-5.86f,.33f,12.77f,37.26f,0xAB8B75,Stone);
                Box(d*8.36f,.55f,-5.86f,.24f,1.1f,37.26f,0x6C4A39,Timber);
                Box(d*8.31f,3.28f,-5.86f,.31f,.19f,37.26f,0x397850);
                for(int j=0;j<7;j++)
                {
                    float z=11.81f-j*5.8f;
                    Pole(d*7.74f,0,z,.23f,10.97f,0xB63F22,14);
                    Pole(d*7.74f,0,z,.39f,.43f,0x595362,10);
                    Pole(d*7.74f,.39f,z,.284f,.19f,0xFFB03B,12,Metal);
                    Box(d*7.24f,6.693f,z,1.42f,.152f,.18f,0x863721,Timber);
                    Bar(P(d*7.69f,6.157f,z),P(d*7.066f,6.69f,z),.113f,.114f,0x9B4C22,Timber);
                    Pole(d*7.74f,6.482f,z,.27f,.092f,0xFFC44E,12,Metal);
                    Lantern(6.88f*d,5.86f,z,.46f);
                }
                Pole(d*2.64f,0,11.48f,.265f,8.46f,0xBC4128,16);
                Pole(d*2.64f,0,11.48f,.371f,.48f,0x614D42,12);
                Pole(d*2.64f,.45f,11.48f,.306f,.101f,0xFFBE51,14,Metal);
            }
        });
        Group("Timber roof and lantern trusses",()=>
        {
            Box(0,12.69f,-5.8f,18,.51f,38,0x522726);
            foreach(int d in Sides)
                At(P(d*4.26f,11.7f,-5.8f),Q.Euler(0,0,-d*15.6f),()=>
                    Box(0,0,0,9.04f,.242f,38,0xA8572B,Timber));
            for(int j=0;j<12;j++)
            {
                float z=11.4f-3.17f*j, lift=j==0?0:3.56f;
                if(j==0) foreach(int d in Sides)
                    Box(d*2.66f,9.62f,z,.286f,4.63f,.301f,0x6E331E,Timber);
                foreach(int d in Sides)
                    Bar(P(0,9.1f+lift,z),P(d*8.51f,6.77f+lift,z),.17f,.228f,0x5B2C25,Timber);
                if(j%2!=0)continue;
                Box(0,6.63f+lift,z,17,.35f,.4f,0x7B341D,Timber);
                Box(0,6.43f+lift,z-.123f,17,.061f,.22f,0xD7903A,Metal);
                for(int k=-2;k<=2;k++)
                {
                    float rise=2.44f-.582f*M.Abs(k);
                    Box(k*2.13f,6.68f+lift+rise*.5f,z,.188f,rise,.221f,0x6E331E,Timber);
                    if (k!=0) Bar(P(k*2.13f,6.757f+lift,z),P(k*1.254f,9.09f+lift-.344f*M.Abs(k),z),.167f,.131f,0x864224,Timber);
                }
            }
        });
        Group("Quatrefoil coloured glass",()=>
        {
            for (int j=-2;j<=2;j++)
            {
                float x=j*2.41f, y=j==0?5.1f:4.83f,h=j==0?2.94f:2.42f;
                Window(x,y,12.265f,2.3f,h,0x683E2C,0x86D7E1,5,5);
                foreach(int d in Sides)
                {
                    Box(x+1.025f*d,y,12.128f,.076f,h-.12f,.062f,0xFEB83A,Lamp);
                    Box(x,y+(h*.5f-.17f)*d,12.128f,2.08f,.076f,.062f,0xFFD05A,Lamp);
                }
                for(int k=0;k<4;k++)
                {
                    float a=k*M.PI*.5f;
                    float fx=x+.284f*M.Sin(a),fy=y+.287f*M.Cos(a);
                    Oval(fx,fy,12.088f,.318f,.32f,.094f,0xD72C25);
                    Hoop(P(fx,fy,12.068f),.319f,.04f,0x8A3E20,Matte,10);
                }
                Hoop(P(x,y,12.047f),.79f,.042f,0xE39721,Lamp,12);
                Oval(x,y,11.946f,.212f,.214f,.081f,0xFFBE32,Lamp);
            }
            Box(0,3.344f,12.082f,17.1f,.37f,.72f,0x33794D);
            for(int k=-38;k<=38;k++)
                Rod(P(k*.219f,3.584f,12.36f),P(k*.219f,3.318f,11.61f),.099f,0x4A8955,7);
        });
        Group("Red steps and ceremonial drums",()=>
        {
            Bleachers(0,9.33f,4.57f,4,0xBF3026,true);
            foreach(int d in Sides)
            {
                float x=3.28f*d;
                Pole(x,.05f,9.67f,.385f,.48f,0x532F23,12);
                Oval(x,.884f,9.67f,.51f,.66f,.518f,0xA22C22);
                Pole(x,1.302f,9.67f,.465f,.138f,0xFFD493,20);
                Pole(x,.417f,9.67f,.453f,.092f,0xE59324,20,Metal);
                for(int k=0;k<18;k++)
                    Oval(x+.459f*M.Cos(Tau*k/18),1.311f,9.67f+.46f*M.Sin(Tau*k/18),.038f,.039f,.038f,0xFFBD5B,Lamp,5,3);
                Rod(P(x-.38f,1.45f,9.53f),P(x+.35f,1.558f,9.91f),.034f,0x783A26);
            }
        },true);
        Group("Southern lion left",()=>LionMask(-4.64f,10.4f,-1),true);
        Group("Southern lion right",()=>LionMask(4.64f,10.4f,1),true);
    }

    // One moulded shell for the seat pan and back. Neighbouring seats share
    // a bench support, keeping the entire grandstand within 16-bit indices.
    void Seat(float x,float y,float z,float width,int color)
    {
        V L(float h,float depth)=>P(x-width*.5f,y+h,z+depth);
        V w=X*width;
        V a=L(.172f,-.286f),b=L(.299f,-.286f),c=L(.312f,.042f);
        V d=L(.594f,.084f),e=L(.648f,.137f),f=L(.598f,.201f),g=L(.172f,.184f);
        void Edge(V lo,V hi,int tint)=>Face(lo,hi,hi+w,lo+w,tint);
        int rim=Tone(color,1.18f),shade=Tone(color,.79f);
        Edge(a,b,color); Edge(b,c,color); Edge(c,d,color);
        Edge(d,e,rim); Edge(e,f,rim); Edge(f,g,shade); Edge(g,a,shade);
        Face(a,g,c,b,shade); Face(g,f,d,c,shade); Tri(f,e,d,shade);
        Face(b+w,c+w,g+w,a+w,shade); Face(c+w,d+w,f+w,g+w,shade); Tri(d+w,e+w,f+w,shade);
    }

    void SeatBank(float span,int columns,float y,int rows,int hue)
    {
        for(int j=0;j<rows;j++)
        {
            float yy=y+j*.37f, z=j*.618f;
            Box(0,yy-.246f,z,span,.484f,.619f,0x353556);
            Box(0,yy-.093f,z-.28f,span,.058f,.091f,0x777999);
            Box(0,yy+.086f,z,span-.093f,.196f,.33f,0x332B4B);
            for(int k=0;k<columns;k++)
            {
                float x=span*((k+.5f)/columns-.5f);
                int c=Tone(hue,Rand(.85f,1.13f));
                Seat(x,yy,z,span/columns-.074f,c);
            }
        }
    }

    void Trophy(float x,float y,float z,float scale)
    {
        const int gold=0xFFB53B;
        At(x,y,z,0,()=>
        {
            Box(0,.084f,0,.46f,.16f,.439f,0x653232);
            Pole(0,.15f,0,.21f,.145f,gold,10,Metal,.069f);
            Pole(0,.29f,0,.061f,.214f,gold,10,Metal);
            Pole(0,.491f,0,.104f,.49f,gold,12,Metal,.346f);
            Pole(0,.97f,0,.365f,.055f,0xFFE279,14,Lamp);
            foreach(int d in Sides) Hoop(P(.296f*d,.807f,0),.157f,.038f,gold,Metal,12);
        },scale);
    }

    void Championship()
    {
        const int blue=0x28264D,gold=0xF4AE33;
        Group("Arena bowl and VIP boxes",()=>
        {
            Box(0,6.75f,13.46f,22.3f,13.56f,.5f,blue);
            Box(0,6.75f,-31.37f,22.3f,13.56f,.48f,blue);
            foreach (int d in Sides)
            {
                Box(10.75f*d,6.75f,-9.03f,.59f,13.56f,45,blue);
                Box(9.98f*d,3.84f,-9.0f,.28f,1.16f,44.4f,0x51407F);
                Box(9.82f*d,3.65f,-9.0f,.16f,.079f,44.3f,gold,Lamp);
                Box(9.98f*d,8.15f,-9.0f,.28f,.75f,44.4f,0x33245E);
            }
            Box(0,3.229f,11.26f,21.93f,.786f,4.08f,0x322869);
            Box(0,3.109f,9.201f,21.93f,.079f,.096f,gold,Lamp);
            Box(0,3.688f,10.852f,20.7f,.175f,3.39f,0xAF7949,Metal);
            Box(0,3.64f,9.122f,20.67f,.057f,.076f,0xFFE193,Lamp);
            for(int j=-5;j<=5;j++)
            {
                Window(j*1.79f,4.267f,10.06f,1.68f,1.12f,0xAB7F5F,0x535276,2,1);
                Box(j*1.79f,4.741f,9.78f,.73f,.064f,.095f,0xFFD387,Lamp);
                for(int k=-1;k<=1;k++)
                    Box(j*1.79f+.49f*k,3.934f,9.71f,.366f,.514f,.273f,0xD19C61);
            }
        });
        Group("Red and purple spectator seats",()=>
        {
            At(0,0,9.22f,0,()=>SeatBank(6.43f,12,.55f,5,0xB83C5E));
            foreach(int d in Sides)
            {
                At(6.69f*d,0,9.67f,-d*18,()=>SeatBank(5.26f,10,.47f,5,0x77408C));
                At(7.1f*d,0,-6.60f,d*90,()=>SeatBank(29.25f,52,.44f,5,0x862F64));
                At(7.12f*d,3.37f,-6.60f,d*90,()=>SeatBank(29.25f,52,.47f,4,0x56367E));
            }
        });
        Group("Gold wave relief",()=>
        {
            Box(0,6.23f,11.43f,10.66f,3.13f,1.85f,0x181D43);
            Box(0,6.22f,10.479f,9.798f,2.52f,.14f,0x4D237B);
            foreach(int d in Sides)
            {
                Box(4.92f*d,6.226f,10.375f,.065f,2.67f,.098f,gold,Lamp);
                Box(0,6.226f+d*1.324f,10.375f,9.92f,.056f,.098f,gold,Lamp);
            }
            V Ribbon(int n,int line)
            {
                float t=n/48f;
                return P((t-.5f)*9.63f,6.19f-.715f*M.Sin(t*5.48f-.46f+line*.58f),10.28f-line*.085f);
            }
            for(int n=0;n<48;n++)for(int j=0;j<3;j++)
            {
                V a=Ribbon(n,j),b=Ribbon(n+1,j);
                // Adjacent facets share their end points, including the extrusion.
                // Intersecting rectangular bars used to sparkle at every join.
                V h=Y*(j==1?.212f:.051f),depth=Z*.059f;
                int color=j==0?0xA364F3:gold;
                Face(a-h,a+h,b+h,b-h,color,j==1?Metal:Lamp);
                Face(a+h,a+h+depth,b+h+depth,b+h,color,Metal);
                Face(b-h,b-h+depth,a-h+depth,a-h,Tone(color,.75f),Metal);
                if(n==0)Face(a-h,a-h+depth,a+h+depth,a+h,color,Metal);
                if(n==47)Face(b+h,b+h+depth,b-h+depth,b-h,color,Metal);
            }
        });
        Group("Vault and light rigs",()=>
        {
            Box(0,13.36f,-9.06f,22,.77f,46,0x1C2046);
            for (int j=0;j<9;j++)
            {
                float z=12.52f-j*5.17f, lift=j<2?0:2.72f;
                if(j<2) for(int k=-2;k<=2;k++)
                    Rod(P(k*3.46f,9.868f-.309f*k*k,z),P(k*3.46f,13.1f,z),.048f,0x514C6A,6,Metal);
                V ArchPoint(int n,float dy) =>P(n*1.02f,9.6f+lift-.026f*n*n+dy,z);
                foreach(int side in Sides)
                {
                    Box(side*10.368f,7.294f+lift,z,.504f,.886f,.328f,0x4F4868,Metal);
                    Box(side*10.366f,6.942f+lift,z,.55f,.071f,.351f,gold,Lamp);
                }
                for(int k=-10;k<10;k++)
                {
                    Bar(ArchPoint(k,0),ArchPoint(k+1,0),.192f,.133f,0x757299,Metal);
                    Bar(ArchPoint(k,.63f),ArchPoint(k+1,.63f),.106f,.097f,0x625D85,Metal);
                    Bar(ArchPoint(k,k%2==0?0:.63f),ArchPoint(k+1,k%2==0?.63f:0),.094f,.072f,0x67678A);
                }
                for(int k=-2;k<=2;k++)
                {
                    float x=k*3.46f,y=9.406f+lift-.032f*x*x;
                    Box(x,y+.128f,z,.147f,.487f,.168f,0x6A667F,Metal);
                    Box(x,y,z,.99f,.18f,.42f,0xB4BAC4,Metal);
                    for(int h=-1;h<=1;h++)
                        Box(x+h*.305f,y-.12f,z-.085f,.267f,.143f,.279f,0xFFEECA,Lamp);
                }
            }
        });
        Group("Trophy cabinets and perimeter",()=>
        {
            Box(0,.452f,8.5f,18,.901f,.46f,0x282754);
            Box(0,.893f,8.5f,18,.061f,.49f,gold,Lamp);
            Box(0,.055f,8.21f,17.9f,.051f,.065f,0xA2A5FF,Lamp);
            foreach(int d in Sides)
            {
                Bar(P(d*.76f,.06f,8.24f),P(d*1.96f,.85f,8.24f),.044f,.29f,gold,Lamp);
                Box(d*4.36f,.55f,8.19f,2.54f,1.14f,.851f,0x36284D);
                Box(d*4.36f,.36f,7.887f,2.49f,.114f,.803f,0xA55E32);
                Box(d*4.36f,1.368f,7.92f,2.47f,.077f,.58f,0xFFC46D,Lamp);
                for(int j=-1;j<=1;j++) Trophy(d*4.36f+j*.72f,.401f,7.621f,j==0?.849f:.565f);
                Box(5.98f*d,.46f,-6.62f,.43f,.927f,29.2f,0x282754);
                Box(5.98f*d,.94f,-6.62f,.445f,.062f,29.2f,0xAA8AE8,Lamp);
            }
            Shade(0,8.21f,11.3f,1.04f,.62f);
        });
    }
}
