using System.Numerics;
using System.Runtime.InteropServices;
using V = System.Numerics.Vector3;

namespace Ncma.WindowTest;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Vertex(V Position, V Normal, Vector2 Uv, Vector4 Color);

// An original, deterministic scene. All geometry is generated once and submitted as a single batch.
internal sealed class Island
{
    private readonly List<Vertex> vertices = [];
    private readonly Random random = new(15);
    private const int Ink = 0x212337, Red = 0xd23c2c, Ivory = 0xffe6bc, Gold = 0xffc552;

    private void Face(V a,V b,V c,V outward,int rgb,bool emissive=false)
    {
        var n = V.Cross(b-a,c-a);
        if (n.LengthSquared()<1e-11f) return;
        n = V.Normalize(n);
        if (V.Dot(n,outward)<0) n = -n;
        var tint = new Vector4((rgb>>16)/255f, ((rgb>>8)&255)/255f, (rgb&255)/255f, emissive ? 1 : 0);
        vertices.Add(new(a,n,default,tint));
        vertices.Add(new(b,n,default,tint));
        vertices.Add(new(c,n,default,tint));
    }

    private void Quad(V a,V b,V c,V d,V outward,int rgb,bool emissive=false)
    {
        Face(a,b,c,outward,rgb,emissive);
        Face(a,c,d,outward,rgb,emissive);
    }

    private static V Ring(float angle) => new(MathF.Cos(angle),0,MathF.Sin(angle));

    private void Cone(V p,float r,float top,float height,int rgb,int sides=12,bool emissive=false)
    {
        var q = p + V.UnitY*height;
        for (int i=0;i<sides;++i)
        {
            var a = Ring(i*MathF.Tau/sides);
            var b = Ring((i+1)*MathF.Tau/sides);
            Quad(p+a*r,p+b*r,q+b*top,q+a*top,a+b,rgb,emissive);
            Face(q,q+a*top,q+b*top,V.UnitY,rgb,emissive);
            Face(p,p+a*r,p+b*r,-V.UnitY,rgb,emissive);
        }
    }

    private void Box(V p,float w,float h,float d,int rgb,bool emissive=false)
    {
        var x = new V(w/2,0,0);
        var y = new V(0,h/2,0);
        var z = new V(0,0,d/2);
        void Sides(V a,V b,V c)
        {
            foreach (int sign in new[]{-1,1})
            {
                var q = p+sign*c;
                Quad(q-a-b,q+a-b,q+a+b,q-a+b,sign*c,rgb,emissive);
            }
        }
        Sides(x,y,z);
        Sides(y,z,x);
        Sides(z,x,y);
    }

    private void Beacon()
    {
        var center = new V(.42f,0,-.20f);
        void Band(float y,float r,float top,float h,int color,bool light=false) =>
            Cone(center+V.UnitY*y,r,top,h,color,16,light);
        Band(.80f,.91f,.87f,.28f,Ink);
        Band(1.08f,.79f,.72f,.60f,Ivory);
        Band(1.68f,.72f,.65f,.66f,Red);
        Band(2.34f,.65f,.57f,.68f,Ivory);
        Band(3.02f,.57f,.49f,.68f,Red);
        Band(3.70f,.49f,.44f,.47f,Ivory);
        Band(4.17f,.47f,.70f,.20f,Ink);
        Band(4.37f,.76f,.76f,.095f,0x383040);
        Band(4.465f,.46f,.46f,.16f,Red);
        Band(4.625f,.422f,.422f,.54f,Gold,true);
        Band(4.72f,.427f,.427f,.32f,0xfff5b0,true);
        Band(5.16f,.58f,.58f,.09f,Ink);
        Band(5.25f,.59f,.09f,.38f,Red);
        Band(5.63f,.088f,.025f,.32f,Ink);
        Band(5.94f,.056f,.035f,.07f,Gold,true);
        for (int i=0;i<12;++i)
        {
            var dir=Ring(MathF.Tau*i/12);
            Cone(center+.703f*dir+4.46f*V.UnitY,.016f,.016f,.28f,Ink,5);
            if (i%2==0) Cone(center+.427f*dir+4.61f*V.UnitY,.034f,.034f,.56f,Ink,6);
            var next=Ring(MathF.Tau*(i+1)/12);
            V a=center+.71f*dir+4.72f*V.UnitY,b=center+.71f*next+4.72f*V.UnitY;
            Quad(a,b,b+.032f*V.UnitY,a+.032f*V.UnitY,dir,Ink);
        }
        Box(center+new V(0,1.38f,.776f),.31f,.62f,.092f,Ink);
        for(int i=0;i<4;++i)
        {
            var axis=Ring(i*MathF.PI/2);
            var w=new V(.084f,0,.084f)-V.Abs(axis)*.066f;
            foreach (var y in new[]{2.68f,3.91f})
            {
                var p=center+y*V.UnitY+axis*(y<3?.61f:.47f);
                Box(p,w.X+.064f,.25f,w.Z+.064f,Ink);
                Box(p+.041f*axis,w.X,.18f,w.Z,Gold,true);
            }
        }
    }

    private void Cottage()
    {
        V c=new(-1.17f,.91f,.58f);
        Box(c+new V(0,.39f,0),1.36f,.78f,1.04f,0xffcb90);
        foreach(int sign in new[]{-1,1})
        {
            V a=c+new V(0,1.28f,-.65f),b=c+new V(sign*.83f,.71f,-.65f);
            V z=new(0,0,1.30f);
            Quad(a,b,b+z,a+z,V.UnitY,0xab352b);
            V front=c+new V(0,.78f,sign*.52f);
            Face(front-.68f*V.UnitX,front+.68f*V.UnitX,front+.48f*V.UnitY,V.UnitZ*sign,0xe8975e);
            Box(c+new V(sign*.37f,.45f,.53f),.25f,.29f,.06f,Ink);
            Box(c+new V(sign*.37f,.45f,.57f),.18f,.22f,.04f,Gold,true);
            Box(c+new V(sign*.37f,.45f,.60f),.021f,.23f,.01f,Ink);
        }
        Box(c+new V(0,.28f,.55f),.26f,.56f,.08f,0x522f35);
        Box(c+new V(-.43f,1.16f,-.12f),.18f,.62f,.21f,Ink);
        Box(c+new V(-.43f,1.47f,-.12f),.24f,.09f,.26f,Red);
        for(int i=0;i<6;++i)
            Box(c+new V(.11f*i,.021f,.67f+.184f*i),.42f,.032f,.14f,0xd8a478);
    }

    private void Pine(V p,float h)
    {
        Cone(p,.054f,.04f,.57f*h,0x412b32,5);
        Cone(p+.16f*h*V.UnitY,.26f*h,.014f,.56f*h,0x103b40,7);
        Cone(p+.39f*h*V.UnitY,.217f*h,.012f,.49f*h,0x145051,7);
        Cone(p+.60f*h*V.UnitY,.156f*h,0,.43f*h,0x207067,7);
    }

    internal Vertex[] Create()
    {
        Beacon();
        Cottage();
        Pine(new(-2.27f,.78f,.04f),1.55f);
        Pine(new(-1.93f,.82f,-.57f),2.04f);
        Pine(new(-2.70f,.71f,.3f),1.02f);
        Pine(new(1.7f,.9f,.22f),1.81f);
        Pine(new(2.15f,.87f,.35f),1.39f);
        Pine(new(2.54f,.72f,.20f),.92f);
        Pine(new(1.25f,.84f,-1.21f),1.22f);
        Cone(new(0,-.65f,0),3.68f,2.78f,1.49f,0x44374a,19);
        Cone(new(0,.77f,0),2.87f,2.4f,.16f,0x557447,19);
        int[] rock={0x43364d,0x615063,0x373248,0x745b62,0x514259};
        for(int i=0;i<60;++i)
        {
            var dir=Ring(MathF.Tau*i/60);
            float r=.18f+.43f*random.NextSingle();
            float dist=2.69f+1.05f*random.NextSingle();
            float h=.18f+(3.8f-dist)*.67f+.19f*random.NextSingle();
            var p=dir*dist;
            Cone(p-.31f*V.UnitY,r,r*.69f,h+.31f,rock[i%rock.Length],5+i%3);
            if(i%4==0) Cone(p+V.UnitY*h,r*.69f,r*.25f,.13f,0xb58239,6);
        }
        for(int i=0;i<30;++i)
        {
            var p=Ring(MathF.Tau*random.NextSingle())*(4+random.NextSingle()*1.52f);
            float r=.08f+.32f*random.NextSingle();
            Cone(p-.13f*V.UnitY,r,.53f*r,.13f+r*.70f,rock[i%rock.Length],5);
        }
        return vertices.ToArray();
    }
}
