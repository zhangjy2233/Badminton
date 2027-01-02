using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using M = UnityEngine.Mathf;

// The original opaque part combines the net bindings and two standards.
// Keep the bindings verbatim, replace the standards in the same draw call.
internal sealed partial class YMVenue
{
    internal const string PostMeshName = "Posts and tape";
    internal const string BindingSource = "Assets/YM_Common/Net/MD/YM_Net_MD_001.asset";
    const int Rubber = 0x263143, Nickel = 0xCBDAE2, Brass = 0xF6B845, Porcelain = 0xF8F5EB;

    internal Mesh BuildPosts(Mesh source)
    {
        // Build the left standard once in court axes. Reflect X only, never yaw
        // the bases for a particular camera. All feet rest on the y=0 plane.
        At(-3.52f,0,0,0,Standard);
        int count = points.Count, tris = indices.Count;
        float lowX=float.MaxValue, highX=float.MinValue, lowZ=float.MaxValue, highZ=float.MinValue;
        foreach (var v in points)
        {
            if (v.y<0 || v.x < -3.78f || v.x > -3.26f || M.Abs(v.z)>.25f)
                throw new InvalidOperationException($"Post outside footprint on {id}: {v}");
            if (v.y>.0001f) continue;
            lowX=M.Min(lowX,v.x); highX=M.Max(highX,v.x);
            lowZ=M.Min(lowZ,v.z); highZ=M.Max(highZ,v.z);
        }
        if (lowX > -3.65f || highX < -3.39f || lowZ > -.04f || highZ < .04f)
            throw new InvalidOperationException($"Post feet must rest flat on the floor in {id}");
        for (int i=0;i<count;i++)
        {
            var p=points[i]; p.x=-p.x;
            var n=normals[i]; n.x=-n.x;
            points.Add(p); normals.Add(n); colors.Add(colors[i]); data.Add(data[i]);
        }
        for (int i=0;i<tris;i+=3)
            TriIndex(count+indices[i],count+indices[i+2],count+indices[i+1]);

        // YM/NetPosts reads linear vertex colours directly; bake soft light,
        // the metal highlight and floor contact without any runtime lighting.
        var paint = new List<Color>(points.Count+120);
        V key=P(.44f,.79f,-.58f).normalized;
        for (int i=0;i<points.Count;i++)
        {
            V n=normals[i];
            float y=points[i].y;
            float light=(.54f+.72f*M.Max(0,V.Dot(n,key))+.12f*n.y)
                * M.Lerp(.60f,1,M.Clamp01(y*7)) * M.Lerp(.89f,1.12f,M.Clamp01(y*.6f));
            float glint=M.Pow(M.Max(0,V.Dot(n,P(-.42f,0,-.9075f))),30);
            var c=((Color)colors[i]).linear*light + Color.white*(glint*(data[i].x==Metal?.22f:.052f));
            c.a=1;
            paint.Add(c);
        }
        var pos=source.vertices;
        var norm=source.normals;
        var col=source.colors;
        var uv=source.uv;
        var original=source.triangles;
        var remap=new Dictionary<int,int>();
        // Top tape, lower cord and side bindings all fit inside this narrow
        // slab. The old shafts, caps, collars and bases lie outside it.
        bool Binding(int i) => M.Abs(pos[i].x)<3.456f && M.Abs(pos[i].z)<.022f && pos[i].y>.88f;
        int Copy(int i)
        {
            if (!remap.TryGetValue(i,out int next))
            {
                next=points.Count;
                remap.Add(i,next);
                points.Add(pos[i]); normals.Add(norm[i]); paint.Add(col[i]); data.Add(uv[i]);
            }
            return next;
        }
        for (int i=0;i<original.Length;i+=3)
        {
            int a=original[i], b=original[i+1], c=original[i+2];
            if (Binding(a) && Binding(b) && Binding(c)) TriIndex(Copy(a),Copy(b),Copy(c));
        }
        if (remap.Count!=120 || indices.Count!=2*tris+180)
            throw new InvalidOperationException("Shared badminton net binding layout changed");
        var mesh=new Mesh { name=PostMeshName };
        mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(paint);
        mesh.SetUVs(0,data); mesh.SetTriangles(indices,0);
        return mesh;
    }

    // Axis-aligned chamfered block. The optional inset makes sloping sides.
    void Plinth(float x,float z,float bottom,float top,float w,float d,float cut,int rgb,
                float inset=0,float bevel=.008f,int steps=1)
    {
        V[] Ring(float y,float pad)
        {
            float a=w*.5f-pad, b=d*.5f-pad;
            float c=M.Min(cut,M.Min(a,b)*.98f);
            var ring=new V[4*(steps+1)];
            for(int quadrant=0;quadrant<4;quadrant++)
            {
                float cx=x+(quadrant==0 || quadrant==3 ? a-c : c-a);
                float cz=z+(quadrant<2 ? b-c : c-b);
                for(int j=0;j<=steps;j++)
                {
                    float angle=(quadrant+j/(float)steps)*Tau*.25f;
                    ring[quadrant*(steps+1)+j]=P(cx+c*M.Cos(angle),y,cz+c*M.Sin(angle));
                }
            }
            return ring;
        }
        var lo=Ring(bottom,0);
        var mid=Ring(top-bevel,inset);
        var hi=Ring(top,inset+bevel);
        for(int i=0;i<lo.Length;i++)
        {
            int j=(i+1)%lo.Length;
            Face(lo[i],mid[i],mid[j],lo[j],rgb);
            Face(mid[i],hi[i],hi[j],mid[j],rgb);
            Tri(P(x,top,z),hi[j],hi[i],rgb);
            Tri(P(x,bottom,z),lo[i],lo[j],Rubber);
        }
    }

    void Standard()
    {
        const int Teal=0x106B70, Graphite=0x414256, Yellow=0xFFCB13, Maple=0xF0AB54;
        const int Jade=0x79BD96, Wine=0xA62139, Night=0x233967, Coral=0xFF5346;
        const int Blue=0x2058CB, Sand=0xE4AC68, Aqua=0x5ACEDD, Violet=0x643ABF;
        void Roller(float y,float h,float r,int color,int sides=16,float end=-1)
            => Pole(0,y,0,r,h,color,sides,Metal,end);
        void Column(int color,int cap,float start=.09f,float r=.064f,int sides=16)
        {
            Roller(start,1.665f-start,r,color,sides);
            Roller(1.661f,.017f,r+.005f,cap,sides);
            Roller(1.678f,.017f,r+.005f,cap,sides,r-.009f);
        }
        void Pads(float x,float z)
        {
            foreach(int a in Sides) foreach(int b in Sides)
                Pole(a*x,0,b*z,.033f,.027f,Rubber,8);
        }
        void Stripe(float x,float y,float w,float h,int color)
        {
            foreach(int s in Sides) Box(x,y,s*.062f,w,h,.009f,color,Metal);
        }
        switch(id)
        {
            case 1: // Campus gym: maple laminate, teal round tube and ivory rings
                Pads(.156f,.098f);
                Plinth(0,0,.021f,.113f,.45f,.30f,.067f,Maple,0,.018f,3);
                Plinth(0,0,.049f,.060f,.452f,.302f,.068f,0xBC743E,0,.002f,3);
                Roller(.111f,.034f,.082f,Teal);
                Column(Teal,Teal,.14f);
                foreach(float y in new[]{1.468f,1.55f}) Roller(y,.034f,.066f,0xFFE6AE);
                break;

            case 2: // Street: yellow insert, wheeled graphite ballast
                Plinth(0,0,.025f,.168f,.422f,.30f,.024f,Graphite,.045f);
                foreach(int s in Sides)
                {
                    Box(0,.035f,s*.149f,.375f,.024f,.012f,Yellow);
                    foreach(int t in Sides)
                    {
                        V p=P(s*.219f,.056f,t*.085f);
                        Rod(p-X*.021f,p+X*.021f,.056f,Rubber,12);
                        Rod(p-X*(s>0?.052f:.024f),p+X*(s>0?.024f:.052f),.025f,Nickel,10,Metal);
                    }
                }
                Plinth(0,0,.162f,1.695f,.134f,.124f,.014f,Graphite);
                Stripe(0,.916f,.046f,1.476f,Yellow);
                break;

            case 3: // Autumn: burnt orange and a turned bronze disc
                Roller(0,.03f,.187f,Rubber,24);
                Roller(.027f,.064f,.20f,0x80513E,24);
                Roller(.091f,.029f,.20f,0xB48262,24,.18f);
                Roller(.117f,.205f,.072f,0x653826);
                Column(0xED7027,0x71371F,.312f);
                Roller(.308f,.018f,.074f,0xAB6946);
                break;

            case 4: // Canal: jade inset with a porcelain rim
                Pads(.14f,.085f);
                Plinth(0,0,.02f,.105f,.466f,.288f,.141f,Porcelain,0,.017f,5);
                Plinth(0,0,.103f,.114f,.402f,.226f,.11f,Jade,0,.004f,5);
                Plinth(0,0,.109f,1.695f,.139f,.118f,.018f,Porcelain,0,.023f);
                Stripe(0,.88f,.094f,1.545f,Jade);
                break;

            case 5: // Lion hall: lacquer and brass octagons
                Roller(0,.026f,.192f,Rubber,8);
                Roller(.023f,.082f,.22f,Wine,8);
                Roller(.105f,.021f,.22f,Brass,8,.211f);
                Roller(.126f,.013f,.211f,Wine,8,.197f);
                Column(Wine,Wine,.135f,.069f,8);
                foreach(float y in new[]{.319f,1.55f}) Roller(y,.026f,.071f,Brass,8);
                break;

            case 6: // School track: U frame and telescoping pole
                foreach(int s in Sides)
                {
                    Plinth(.018f,s*.13f,.012f,.078f,.405f,.079f,.013f,Porcelain);
                    foreach(int t in Sides)
                        Box(.018f+t*.193f,.041f,s*.13f,.046f,.082f,.085f,Rubber);
                }
                Plinth(-.14f,0,.013f,.08f,.084f,.264f,.012f,Porcelain);
                Plinth(-.058f,0,.016f,.084f,.254f,.148f,.016f,Nickel);
                Roller(.076f,1.309f,.067f,0x2396E5);
                Roller(1.372f,.075f,.071f,0xFE8B17);
                Column(Porcelain,Porcelain,1.44f,.058f);
                break;

            case 7: // Night market: ribbed navy post, coral safety bands
                Roller(0,.044f,.201f,0x162543,24);
                Roller(.044f,.022f,.199f,Coral,24);
                Roller(.066f,.057f,.201f,Night,24,.182f);
                Column(Night,Night,.119f);
                for(int j=0;j<10;j++)
                {
                    float a=j*Tau/10;
                    Pole(.062f*M.Cos(a),.122f,.062f*M.Sin(a),.007f,1.293f,0x425C85,5);
                }
                Roller(1.411f,.071f,.073f,Coral);
                break;

            case 8: // Chang'an: recessed dark channel and sloped ballast
                Pads(.169f,.108f);
                Plinth(0,0,.022f,.158f,.46f,.325f,.031f,0x484654,.055f);
                Plinth(0,0,.156f,.179f,.349f,.214f,.027f,Sand);
                Plinth(0,0,.17f,1.668f,.135f,.124f,.014f,Sand);
                Plinth(0,0,1.664f,1.695f,.141f,.128f,.014f,Graphite);
                Stripe(0,1.028f,.032f,1.263f,Graphite);
                break;

            case 9: // Riverside: T foot, low triangular brace and cobalt spine
                Plinth(0,0,.013f,.084f,.498f,.104f,.01f,Blue);
                Plinth(0,.084f,.012f,.075f,.094f,.255f,.009f,Blue);
                foreach(int s in Sides) Box(s*.231f,.044f,0,.043f,.088f,.112f,Rubber);
                Box(0,.041f,.20f,.102f,.082f,.044f,Rubber);
                Plinth(0,0,.079f,1.695f,.126f,.122f,.012f,Porcelain);
                Stripe(-.037f,.888f,.035f,1.574f,Blue);
                V a0=P(.057f,.079f,-.018f), b0=a0+X*.142f, c0=a0+Y*.204f, depth=Z*.036f;
                Tri(a0,c0,b0,Porcelain);
                Tri(a0+depth,b0+depth,c0+depth,Porcelain);
                Face(c0,c0+depth,b0+depth,b0,Nickel);
                break;

            case 10: // Finals: purple and gold, protected corners
                Pads(.149f,.116f);
                Plinth(0,0,.019f,.127f,.43f,.35f,.036f,0x312C44,0,.013f);
                foreach(int s in Sides) foreach(int t in Sides)
                    Plinth(s*.178f,t*.138f,.039f,.132f,.079f,.079f,.025f,Brass);
                Plinth(0,0,.124f,1.695f,.138f,.122f,.022f,Violet);
                Stripe(.019f,.906f,.023f,1.557f,Brass);
                break;

            case 11: // Snow: aluminium H frame with non-slip end boots
                foreach(int s in Sides)
                {
                    Plinth(s*.174f,0,.014f,.078f,.078f,.34f,.009f,Nickel);
                    foreach(int t in Sides)
                        Plinth(s*.174f,t*.148f,0,.085f,.094f,.071f,.011f,0x214675);
                }
                Plinth(0,0,.016f,.083f,.313f,.112f,.012f,Nickel);
                Roller(.08f,.308f,.069f,0x214675);
                Column(Aqua,Nickel,.38f);
                foreach(int s in Sides) Box(s*.057f,1.022f,0,.018f,1.275f,.062f,Nickel,Metal);
                break;

            default: throw new ArgumentOutOfRangeException(nameof(id));
        }

        // Recessed steel tensioner against the existing side binding.
        Box(.061f,1.218f,0,.053f,.107f,.141f,Nickel,Metal);
        Rod(P(.074f,1.218f,-.084f),P(.074f,1.218f,.084f),.029f,Rubber,10);
        Rod(P(.074f,1.218f,-.087f),P(.074f,1.218f,.087f),.014f,Nickel,6,Metal);
        foreach(float y in new[]{.9f,1.576f})
            Box(.064f,y,0,.036f,.033f,.037f,Rubber);
    }
}
