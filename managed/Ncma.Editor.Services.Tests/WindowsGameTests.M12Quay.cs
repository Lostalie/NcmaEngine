using System.Numerics;
using Ncma.Assets;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;

internal static partial class WindowsGameTests
{
    private sealed partial class Example
    {
        private static readonly Vector3 DockAmber = new(.3f,1.35f,0), DockMint = new(2.12f,1.35f,-.8f);
        private static readonly Vector3 YardAmber = new(-1.37f,1.35f,0), YardMint = new(1.28f,1.35f,-1.45f);

        // One block mesh supplies the pier, its skyline and the protective lamp frames.
        // The two lanterns themselves use the unmodified M11 model and distinct materials.
        private static void Quay(SceneDocument title, SceneDocument yard, Guid block, Guid materials,
            Guid slate, Guid steel, Guid blue, Guid red, Func<string,LinearColor,Guid> material)
        {
            Guid warm = material("Honey",new(1,.73f,.28f,1)), mint = material("Glass",new(.48f,.98f,.87f,1));
            Guid night = material("Night",new(.009f,.021f,.049f,1)), dusk = material("Dusk",new(.035f,.109f,.16f,1));
            Guid black = material("Iron",new(.007f,.012f,.021f,1));
            void Piece(SceneDocument scene,string name,Vector3 p,Vector3 size,Guid surface)
            {
                Guid id = scene.CreateObject(name);
                scene.SetComponent(id,TransformData.Identity with { Position=p,Scale=size });
                scene.SetComponent(id,new StaticMeshData(block,materials,true,false,uint.MaxValue));
                scene.SetComponent(id,new MaterialOverrideData(surface,true,.08f,.72f));
            }
            void Box(string name,Vector3 p,Vector3 size,Guid surface) => Piece(title,name,p,size,surface);
            void Lantern(SceneDocument scene,Vector3 p,Guid glow,string name)
            {
                Piece(scene,name+" glass",p+new Vector3(0,.842f,0),new(.609f,.465f,.609f),glow);
                Piece(scene,name+" base",p-new Vector3(0,1.315f,0),new(.86f,.07f,.86f),black);
                foreach (int x in new[] {-1,1})
                    foreach (int z in new[] {-1,1})
                        Piece(scene,$"{name} rim {x} {z}",p+new Vector3(x*.29f,.84f,z*.29f),new(.048f,.62f,.048f),steel);
            }
            Lantern(title,DockAmber,warm,"Warm");
            Lantern(title,DockMint,mint,"Cool");
            Lantern(yard,YardAmber,warm,"Warm");
            Lantern(yard,YardMint,mint,"Cool");

            Box("Dusk",new(0,5,-19),new(128,38,.3f),dusk);
            Box("Night",new(0,12.5f,-18.7f),new(128,14,.2f),night);
            Box("Water",new(0,-.86f,-10),new(96,.2f,28),dusk);
            for (int i=0;i<18;i++)
            {
                float h = 1.45f + (i*13%9)*.42f;
                float x = -22 + 2.15f*i;
                Box($"Pier {i}",new(x,h*.5f-.72f,-15-i%3),new(2.28f,h,2),i%3==0 ? steel : night);
                Box($"Window {i}",new(x,h-1.27f,-13.94f-i%3),new(1.3f,.09f,.14f),i%4==0 ? warm : blue);
                Box($"Ripple {i}",new(-10+i*.88f,-.73f,-4-(i*11%7)),new(.7f,.018f,.085f),i%3==0 ? mint : slate);
            }
            Box("Deck",new(0,-.18f,.6f),new(28,.36f,6.4f),slate);
            for (int i=0;i<10;i++) Box($"Join {i}",new(0,.004f,-2.4f+i*.62f),new(28,.006f,.019f),steel);
            Box("Edge",new(0,.007f,-2.3f),new(28,.009f,.095f),warm);
            Box("Rail",new(0,.63f,-2.55f),new(28,.08f,.1f),steel);
            for (int i=-4;i<=4;i++) Box($"Post {i}",new(i*1.6f,.35f,-2.55f),new(.08f,.7f,.08f),steel);
            Piece(yard,"West wing",new(-9.93f,3,.5f),new(.35f,6,18),dusk);
            Piece(yard,"East wing",new(9.93f,3,.5f),new(.35f,6,18),dusk);
            Piece(yard,"Upper wall",new(0,6,-8.4f),new(35,6,.35f),night);
            Piece(yard,"Signal",new(0,3.86f,-7.78f),new(22,.055f,.09f),dusk);
            Piece(yard,"Checkpoint stripe",new(0,.014f,0),new(2.28f,.009f,.115f),warm);
            Piece(yard,"Strike band",new(0,1.31f,-1.42f),new(.54f,.23f,.54f),warm);
            Piece(yard,"Target cap",new(0,1.81f,-1.42f),new(.55f,.06f,.55f),steel);
            for (int side=-1;side<=1;side+=2)
                for (int j=0;j<12;j++)
                    Piece(yard,$"Limit {side} {j}",new(side*2.21f,.018f,-4.19f+j*.78f),new(.22f,.01f,.10f),red);
        }
    }
}
