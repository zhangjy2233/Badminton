using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using M = UnityEngine.Mathf;

// All construction takes place in the asset importer. A player receives ordinary
// meshes, never the generator, and keeps the same coordinate system as the court.
internal sealed partial class YMVenue
{
    const int Matte = 0, Glass = 1, Lamp = 2, Metal = 3, Leaf = 4, Water = 6,
              Stone = 8, Timber = 9, Snow = 10, Glow = 11;
    const float Tau = M.PI * 2;
    static readonly int[] Sides = { -1, 1 };
    static readonly V X = V.right, Y = V.up, Z = V.forward;
    readonly int id;
    readonly System.Random random;
    readonly List<V> points = new List<V>(), normals = new List<V>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<Vector2> data = new List<Vector2>();
    readonly List<int> indices = new List<int>();
    Matrix4x4 matrix = Matrix4x4.identity;
    readonly YMPlayLight lighting = new YMPlayLight();
    public readonly List<Mesh> Meshes = new List<Mesh>();
    public Texture2D PlayLight => lighting.Bake();

    public YMVenue(int number, int seed, int layoutOffset)
    {
        id = number;
        random = new System.Random(seed);
        // Old recipes shared their random stream with the removed sky meshes.
        // Start trees, windows and lanes at the same point as the approved art.
        for (int j=0;j<layoutOffset;j++) random.NextDouble();
    }

    public void Construct()
    {
        // Recess the stands to keep the roof and trusses visible at the normal
        // match pitch. The shared floor, posts and all gameplay use real court units.
        switch (id)
        {
            case 1: At(0,0,1.52f,0,SchoolGym,.92f); break;
            case 2: StreetCourt(); break;
            case 3: MaplePark(); break;
            case 4: Canal(); break;
            case 5: At(0,0,3.1f,0,LionHall,.89f); break;
            case 6: Campus(); break;
            case 7: LanternMarket(); break;
            case 8: ChangAn(); break;
            case 9: Riverside(); break;
            case 10: At(0,0,4.7f,0,Championship,.772f); break;
            case 11: Winter(); break;
            default: throw new ArgumentOutOfRangeException(nameof(id));
        }
        lighting.Finish(Meshes,id);
    }

    float Rand(float low, float high) => M.Lerp(low, high, (float)random.NextDouble());
    int Pick(params int[] options) => options[random.Next(options.Length)];
    static V P(float x, float y, float z) => new V(x, y, z);
    static int Tone(int rgb, float value)
    {
        int Channel(int shift) => M.Clamp(M.RoundToInt(((rgb >> shift) & 255) * value), 0, 255);
        return Channel(16) << 16 | Channel(8) << 8 | Channel(0);
    }
    static Color32 Paint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    void At(V position, Q turn, Action make, float scale = 1)
    {
        Matrix4x4 old = matrix;
        matrix *= Matrix4x4.TRS(position, turn, V.one * scale);
        try { make(); } finally { matrix = old; }
    }
    void At(float x, float y, float z, float yaw, Action make, float scale = 1)
        => At(P(x,y,z), Q.Euler(0,yaw,0), make, scale);

    // Keep independent, named mesh groups so artists can move the stands, gate,
    // surrounding houses or trees directly in the venue prefab.
    void Group(string name, Action make, bool shadow = false)
    {
        if (points.Count != 0) throw new InvalidOperationException("Nested geometry group " + name);
        make();
        if (points.Count == 0) throw new InvalidOperationException("Empty geometry group " + name);
        // Fail the import at the offending section, before persisting a broken
        // mesh or attempting to rasterize invalid coordinates into light maps.
        for (int i=0;i<points.Count;i++)
        {
            if (!(points[i].sqrMagnitude<1e8f) || !(normals[i].sqrMagnitude>.95f))
                throw new InvalidOperationException($"Invalid vertex {i} in {id}/{name}: {points[i]} {normals[i]}");
        }
        var mesh = new Mesh { name = name };
        if (points.Count > 65534) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, data);
        mesh.SetTriangles(indices, 0, true);
        if (shadow) lighting.Project(points, indices);
        Meshes.Add(mesh);
        points.Clear(); normals.Clear(); colors.Clear(); data.Clear(); indices.Clear();
    }

    void Shade(float x, float z, float rx, float rz, float strength = .4f, bool light = false)
        => lighting.Spot(matrix, x,z,rx,rz,strength,light);

    void Vertex(V p, V normal, int color, int surface, float value)
    {
        points.Add(matrix.MultiplyPoint3x4(p));
        normals.Add(matrix.MultiplyVector(normal).normalized);
        colors.Add(Paint(color));
        data.Add(new Vector2(surface, value));
    }
    void TriIndex(int a, int b, int c)
    {
        indices.Add(a); indices.Add(b); indices.Add(c);
    }
    void Face(V a,V b,V c,V d,int color,int kind = Matte,float low = 1, float high = 1)
    {
        V n = V.Cross(b-a,c-a).normalized;
        int k = points.Count;
        Vertex(a,n,color,kind,low);
        Vertex(b,n,color,kind,high);
        Vertex(c,n,color,kind,high);
        Vertex(d,n,color,kind,low);
        TriIndex(k,k+1,k+2); TriIndex(k,k+2,k+3);
    }
    void Tri(V a,V b,V c,int color,int kind = Matte)
    {
        V n = V.Cross(b-a,c-a).normalized;
        int k = points.Count;
        Vertex(a,n,color,kind,1);
        Vertex(b,n,color,kind,1);
        Vertex(c,n,color,kind,1);
        TriIndex(k,k+1,k+2);
    }
    void Box(float x, float y, float z, float w, float h, float d, int color, int kind = Matte)
    {
        V a=P(x-w*.5f,y-h*.5f,z-d*.5f), b=a+X*w, c=b+Z*d, f=a+Z*d, u=Y*h;
        float ao = kind==Lamp || kind==Glow ? 1 : M.Lerp(.96f,.83f,M.Clamp01(h*.55f));
        Face(a,a+u,b+u,b,color,kind,ao,1.02f);
        Face(b,b+u,c+u,c,color,kind,ao,1.02f);
        Face(c,c+u,f+u,f,color,kind,ao,1.02f);
        Face(f,f+u,a+u,a,color,kind,ao,1.02f);
        Face(a+u,f+u,c+u,b+u,color,kind);
        Face(a,b,c,f,color,kind);
    }

    void Bar(V a,V b,float w,float h,int color,int kind = Matte)
    {
        V dir=b-a;
        if (dir.sqrMagnitude < .000001f) return;
        V up = M.Abs(dir.normalized.y)>.999f ? Z : Y;
        At((a+b)*.5f,Q.LookRotation(dir,up),()=>Box(0,0,0,w,h,dir.magnitude,color,kind));
    }

    // A tapered, capped cylinder on an arbitrary axis.
    void Rod(V a, V b, float r, int color, int n = 8, int kind = Matte, float end = -1, bool caps = true)
    {
        V v=b-a;
        float len=v.magnitude;
        if (len<.0001f) return;
        end=end<0?r:end;
        V dir=v/len, right=V.Cross(dir,M.Abs(dir.y)>.97f ? Z:Y).normalized, side=V.Cross(dir,right);
        int k=points.Count;
        for (int j=0;j<n;j++)
        {
            float t=j*Tau/n;
            V ray=right*M.Cos(t)+side*M.Sin(t), normal=(ray+dir*((r-end)/len)).normalized;
            Vertex(a+ray*r,normal,color,kind,.93f);
            Vertex(b+ray*end,normal,color,kind,1);
        }
        // Give large visible end caps their own flat normals. Small rods
        // keep the shared vertices to limit memory in railings and canopies.
        int startCap=k, endCap=k+1, stride=2;
        if (caps && n>=8 && M.Max(r,end)>.125f)
        {
            stride=1;
            startCap=points.Count;
            if (r>.00001f)
                for (int j=0;j<n;j++)
                {
                    float t=j*Tau/n;
                    Vertex(a+(right*M.Cos(t)+side*M.Sin(t))*r,-dir,color,kind,.93f);
                }
            endCap=points.Count;
            if (end>.00001f)
                for (int j=0;j<n;j++)
                {
                    float t=j*Tau/n;
                    Vertex(b+(right*M.Cos(t)+side*M.Sin(t))*end,dir,color,kind,1);
                }
        }
        for (int j=0;j<n;j++)
        {
            int p=k+j*2,q=k+((j+1)%n)*2;
            TriIndex(p,q,p+1);
            if (end>.00001f) TriIndex(q,q+1,p+1);
            if (!caps || j==0 || j==n-1) continue;
            if (r>.00001f) TriIndex(startCap,startCap+(j+1)*stride,startCap+j*stride);
            if (end>.00001f) TriIndex(endCap,endCap+j*stride,endCap+(j+1)*stride);
        }
    }
    void Pole(float x, float bottom, float z, float radius, float height, int color,
              int n=10, int kind=Matte, float end=-1)
        => Rod(P(x,bottom,z),P(x,bottom+height,z),radius,color,n,kind,end);

    // UV ellipsoid with shared vertices and true ellipsoidal normals. Use a
    // controlled irregular outline only for vegetation, rocks and snowdrifts.
    void Oval(float x,float y,float z,float rx,float ry,float rz,int color,
              int kind=Matte,int n=10,int m=6,float rough=0)
    {
        V origin=P(x,y,z);
        int bottom=points.Count;
        Vertex(origin-Y*ry,-Y,color,kind,.78f);
        for(int i=1;i<m;i++)
        {
            float v=M.PI*i/m, sy=-M.Cos(v), rad=M.Sin(v);
            for(int j=0;j<n;j++)
            {
                float u=Tau*(j+(i%2)*.32f)/n, sx=rad*M.Cos(u),sz=rad*M.Sin(u);
                float f=rough>0 ? Rand(1-rough,1+rough) : 1;
                V offset=P(rx*sx,ry*sy,rz*sz)*f;
                V normal=P(sx/rx,sy/ry,sz/rz).normalized;
                Vertex(origin+offset,normal,color,kind,(.94f+sy*.13f)*M.Lerp(1,f,.65f));
            }
        }
        int top=points.Count;
        Vertex(origin+Y*ry,Y,color,kind,1.06f);
        for(int j=0;j<n;j++)
        {
            int a=bottom+1+j,b=bottom+1+(j+1)%n;
            TriIndex(bottom,a,b);
            for(int i=1;i<m-1;i++,a+=n,b+=n)
            {
                TriIndex(a,a+n,b); TriIndex(b,a+n,b+n);
            }
            TriIndex(a,top,b);
        }
    }

    // Connect adjacent rings of a continuous tube without internal end caps.
    void RingStrip(int a,int b,int sides)
    {
        for(int k=0;k<sides;k++)
        {
            int next=(k+1)%sides;
            TriIndex(a+k,b+k,b+next);
            TriIndex(b+next,a+next,a+k);
        }
    }

    void Hoop(V center,float radius,float width,int color,int kind=Metal,int n=18)
        => BandedRing(center,radius,width,color,color,kind,n,6);

    void Cable(V a, V b, float dip, float radius, int color, int count=12)
    {
        const int sides=5;
        int first=points.Count;
        V span=b-a, across=V.Cross(span,Y).normalized;
        if(across.sqrMagnitude<.5f)
        {
            Rod(a,b,radius,color,sides);
            return;
        }
        // A hanging cable lies in a vertical plane. Its binormal stays fixed,
        // even when the end points have different heights.
        for(int i=0;i<=count;i++)
        {
            float t=(float)i/count;
            V p=V.Lerp(a,b,t)-Y*(4*t*(1-t)*dip);
            V tangent=(span-Y*(4*dip*(1-2*t))).normalized;
            V up=V.Cross(across,tangent);
            int ring=points.Count;
            for(int k=0;k<sides;k++)
            {
                float angle=Tau*k/sides;
                V normal=across*M.Cos(angle)+up*M.Sin(angle);
                Vertex(p+radius*normal,normal,color,Matte,1);
            }
            if(i>0) RingStrip(ring-sides,ring,sides);
        }
        int last=first+count*sides;
        for(int k=1;k<sides-1;k++)
        {
            TriIndex(first,first+k,first+k+1);
            TriIndex(last,last+k+1,last+k);
        }
    }
}

