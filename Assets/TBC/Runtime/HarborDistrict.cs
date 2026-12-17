using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Fictionalized waterfront extension. Coordinates here are authored gameplay space,
    // NOT new geographic survey data. The original Edison dataset remains independent.
    public sealed class HarborDistrict : System.IDisposable
    {
        public static readonly Vector3 Depot=new Vector3(65,0,-42);
        public static readonly Vector3 Drop=new Vector3(101,0,35);
        public static readonly Vector3 Return=new Vector3(96,0,-35);
        public static readonly Vector3 Repair=new Vector3(60,0,-42);
        public static readonly Vector3 Practice=new Vector3(91,0,2);
        readonly PreviewStage s;readonly DowntownArt a;readonly List<Mesh> meshes=new List<Mesh>();
        readonly Color asphalt=new Color(.15f,.17f,.19f),concrete=new Color(.53f,.56f,.55f),white=new Color(.83f,.84f,.78f),metal=new Color(.16f,.20f,.23f),red=new Color(.63f,.08f,.095f);
        public HarborDistrict(PreviewStage stage,DowntownArt art,List<Light> nightLights){
            s=stage;a=art;
            // East-west extensions touch existing asphalt at X=56. A new north/south route adds a full block.
            foreach(float z in new[]{-24f,24f}){
                a.Surface("Harbor connector road",new Vector3(79,.018f,z),new Vector3(46,.025f,12),asphalt,"asphalt",false,null,new Vector2(23,6));
                for(int x=58;x<101;x+=7)if(Mathf.Abs(x-72)>7)Stripe(new Vector3(x,.05f,z),new Vector3(3,.012f,.1f));
                foreach(float offset in new[]{-7.2f,7.2f})foreach(var seg in new[]{new Vector2(56,66),new Vector2(78,102)})
                    a.Surface("Harbor sidewalk",new Vector3((seg.x+seg.y)*.5f,.08f,z+offset),new Vector3(seg.y-seg.x,.16f,2.4f),concrete,"pavers",false);
            }
            a.Surface("Riverside avenue",new Vector3(72,.014f,0),new Vector3(12,.025f,112),asphalt,"asphalt",false,null,new Vector2(6,56));
            for(int z=-48;z<=48;z+=8)if(Mathf.Abs(Mathf.Abs(z)-24)>7)Stripe(new Vector3(72,.05f,z),new Vector3(.12f,.012f,3.1f));
            foreach(float offset in new[]{-7.2f,7.2f})foreach(var seg in new[]{new Vector2(-56,-30),new Vector2(-18,18),new Vector2(30,56)})
                a.Surface("Riverside sidewalk",new Vector3(72+offset,.08f,(seg.x+seg.y)*.5f),new Vector3(2.4f,.16f,seg.y-seg.x),concrete,"pavers",false);
            foreach(float z in new[]{-24f,24f})for(int i=0;i<7;i++){
                s.Box("Crosswalk",new Vector3(67.5f+i*1.5f,.06f,z-6.9f),new Vector3(.7f,.015f,1.7f),white,false);
                s.Box("Crosswalk",new Vector3(65.1f,.06f,z-4.5f+i*1.5f),new Vector3(1.7f,.015f,.7f),white,false);
            }
            a.StreetSign(new Vector3(64,0,32),"RIVERFRONT AVE","QUAY ST");
            a.StreetSign(new Vector3(80,0,-32),"RIVERFRONT AVE","HARBOR WAY");
            a.Storefront("HARBOR SUPPLY",new Vector3(59,0,2),12,6.7f,10,new Color(.48f,.29f,.23f),-90,3);
            a.Storefront("RIVERSIDE MARKET",new Vector3(89,0,-43),12,7,12,new Color(.64f,.66f,.59f),180,2);
            a.Storefront("MARINE WORKS",new Vector3(89,0,43),12,6,12,new Color(.53f,.33f,.23f),0,1);
            Garage();
            // Promenade is pedestrian-friendly and separated from the water by solid quay walls.
            a.Surface("Riverwalk",new Vector3(106,.07f,0),new Vector3(10,.14f,116),concrete,"pavers",false,null,new Vector2(5,58));
            s.Box("Quay coping",new Vector3(111.5f,.45f,0),new Vector3(1,.9f,118),concrete,true);
            var water=a.Surface("Blue river",new Vector3(136,-.28f,0),new Vector3(48,.10f,145),new Color(.105f,.31f,.40f),"glass",false,null,Vector2.one,.91f);
            // Water and ship are static scenery; no swimming or boat physics in this slice.
            for(int i=-6;i<=6;i++){
                float z=i*8.6f;
                s.Box("Water glint",new Vector3(123+(i%3)*10,-.215f,z),new Vector3(5+(i%4),.008f,.065f),new Color(.32f,.55f,.61f),false);
                s.Box("River guardrail post",new Vector3(110.8f,.75f,z),new Vector3(.10f,1.5f,.10f),metal,false);
                if(i<6){s.Box("River guardrail",new Vector3(110.8f,1.25f,z+4.3f),new Vector3(.09f,.075f,8.6f),metal,false);
                    s.Box("River guardrail lower",new Vector3(110.8f,.83f,z+4.3f),new Vector3(.065f,.06f,8.6f),metal,false);}
            }
            a.Surface("Riverfront park path",new Vector3(91,.04f,0),new Vector3(22,.08f,32),concrete,"pavers",false,null,new Vector2(11,16));
            for(int i=-2;i<=2;i++){
                a.Lamp(new Vector3(103,0,i*21),180);
                a.Details(new Vector3(104,0,i*21+4),90);
                if(i!=0)Tree(new Vector3(98,0,i*7));
            }
            for(int i=-1;i<=1;i++){
                var l=new GameObject("Quay night light").AddComponent<Light>();l.transform.SetParent(water.transform.parent,false);
                l.transform.position=new Vector3(105,4.3f,i*36);l.type=LightType.Point;l.range=9;l.intensity=2;l.color=new Color(.95f,.72f,.44f);l.enabled=false;nightLights.Add(l);
            }
            Ship();
            // Places for a simple first mission and a repeatable sparring/striking exercise.
            Sign("HARBOR DELIVERY",Depot+new Vector3(-1.2f,2,2),0,2.5f,.45f);
            Sign("RIVERWALK DROP",Drop+new Vector3(0,2,2),180,2.5f,.45f);
            Sign("PARK PRACTICE",Practice+new Vector3(0,2.1f,2),0,2.5f,.45f);
        }
        void Stripe(Vector3 p,Vector3 size)=>s.Box("Center marking",p,size,new Color(.94f,.72f,.26f),false);
        void Sign(string label,Vector3 p,float yaw,float width,float height,Transform parent=null){
            var sign=s.Sign(label,p,new Vector3(0,yaw,0),1,white,parent);
            var b=sign.GetComponent<Renderer>().localBounds.size;
            if(b.x>.001f&&b.y>.001f)sign.transform.localScale=Vector3.one*Mathf.Min(width/b.x,height/b.y);
        }
        void Tree(Vector3 p){
            s.Part("Tree trunk",PrimitiveType.Cylinder,p+Vector3.up*1.4f,new Vector3(.24f,1.4f,.24f),new Color(.33f,.23f,.12f));
            s.Part("Tree foliage",PrimitiveType.Sphere,p+Vector3.up*3.1f,new Vector3(2.8f,3.5f,2.8f),new Color(.19f,.34f,.18f),false);
        }
        void Garage(){
            var r=s.Group("Open service garage",new Vector3(56,0,-42));
            a.Surface("Concrete service bay",new Vector3(2,.03f,0),new Vector3(10,.06f,10),concrete,"pavers",false,r);
            s.Box("Back wall",new Vector3(-3,2.1f,0),new Vector3(.35f,4.2f,10),metal,true,r);
            s.Box("North wall",new Vector3(1,2.1f,4.8f),new Vector3(8,4.2f,.35f),metal,true,r);
            s.Box("South wall",new Vector3(1,2.1f,-4.8f),new Vector3(8,4.2f,.35f),metal,true,r);
            s.Box("Roof",new Vector3(1,4.25f,0),new Vector3(8.8f,.3f,10.5f),new Color(.30f,.32f,.33f),true,r);
            s.Box("Fascia",new Vector3(5.4f,3.87f,0),new Vector3(.2f,.7f,10.2f),red,false,r);
            Sign("RIVER CITY AUTO SERVICE",new Vector3(5.53f,3.86f,0),-90,9,.5f,r);
            for(int i=-1;i<=1;i++)s.Box("Tool cabinet",new Vector3(-1.8f,.65f,i*2.7f),new Vector3(.75f,1.3f,1.4f),red,true,r);
            for(int i=-2;i<=2;i++)s.Box("Bay edge stripe",new Vector3(5.2f,.08f,i*1.8f),new Vector3(.23f,.015f,.8f),new Color(.94f,.76f,.23f),false,r);
        }
        void Ship(){
            var r=s.Group("Lightship-inspired waterfront silhouette",new Vector3(121,0,14));
            // Tapered cross-sections of a small museum-ship proxy, red hull and white deckhouse.
            float[] z={-10,-7,-3,3,7,12};float[] w={.25f,2,2.65f,2.6f,1.7f,.05f};
            var v=new Vector3[z.Length*4];for(int i=0;i<z.Length;i++){
                v[i*4]=new Vector3(-w[i],1.4f,z[i]);v[i*4+1]=new Vector3(w[i],1.4f,z[i]);
                v[i*4+2]=new Vector3(w[i]*.68f,-.52f,z[i]);v[i*4+3]=new Vector3(-w[i]*.68f,-.52f,z[i]);
            }
            var t=new List<int>();for(int i=0;i<z.Length-1;i++)for(int k=0;k<4;k++){int next=(k+1)%4,a0=i*4+k,b0=i*4+next,c0=(i+1)*4+k,d0=(i+1)*4+next;t.AddRange(new[]{a0,c0,b0,b0,c0,d0});}
            t.AddRange(new[]{0,1,2,0,2,3,20,22,21,20,23,22});
            var m=new Mesh{name="Lightship proxy hull"};m.vertices=v;m.triangles=t.ToArray();m.RecalculateNormals();m.RecalculateBounds();meshes.Add(m);
            var obj=s.Group("Hull",Vector3.zero,r);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=s.Paint(red);
            s.Box("Deckhouse",new Vector3(0,2.35f,.8f),new Vector3(3.6f,1.9f,7),white,false,r);
            s.Box("Deckhouse roof",new Vector3(0,3.37f,.8f),new Vector3(3.9f,.2f,7.3f),metal,false,r);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)s.Box("Cabin porthole",new Vector3(side*1.815f,2.65f,-1.8f+i*1.23f),new Vector3(.05f,.42f,.58f),metal,false,r);
            s.Part("Mast",PrimitiveType.Cylinder,new Vector3(0,4.2f,5.5f),new Vector3(.17f,2.75f,.17f),metal,false,r);
            s.Part("Signal lantern",PrimitiveType.Cylinder,new Vector3(0,7.05f,5.5f),new Vector3(.6f,.26f,.6f),new Color(.97f,.70f,.27f),false,r);
            s.Part("Funnel",PrimitiveType.Cylinder,new Vector3(0,4.1f,0),new Vector3(.65f,.78f,.65f),red,false,r);
            Sign("HURON",new Vector3(-2.66f,1.05f,0),90,4,.65f,r);
        }
        public void Dispose(){foreach(var m in meshes)if(m)Object.Destroy(m);}
    }
}
