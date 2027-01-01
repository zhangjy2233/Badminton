using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using M = UnityEngine.Mathf;

internal sealed partial class YMPlayLight
{
    // Rasterize heights from different sky directions once at import. Nearby
    // occluders darken recesses via the mesh's existing vertex lighting channel.
    // The sun depth goes into the remaining A channel for per-pixel shadows.
    readonly byte[] depth = new byte[N*N];

    internal void Finish(List<Mesh> meshes,int number)
    {
        float roof=number==1?6.33f:number==5?5.84f:number==10?5.01f:float.PositiveInfinity;
        var vertices=new List<V>();
        var normals=new List<V>();
        var surfaces=new List<Vector2>();
        var faces=new List<int>();
        foreach (var mesh in meshes)
        {
            int start=vertices.Count;
            vertices.AddRange(mesh.vertices);
            normals.AddRange(mesh.normals);
            surfaces.AddRange(mesh.uv);
            var tris=mesh.triangles;
            for(int i=0;i<tris.Length;i+=3)
            {
                int a=start+tris[i],b=start+tris[i+1],c=start+tris[i+2];
                int kind=(int)surfaces[a].x;
                if (kind==5 || kind==7 || kind==6 || kind==11) continue;
                if (vertices[a].y>roof && vertices[b].y>roof && vertices[c].y>roof) continue;
                faces.Add(a);faces.Add(b);faces.Add(c);
            }
        }
        var screen=new V[vertices.Count];
        var field=new float[N*N];
        var amount=new float[vertices.Count];
        var weight=new float[vertices.Count];
        for(int k=0;k<=8;k++)
        {
            float t=k*.78539816f, slope=k%2==0?.78f:1.75f;
            float dx=k==8?.59f:M.Cos(t)*slope,dz=k==8?.39f:M.Sin(t)*slope;
            V sunDir=new V(-dx,1,-dz).normalized;
            System.Array.Clear(field,0,field.Length);
            for(int i=0;i<vertices.Count;i++)
            {
                V p=vertices[i];
                screen[i]=new V((p.x+dx*p.y)*(N/48f)+N*.5f-.5f,p.y,
                                (p.z+dz*p.y)*(N/48f)+N*.30f-.5f);
            }
            for(int i=0;i<faces.Count;i+=3)
                DrawHeight(screen[faces[i]],screen[faces[i+1]],screen[faces[i+2]],field);
            if (k==8) break;
            for(int i=0;i<screen.Length;i++)
            {
                V n=normals[i],s=screen[i];
                float facing=V.Dot(n,sunDir);
                if (facing<.23f) continue;
                int x=M.RoundToInt(s.x+(n.x+n.y*dx)*1.41f),z=M.RoundToInt(s.z+(n.z+n.y*dz)*1.41f);
                if (x<0 || x>=N || z<0 || z>=N)continue;
                float difference=field[z*N+x]-s.y;
                weight[i]+=facing;
                if (difference>.1f && difference<4.5f)
                    amount[i]+=facing*(1-difference/4.5f);
            }
        }
        for(int i=0;i<field.Length;i++) depth[i]=(byte)M.Clamp(M.RoundToInt(field[i]*14),0,255);
        int startIndex=0;
        foreach(var mesh in meshes)
        {
            Vector2[] uv=mesh.uv;
            for(int j=0;j<uv.Length;j++)
            {
                int k=startIndex+j,kind=(int)uv[j].x;
                if (kind==2 || kind==5 || kind==7 || kind==6 || kind==11)continue;
                float contact=M.Max(0,1-vertices[k].y*2.6f);
                float occlusion=amount[k]/M.Max(1,weight[k]);
                uv[j].y*=M.Max(.45f,1-.38f*occlusion-.16f*M.Min(1,contact));
            }
            mesh.uv=uv;
            startIndex+=uv.Length;
        }
    }

    static void DrawHeight(V a,V b,V c,float[] field)
    {
        int x0=M.Max(0,M.CeilToInt(M.Min(a.x,M.Min(b.x,c.x))));
        int x1=M.Min(N-1,M.FloorToInt(M.Max(a.x,M.Max(b.x,c.x))));
        int z0=M.Max(0,M.CeilToInt(M.Min(a.z,M.Min(b.z,c.z))));
        int z1=M.Min(N-1,M.FloorToInt(M.Max(a.z,M.Max(b.z,c.z))));
        if (x0>x1 || z0>z1) return;
        V e=b-a,f=c-a;
        float den=e.x*f.z-e.z*f.x;
        if (M.Abs(den)<.0001f) return;
        for(int i=z0;i<=z1;i++)
            for(int j=x0;j<=x1;j++)
            {
                float x=j-a.x,z=i-a.z;
                float u=(x*f.z-z*f.x)/den,v=(z*e.x-x*e.z)/den;
                if (u>=0 && v>=0 && u+v<=1)
                    field[N*i+j]=M.Max(field[N*i+j],a.y+u*e.y+v*f.y);
            }
    }
}
