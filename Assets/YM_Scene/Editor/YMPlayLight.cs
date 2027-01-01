using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using M = UnityEngine.Mathf;

// Court illumination only. R = contact occlusion, G = cast shadows, B = pools
// of artificial light, A = sun depth. No scenery, camera calibration or daylight photo is baked.
internal sealed partial class YMPlayLight
{
    const int N=512;
    const float Scale=N/32f;
    readonly float[] ao = new float[N*N], light = new float[N*N], sun = new float[N*N];
    static float U(float x) => (x+16)*Scale-.5f;

    public void Spot(Matrix4x4 pose, float x,float z,float rx,float rz,float strength,bool lamp)
    {
        V p=pose.MultiplyPoint3x4(new V(x,0,z));
        V a=pose.MultiplyVector(V.right*rx)*Scale, b=pose.MultiplyVector(V.forward*rz)*Scale;
        float xx=U(p.x), yy=U(p.z), r=M.Max(a.magnitude,b.magnitude);
        a/=a.sqrMagnitude; b/=b.sqrMagnitude;
        int x0=M.Max(0,M.FloorToInt(xx-r)), x1=M.Min(N-1,M.CeilToInt(xx+r));
        int y0=M.Max(0,M.FloorToInt(yy-r)), y1=M.Min(N-1,M.CeilToInt(yy+r));
        for(int j=y0;j<=y1;j++)
            for(int i=x0;i<=x1;i++)
            {
                float u=(i-xx)*a.x+(j-yy)*a.z, v=(i-xx)*b.x+(j-yy)*b.z;
                float t=M.Max(0,1-u*u-v*v);
                int k=j*N+i;
                if (lamp) light[k]=M.Min(1,light[k]+t*t*strength);
                else ao[k]=M.Max(ao[k],t*t*strength);
            }
    }

    static Vector2 Sun(V p) => new Vector2(U(p.x+.59f*p.y),U(p.z+.39f*p.y));

    public void Project(List<V> points, List<int> triangles)
    {
        var uv=new Vector2[points.Count];
        for(int j=0;j<points.Count;j++) uv[j]=Sun(points[j]);
        for (int i=0;i<triangles.Count;i+=3)
        {
            Vector2 a=uv[triangles[i]],b=uv[triangles[i+1]],c=uv[triangles[i+2]];
            int loX=M.Max(0,M.CeilToInt(M.Min(a.x,M.Min(b.x,c.x))));
            int hiX=M.Min(N-1,M.FloorToInt(M.Max(a.x,M.Max(b.x,c.x))));
            int loY=M.Max(0,M.CeilToInt(M.Min(a.y,M.Min(b.y,c.y))));
            int hiY=M.Min(N-1,M.FloorToInt(M.Max(a.y,M.Max(b.y,c.y))));
            if (hiX<loX || hiY<loY) continue;
            Vector2 e=b-a,f=c-a;
            float den=e.x*f.y-e.y*f.x;
            if (M.Abs(den)<.0001f) continue;
            for(int j=loY;j<=hiY;j++)
                for(int k=loX;k<=hiX;k++)
                {
                    float x=k-a.x,y=j-a.y;
                    float u=(x*f.y-y*f.x)/den,v=(y*e.x-x*e.y)/den;
                    if (u>=0 && v>=0 && u+v<=1) sun[j*N+k]=1;
                }
        }
    }

    static void Blur(float[] input,float[] output,int step)
    {
        for (int i=2*step;i<input.Length-2*step;i++)
            output[i]=(input[i-2*step]+4*input[i-step]+6*input[i]+4*input[i+step]+input[i+2*step])*(1f/16);
    }

    public Texture2D Bake()
    {
        var buf=new float[N*N];
        Blur(sun,buf,1);
        Blur(buf,sun,N);
        var pixels = new Color32[N*N];
        for (int i=0;i<pixels.Length;i++)
        {
            int x=i%N,y=i/N;
            float fade=M.Clamp01(M.Min(M.Min(x,N-1-x),M.Min(y,N-1-y))/24f);
            pixels[i]=new Color32((byte)(255*fade*ao[i]),(byte)(255*fade*sun[i]),
                (byte)(255*fade*light[i]),depth[i]);
        }
        var tex=new Texture2D(N,N,TextureFormat.RGBA32,true,true)
            { name="PlayLight", filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Clamp };
        tex.SetPixels32(pixels);
        tex.Apply(true,false);
        return tex;
    }
}

