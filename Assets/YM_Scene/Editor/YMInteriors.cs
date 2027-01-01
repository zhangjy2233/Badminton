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
            if (!cushions && rows==4)
            {
                // Split the long timber risers into bays with capped bolts.
                for(int k=-2;k<=2;k++)
                {
                    float dx=x+k*width*.196f;
                    Box(dx,y-.188f,depth-.296f,.042f,.183f,.021f,0x7D5335);
                    Rod(P(dx,y-.164f,depth-.304f),P(dx,y-.164f,depth-.337f),.02f,0xC5B69D,6,Metal);
                    if(k<2)
                        Box(dx+width*.098f,y-.011f,depth-.348f,.012f,.096f,.009f,0x845935);
                }
            }
            if (cushions)
            {
                for(int k=-3;k<=3;k++)
                    Box(x+k*width/7f,y+.05f,depth,width/7f-.022f,.13f,.58f,plank);
            }
        }
        Shade(x,z-.2f,width*.74f,1.24f,.51f);
    }

    // A shared sports crest links three otherwise distinct indoor venues.
    void Crest(float x,float y,float z,float radius,int field,int trim,int icon)
    {
        At(x,y,z,0,()=>
        {
            Rod(P(0,0,.139f),P(0,0,-.025f),1,trim,24,Metal);
            Rod(P(0,0,0),P(0,0,-.091f),.885f,field,24);
            Hoop(P(0,0,-.094f),.77f,.022f,trim,Metal,20);
            ShuttleMark(0,0,-.143f,1.295f,-26,icon,trim);
            foreach(int d in Sides)
                Oval(.651f*d,0,-.12f,.046f,.046f,.04f,trim,Metal,7,4);
        },radius);
    }

    void Pennants(float x,float y,float z,float width,bool feature)
    {
        Cable(P(x-width/2,y,z),P(x+width/2,y,z),.235f,.022f,0xA77B46);
        int[] colors={0x52933E,0xE84B32,0xFFAA31,0x438BD0,0x48AB84};
        for (int j=0;j<5;j++)
        {
            float u=(j+.5f)/5, xx=x+(u-.5f)*width, top=y-.235f*4*u*(1-u);
            if(feature && j==2)
            {
                Crest(xx,3.231f,z-.076f,.638f,0x206456,0xFFBE43,0xFFF6D2);
                continue;
            }
            const float hw=.218f;
            Box(xx,top-.233f,z,.443f,.477f,.044f,colors[j]);
            Tri(P(xx-hw,top-.465f,z-.021f),P(xx+hw,top-.465f,z-.021f),P(xx,top-.635f,z-.031f),colors[j]);
            foreach(int d in Sides)
            {
                Rod(P(xx+d*hw,top,z-.025f),P(xx+d*hw,top-.46f,z-.025f),.012f,0xFFE5A5,5);
                Rod(P(xx+d*hw,top-.46f,z-.025f),P(xx,top-.636f,z-.031f),.013f,0xFFEFCA,5);
            }
            Box(xx,top-.022f,z-.026f,.44f,.024f,.024f,0xFDEBBE);
            if(feature || j%2==1)
                ShuttleMark(xx,top-.272f,z-.065f,.312f,-22,0xFFF0C4,0x87432D);
        }
    }

    void BeyondGym()
    {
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

    void GymWall(int bays,bool feature=false)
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
            Pennants(xx,3.65f,-.29f,5.32f,feature && j==bays/2);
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

    void KitBag(int side)
    {
        At(side*4.789f,.568f,8.102f,-side*5,()=>
        {
            const int webbing=0x183846;
            int bag=side<0?0x208983:0xC14A2B;
            Chamfer(0,.219f,0,.891f,.453f,.461f,.094f,bag);
            Chamfer(0,.059f,0,.888f,.112f,.469f,.04f,webbing);
            Chamfer(-.027f,.21f,-.224f,.549f,.241f,.115f,.038f,Tone(bag,.83f));
            ShuttleMark(-.027f,.201f,-.291f,.211f,-20,0xFFF4D7,0xEBA743);
            foreach(int d in Sides)
            {
                Box(.298f*d,.252f,-.226f,.052f,.329f,.048f,webbing);
                Box(.298f*d,.299f,-.258f,.071f,.059f,.022f,0xEFB755,Metal);
                V Loop(float t)=>P(.303f*M.Cos(t),.397f+.195f*M.Sin(t),.176f*d);
                for(int i=0;i<8;i++)
                    Bar(Loop(i*M.PI/8),Loop((i+1)*M.PI/8),.032f,.044f,webbing);
            }
            Pole(side*.672f,0,-.061f,.093f,.331f,0xF8E7BB,9);
            Pole(side*.672f,.321f,-.061f,.094f,.046f,webbing,9,Matte,.054f);
            Pole(side*.672f,.367f,-.061f,.058f,.052f,bag,9);
            Pole(side*.672f,.117f,-.061f,.095f,.127f,Tone(bag,1.16f),9);
            // A leaning racket, with a tapered shaft and crossed string bed.
            At(P(.154f*side,.399f,.097f),Q.Euler(13,0,-side*28),()=>
            {
                Pole(0,0,0,.032f,.31f,webbing,8,Matte,.027f);
                Pole(0,.281f,0,.029f,.337f,0xF5C359,8,Metal,.017f);
                V Rim(float t)=>P(.218f*M.Cos(t),.86f+.27f*M.Sin(t),0);
                for(int j=0;j<20;j++)
                    Rod(Rim(j*Tau/20),Rim((j+1)*Tau/20),.018f,j%5==0?0xFFF5CD:bag,6);
                for(int j=-3;j<=3;j++)
                {
                    float u=.25f*j,v=M.Sqrt(1-u*u);
                    Rod(P(u*.218f,.86f-.27f*v,0),P(u*.218f,.86f+.27f*v,0),.005f,0xFFEDB6,4);
                    Rod(P(-.218f*v,.86f+.27f*u,0),P(.218f*v,.86f+.27f*u,0),.005f,0xFFEDB6,4);
                }
            },.847f);
        });
    }

    void SchoolGym()
    {
        BeyondGym();
        Group("Gym walls and pennants",()=>
        {
            At(0,0,12.9f,0,()=>GymWall(3,true));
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
                {
                    float z=9.08f+j*.297f;
                    Box(3.112f*d,(j+1)*.085f,z,.92f,(j+1)*.17f,.295f,0x9B9290);
                    Box(3.112f*d,(j+1)*.17f-.015f,z-.129f,.872f,.038f,.075f,0xEBC589);
                }
                V Top(float j)=>P(3.535f*d,.93f+.17f*j,9.08f+.297f*j);
                foreach(int j in new[]{0,3,7})
                {
                    V tip=Top(j);
                    Rod(tip-Y*.777f,tip,.035f,0x36515B,7,Metal);
                    Pole(tip.x,tip.y-.769f,tip.z,.074f,.089f,0x4C4943,8,Metal);
                    Oval(tip.x,tip.y,tip.z,.059f,.06f,.059f,0xD8964A,Metal,8,4);
                }
                Rod(Top(-.16f),Top(7.22f),.049f,0x95512D,8,Timber);
                Rod(Top(0)-Y*.335f,Top(7)-Y*.335f,.024f,0x49615D,7,Metal);
                At(7.08f*d,0,.8f,90*d,()=>Bleachers(0,0,14.3f,2,0xBE7E3D));
            }
            Bleachers(0,-20.26f,11,3,0xBA7831);
        },true);
        Group("Courtside benches and equipment",()=>
        {
            foreach(int d in Sides)
            {
                Bench(d*5.07f,8.11f,-d*5);
                KitBag(d);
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
            Chamfer(0,.35f,.1f,1.28f,.7f,1.04f,.069f,0x8F3021,Timber);
            Box(0,.396f,-.436f,1.135f,.344f,.061f,0x622320,Timber);
            foreach(int side in Sides)
            {
                Box(side*.393f,.39f,-.48f,.257f,.047f,.036f,gold,Metal);
                Box(side*.326f,.45f,-.48f,.154f,.038f,.036f,gold,Metal);
            }
            At(P(0,.387f,-.493f),Q.Euler(0,0,45),()=>
            {
                Box(0,0,0,.254f,.254f,.074f,gold,Metal);
                Box(0,0,-.054f,.169f,.169f,.056f,0x167D67);
            });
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
                // Scalloped mane and a pair of weighted tassels.
                for(int k=0;k<7;k++)
                {
                    float a=(k-3)*.334f;
                    float dx=side*(.147f+.683f*M.Cos(a));
                    float y=1.87f+.689f*M.Sin(a);
                    Oval(dx,y,-.054f,.202f,.221f,.229f,k%2==0?fur:cream,Matte,8,5);
                }
                Pole(side*.873f,.837f,-.262f,.098f,.346f,red,8,Matte,.041f);
                Pole(side*.873f,1.164f,-.262f,.065f,.117f,gold,8,Metal);
                Pole(side*.873f,1.252f,-.262f,.024f,.252f,0x793F21,6);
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
            Hoop(P(0,2.536f,-.556f),.208f,.039f,gold,Metal,12);
            Oval(0,2.536f,-.55f,.184f,.198f,.132f,0x1AB18C);
            Oval(0,2.564f,-.665f,.092f,.088f,.05f,cream);
            for(int j=-1;j<=1;j++)
                Oval(j*.21f,2.741f-.189f*M.Abs(j),-.206f,.148f,.146f,.139f,j==0?red:cream,Matte,9,5);
            Rod(P(0,2.55f,0),P(0,2.996f,-.123f),.182f,gold,9,Metal,.022f);
            Shade(0,.03f,1.48f,.97f,.62f);
        });
    }

    void LacquerScreen(float width,float height)
    {
        const int frame=0x7F3020,gold=0xE9A13A;
        float w=width*.5f,h=height*.5f;
        Box(0,0,0,width,height,.136f,0x5B231E,Timber);
        Box(0,0,-.075f,width-.182f,height-.196f,.097f,0x9E3724,Timber);
        foreach(int d in Sides)
        {
            Box(d*(w-.064f),0,-.123f,.146f,height,.172f,frame,Timber);
            Box(0,d*(h-.07f),-.124f,width,.138f,.149f,frame,Timber);
            Box(0,d*(h-.186f),-.149f,width-.259f,.044f,.064f,gold,Metal);
            for(int k=0;k<3;k++)
            {
                float x=(w-.252f-.16f*k)*d;
                Box(x,0,-.156f,.052f,height-.375f,.095f,0x492325,Timber);
            }
            foreach(int v in Sides)
                Box(d*(w-.412f),v*(h-.351f),-.182f,.397f,.063f,.069f,gold,Metal);
        }
        At(P(0,0,-.164f),Q.Euler(0,0,45),()=>
        {
            float length=M.Min(width*.361f,height*.477f);
            Box(0,0,0,length,length,.129f,0x274E44);
            Box(0,0,-.076f,length*.83f,length*.83f,.068f,0x712820);
            foreach(int d in Sides)
            {
                Box(length*.5f*d,0,-.073f,.063f,length+.038f,.076f,gold,Metal);
                Box(0,length*.5f*d,-.073f,length+.038f,.063f,.076f,gold,Metal);
            }
            for(int k=0;k<4;k++)
            {
                float a=Tau*k/4;
                Oval(M.Cos(a)*length*.183f,M.Sin(a)*length*.183f,-.118f,
                    length*.149f,length*.149f,.064f,0xDE6231,Matte,8,4);
            }
            Oval(0,0,-.19f,.122f,.119f,.077f,gold,Metal,9,5);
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
                for(int k=0;k<3;k++)
                    At(d*8.245f,3.454f,8.97f-k*5.8f,d*90,()=>LacquerScreen(4.316f,4.169f));
                At(5.168f*d,1.703f,12.273f,0,()=>LacquerScreen(4.538f,2.761f));
                Pole(d*2.64f,0,11.48f,.265f,8.46f,0xBC4128,16);
                foreach(float h in new[]{.68f,3.162f,6.067f})
                {
                    Pole(d*2.64f,h,11.48f,.286f,.108f,0x81402F,14,Timber);
                    Pole(d*2.64f,h+.104f,11.48f,.302f,.045f,0xF3AA33,14,Metal);
                }
                Box(d*2.64f,6.246f,11.48f,.714f,.203f,.701f,0x734127,Timber);
                Box(d*2.64f,6.345f,11.48f,.908f,.112f,.773f,0xDC9338,Metal);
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
            At(0,1.716f,12.286f,0,()=>LacquerScreen(4.85f,2.768f));
            Crest(0,2.313f,11.832f,.678f,0x235F51,0xF3B649,0xFFE49B);
            Bleachers(0,9.33f,4.57f,4,0xBF3026,true);
            for(int k=0;k<4;k++)
            {
                float y=.34f*(k+1),z=9.33f+k*.59f;
                Box(0,y-.182f,z-.309f,4.386f,.075f,.051f,0x982016,Timber);
                foreach(int side in Sides)
                {
                    Box(side*2.126f,y+.119f,z,.093f,.013f,.574f,0xF9A13E,Metal);
                    Box(side*2.126f,y-.172f,z-.339f,.093f,.157f,.032f,0xDC942E,Metal);
                }
            }
            foreach(int d in Sides)
            {
                float x=3.28f*d;
                Pole(x,.05f,9.67f,.385f,.48f,0x532F23,12);
                Pole(x,.445f,9.67f,.429f,.434f,0xA62518,18,Matte,.512f);
                Pole(x,.879f,9.67f,.512f,.432f,0xBD3322,18,Matte,.437f);
                Pole(x,1.231f,9.67f,.479f,.089f,0xDA8321,20,Metal);
                for(int k=0;k<12;k++)
                {
                    float a=Tau*k/12;
                    V edge=P(M.Cos(a),0,M.Sin(a));
                    V o=P(x,0,9.67f);
                    V mid=o+edge*.51f+Y*.879f;
                    Rod(o+edge*.444f+Y*.49f,mid,.016f,0x783326,5,Timber);
                    Rod(o+edge*.444f+Y*1.238f,mid,.016f,0x783326,5,Timber);
                }
                Hoop(P(x,.881f,9.147f),.146f,.024f,0xF4BE52,Metal,12);
                Pole(x,1.302f,9.67f,.465f,.138f,0xFFD493,20);
                Pole(x,.417f,9.67f,.453f,.092f,0xE59324,20,Metal);
                for(int k=0;k<18;k++)
                    Oval(x+.459f*M.Cos(Tau*k/18),1.311f,9.67f+.46f*M.Sin(Tau*k/18),.038f,.039f,.038f,0xFFBD5B,Lamp,5,3);
                foreach(int side in Sides)
                {
                    float y=1.497f+side*.031f;
                    V a=P(x-side*.369f,y,9.484f),b=P(x+side*.343f,y+.054f,9.849f);
                    Rod(a,b,.026f,0x783A26,7,Timber,.039f);
                    Oval(b.x,b.y,b.z,.074f,.073f,.073f,0xD52119,Matte,8,4);
                }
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
            Chamfer(0,.084f,0,.46f,.16f,.439f,.033f,0x653232);
            Box(0,.087f,-.222f,.321f,.082f,.024f,0xFFDA72,Metal);
            Pole(0,.443f,0,.106f,.065f,0xF9D166,10,Metal);
            Pole(0,.923f,0,.342f,.061f,0xE8952A,14,Metal);
            Rod(P(0,.82f,-.231f),P(0,.82f,-.296f),.088f,0xFFDF79,10,Metal);
            Pole(0,.15f,0,.21f,.145f,gold,10,Metal,.069f);
            Pole(0,.29f,0,.061f,.214f,gold,10,Metal);
            Pole(0,.491f,0,.104f,.49f,gold,12,Metal,.346f);
            Pole(0,.97f,0,.365f,.055f,0xFFE279,14,Lamp);
            foreach(int d in Sides) Hoop(P(.296f*d,.807f,0),.157f,.038f,gold,Metal,12);
        },scale);
    }

    void ArenaAisle(int d)
    {
        // The side stands splay outwards, so the steps narrow towards the rear.
        for(int k=0;k<9;k++)
        {
            float y=.55f+k*.185f,z=9.077f+k*.309f;
            float width=1.21f-k*.086f;
            float x=d*(3.211f+width*.5f);
            Box(x,y*.5f,z,width,y,.309f,0x383154);
            Box(x,y-.026f,z-.137f,width,.048f,.063f,0xA290C6,Metal);
            if(k%2==0) Box(x,y-.117f,z-.163f,width*.39f,.029f,.039f,0xFFD581,Lamp);
        }
        V Rail(int j)=>P(d*3.304f,1.191f+j*.185f,9.077f+j*.309f);
        for(int j=0;j<=8;j+=4)
        {
            V top=Rail(j);
            Rod(top-Y*.657f,top,.034f,0xB29BD5,7,Metal);
            Oval(top.x,top.y,top.z,.064f,.064f,.064f,0xF7C868,Metal,7,4);
        }
        Rod(Rail(0),Rail(8),.039f,0xE6A045,8,Metal);
    }

    void ChampionshipBanner(float x,float z,float yaw,int field)
    {
        At(x,0,z,yaw,()=>
        {
            const int trim=0xDF9A28;
            const float w=.879f,y=5.662f;
            Rod(P(-w-.194f,8.473f,0),P(w+.194f,8.473f,0),.077f,trim,8,Metal);
            Box(0,7.067f,0,2*w,2.817f,.104f,field);
            Tri(P(-w,y,-.054f),P(w,y,-.054f),P(0,y-.631f,-.054f),field);
            foreach(int d in Sides)
            {
                Box(d*.801f,7.021f,-.067f,.062f,2.726f,.064f,trim,Metal);
                Bar(P(d*.824f,y+.038f,-.084f),P(0,y-.543f,-.084f),.067f,.064f,trim,Metal);
                Box(d*.529f,8.614f,.23f,.079f,.412f,.097f,0x61608A,Metal);
                Box(d*.529f,8.467f,.105f,.079f,.067f,.287f,0x61608A,Metal);
            }
            for(int j=0;j<2;j++)
                Box(0,7.949f+j*.146f,-.073f,1.043f+.213f*j,.065f,.072f,trim,Metal);
            ShuttleMark(0,6.879f,-.145f,1.109f,-25,0xFFE091,0xFF8945);
            At(P(0,5.927f,-.099f),Q.Euler(0,0,45),()=>Box(0,0,0,.269f,.269f,.07f,trim,Metal));
        });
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
                At(6.98f*d,0,9.67f,-d*18,()=>SeatBank(5.10f,10,.47f,5,0x77408C));
                ArenaAisle(d);
                At(7.1f*d,0,-6.60f,d*90,()=>SeatBank(29.25f,52,.44f,5,0x862F64));
                At(7.12f*d,3.37f,-6.60f,d*90,()=>SeatBank(29.25f,52,.47f,4,0x56367E));
            }
        });
        Group("Gold wave relief",()=>
        {
            Box(0,8.827f,10.676f,19.38f,.149f,.207f,0x514F7C,Metal);
            foreach(int d in Sides)
            {
                Box(9.548f*d,8.827f,11.942f,.169f,.149f,2.647f,0x514F7C,Metal);
                ChampionshipBanner(d*6.521f,10.448f,0,0x872858);
                ChampionshipBanner(d*8.697f,10.448f,0,0x492C83);
                Bar(P(d*4.731f,7.646f,10.714f),P(d*4.731f,8.847f,10.714f),.083f,.127f,0x65638E,Metal);
            }
            Rod(P(0,6.22f,10.455f),P(0,6.22f,9.972f),.382f,0x372847,12,Metal);
            Crest(0,6.22f,9.848f,1.106f,0x26225A,0xF6AF35,0xFFEDA2);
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
                    if(j<2)foreach(int d in Sides)
                    {
                        Box(x+d*.503f,y-.062f,z-.062f,.062f,.286f,.556f,0x5E6284,Metal);
                        Bar(P(x+d*.487f,y+.037f,z),P(x,y+.344f,z),.058f,.062f,0x999CCD,Metal);
                    }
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
                Chamfer(d*4.36f,.594f,8.224f,2.54f,1.20f,.844f,.081f,0x36284D);
                Box(d*4.36f,.794f,7.814f,2.475f,1.032f,.082f,0x442469);
                Chamfer(d*4.36f,.171f,7.881f,2.618f,.329f,.842f,.043f,0x271C49);
                Box(d*4.36f,.204f,7.433f,2.516f,.071f,.049f,gold,Metal);
                foreach(int side in Sides)
                {
                    float x=d*4.36f+side*1.185f;
                    Box(x,.873f,7.692f,.112f,.997f,.172f,0x855429,Metal);
                    Box(x,.873f,7.593f,.038f,.937f,.047f,0xFFC959,Lamp);
                    Box(x,1.271f,7.722f,.182f,.136f,.237f,0xCE8D38,Metal);
                }
                Box(d*4.36f,.36f,7.887f,2.49f,.114f,.803f,0xA55E32);
                Chamfer(d*4.36f,1.416f,7.883f,2.672f,.121f,.895f,.044f,0x6B4579);
                Box(d*4.36f,1.356f,7.692f,2.47f,.057f,.469f,0xFFC46D,Lamp);
                for(int j=-1;j<=1;j++) Trophy(d*4.36f+j*.72f,.401f,7.621f,j==0?.849f:.565f);
                Box(5.98f*d,.46f,-6.62f,.43f,.927f,29.2f,0x282754);
                Box(5.98f*d,.94f,-6.62f,.445f,.062f,29.2f,0xAA8AE8,Lamp);
            }
            Shade(0,8.21f,11.3f,1.04f,.62f);
        });
    }
}
