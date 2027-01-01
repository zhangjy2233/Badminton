using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

internal sealed partial class YMVenue
{
    // A closed chamfer uses three vertices per corner, shared with all twelve
    // edge strips. Keep the wide face almost flat and roll just the highlights.
    // For small or distant geometry ordinary Box costs only twelve triangles.
    void Chamfer(float x,float y,float z,float w,float h,float d,float radius,int color,int kind=Matte)
    {
        float r=M.Min(.46f*M.Min(w,M.Min(h,d)),radius);
        if (r<.003f) { Box(x,y,z,w,h,d,color,kind); return; }
        V center=P(x,y,z), inset=P(w,h,d)*.5f-V.one*r;
        int first=points.Count;
        int Index(int corner,int axis) => first+3*corner+axis;
        for (int i=0;i<8;i++)
        {
            V signs=P((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            V p=center+V.Scale(signs,inset);
            for (int axis=0;axis<3;axis++)
            {
                V n=V.zero;
                n[axis]=signs[axis];
                float light=kind==Lamp || kind==Glow ? 1 : signs.y>0?1.025f:.917f;
                Vertex(p+r*n, n+.075f*signs, color,kind,light);
            }
        }
        void T(int a,int b,int c)
        {
            V n=V.Cross(points[b]-points[a],points[c]-points[a]);
            if (V.Dot(n,normals[a]+normals[b]+normals[c])>0) TriIndex(a,b,c);
            else TriIndex(a,c,b);
        }
        void Quad(int a,int b,int c,int e) { T(a,b,c); T(a,c,e); }
        for(int axis=0;axis<3;axis++)
        {
            int u=(axis+1)%3,v=(axis+2)%3,bit=1<<axis;
            for(int i=0;i<8;i++)
            {
                if ((i&bit)==0)
                    Quad(Index(i,u),Index(i,v),Index(i|bit,v),Index(i|bit,u));
                if (i==0 || i==bit)
                    Quad(Index(i,axis),Index(i|(1<<u),axis),Index(i^(7-bit),axis),Index(i|(1<<v),axis));
            }
        }
        for(int i=0;i<8;i++) T(Index(i,0),Index(i,1),Index(i,2));
    }

    // Individual folded corollas with a sunlit lip and a recessed, warm centre.
    // The ten petal variations use the same random stream as the old bud.
    void Flower(V p,float r,int c,float angle)
    {
        V n=P(.56f*M.Sin(angle),.78f+.27f*M.Cos(2*angle),-.54f+.43f*M.Cos(angle)).normalized;
        V a=V.Cross(n,Y).normalized,b=V.Cross(n,a);
        V Ray(float t)=>a*M.Cos(t)+b*M.Sin(t);
        V core=p+n*(.17f*r);
        for(int j=0;j<5;j++)
        {
            float t=angle+j*Tau/5;
            V l=Ray(t-Tau/10),m=Ray(t),u=Ray(t+Tau/10);
            float edge=Rand(.82f,1.075f);
            V left=p+(l*.568f+n*.177f)*r;
            V right=p+(u*.568f+n*.177f)*r;
            V tip=p+(m*edge+n*Rand(.19f,.39f))*r;
            V inner=p+.30f*r*l,next=p+.30f*r*u;
            Tri(core,inner,next,0xFFC354,Lamp);
            Face(inner,left,tip,next,c,Matte,.84f,1.16f);
            Tri(next,tip,right,Tone(c,1.04f));
        }
    }

    void Sprig(V root,float length,float yaw,int tint)
    {
        V n=P(M.Cos(yaw),0,M.Sin(yaw));
        for(int j=-1;j<=1;j++)
        {
            V direction=Q.AngleAxis(43*j,Y)*n;
            V tip=root+length*(.77f*direction+Y*(j==0?1:.54f));
            V width=V.Cross(Y,direction)*(.204f*length);
            V ridge=V.Lerp(root,tip,.52f)+Y*(.154f*length);
            V waist=V.Lerp(root,tip,.49f);
            Face(waist+width,tip,ridge,root,tint,Leaf,.72f,1.08f);
            Face(waist-width,root,ridge,tip,Tone(tint,.88f),Leaf,.79f,1.16f);
        }
    }

    // A continuous tube in the XY plane. The four contrasting wraps are
    // vertex colours, so no extra renderers or overlapping straps are needed.
    void BandedRing(V center,float radius,float thickness,int body,int accent,int kind=Matte)
    {
        const int count=32, sides=8;
        int first=points.Count;
        for(int j=0;j<count;j++)
        {
            float angle=j*Tau/count;
            V outward=P(M.Cos(angle),M.Sin(angle),0);
            int tint=(j+1)%8<=2?accent:body;
            for(int k=0;k<sides;k++)
            {
                float section=k*Tau/sides;
                V n=outward*M.Cos(section)+Z*M.Sin(section);
                Vertex(center+outward*radius+thickness*n,n,tint,kind,1);
                int a=first+j*sides,b=first+((j+1)%count)*sides,m=(k+1)%sides;
                TriIndex(a+k,b+k,b+m);
                TriIndex(b+m,a+m,a+k);
            }
        }
    }

    // A small shuttle relief reused on pennants, banners, and equipment.
    void ShuttleMark(float x,float y,float z,float size,float tilt,int feathers,int band)
    {
        At(P(x,y,z),Q.Euler(0,0,tilt),()=>
        {
            Oval(0,-.356f,0,.164f,.161f,.077f,feathers,Matte,10,5);
            Box(0,-.245f,-.008f,.331f,.075f,.164f,band);
            for(int j=-2;j<=2;j++)
            {
                V foot=P(.064f*j,-.214f,0),peak=P(.209f*j,.457f-.031f*M.Abs(j),0);
                V shaft=peak-foot;
                V shoulder=P(.083f,-.022f*j,0);
                V center=foot+shaft*.79f;
                Face(foot,center-shoulder,peak,center+shoulder,feathers,Matte,.9f,1.15f);
                Tri(center-shoulder,center+Y*.04f-Z*.031f,peak,Tone(feathers,.9f));
            }
        },size);
    }
}
