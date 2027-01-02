using UnityEngine;

namespace TBC.Preview
{
    // Fictional gameplay blocks inspired by the Port Huron shoreline, not surveyed coordinates.
    public sealed class NorthDistrict
    {
        public const float North=151;
        public static readonly Vector3 Lighthouse=new Vector3(88,0,127),Park=new Vector3(0,0,101),
            Hospital=new Vector3(-79,0,112),Airport=new Vector3(-113,0,121);
        readonly PreviewStage s;readonly DowntownArt a;
        readonly Color road=new Color(.15f,.17f,.19f),stone=new Color(.59f,.61f,.60f),steel=new Color(.28f,.33f,.36f),green=new Color(.20f,.32f,.20f);
        public NorthDistrict(PreviewStage stage,DowntownArt art){
            s=stage;a=art;
            a.Surface("North district terrain",new Vector3(-6,-.30f,106),new Vector3(242,.60f,90),green,"grass",true,null,new Vector2(60,22));
            foreach(float x in new[]{-102f,-24f,24f,72f}){
                Road(new Vector3(x,.018f,102),new Vector3(12,.03f,92),false);
                for(int z=65;z<145;z+=10)if(Mathf.Abs(z-101)>8)Stripe(new Vector3(x,.053f,z),new Vector3(.12f,.012f,3.4f));
                foreach(float offset in new[]{-7.2f,7.2f})a.Surface("North sidewalk",new Vector3(x+offset,.08f,102),new Vector3(2.4f,.16f,92),stone,"pavers",false);
                a.StreetSign(new Vector3(x+7.5f,0,109),"NORTH SHORE","PINE GROVE");
            }
            Road(new Vector3(-15,.023f,101),new Vector3(186,.03f,12),true);
            for(int x=-98;x<79;x+=9)if(Mathf.Abs(x+24)>8&&Mathf.Abs(x-24)>8&&Mathf.Abs(x-72)>8)Stripe(new Vector3(x,.06f,101),new Vector3(3.4f,.012f,.12f));
            a.Storefront("BLUE WATER HEALTH",Hospital+new Vector3(0,0,11),24,10,14,new Color(.69f,.72f,.71f),0,0);
            a.Storefront("NORTH SHORE MARKET",new Vector3(-56,0,83),18,6,15,new Color(.63f,.40f,.26f),180,2);
            a.Storefront("PORTSIDE INN",new Vector3(-55,0,132),18,13,15,new Color(.72f,.64f,.49f),0,1);
            a.Storefront("MARINE CAFE",new Vector3(48,0,81),16,6,13,new Color(.71f,.66f,.57f),180,3);
            a.Storefront("LAKESIDE WORKSHOP",new Vector3(48,0,130),16,7,13,new Color(.49f,.30f,.24f),0,2);
            a.Surface("Pine Grove park promenade",new Vector3(0,.04f,78),new Vector3(30,.08f,26),stone,"pavers",false);
            a.Surface("Park central path",new Vector3(0,.04f,125),new Vector3(4,.08f,33),stone,"pavers",false);
            for(int i=0;i<7;i++){
                foreach(float x in new[]{-10f,10f})Tree(new Vector3(x,0,113+i*5));
                if(i<4){a.Lamp(new Vector3(-34,0,68+i*23),0);a.Lamp(new Vector3(32,0,68+i*23),180);}
            }
            a.Surface("North heli landing field",Airport+Vector3.up*.045f,new Vector3(15,.09f,16),road,"asphalt",false);
            foreach(float x in new[]{-1.2f,1.2f})s.Box("Landing H",Airport+new Vector3(x,.12f,0),new Vector3(.4f,.02f,3.5f),Color.white,false);
            s.Box("Landing H crossbar",Airport+Vector3.up*.12f,new Vector3(2.7f,.02f,.4f),Color.white,false);
            Beacon();
            a.Surface("Extended river",new Vector3(145,-.28f,103),new Vector3(67,.10f,115),new Color(.085f,.30f,.42f),"glass",false,null,Vector2.one,.92f);
            s.Box("Northern quay",new Vector3(111.5f,.45f,106),new Vector3(1,.9f,90),stone,true);
            Bridge(121,false);Bridge(137,true);
            s.Box("Northern boundary",new Vector3(-6,.65f,151),new Vector3(240,1.3f,.8f),stone,true);
            s.Box("Western boundary extension",new Vector3(PoplarDistrict.West,.65f,105),new Vector3(.8f,1.3f,92),stone,true);
            s.Box("Health recovery marker",Hospital+Vector3.up*.06f,new Vector3(2.3f,.08f,2.3f),new Color(.19f,.76f,.61f),false);
        }
        void Road(Vector3 p,Vector3 scale,bool eastWest)=>a.Surface("North connector asphalt",p,scale,road,"asphalt",false,null,new Vector2(scale.x*.5f,scale.z*.5f));
        void Stripe(Vector3 p,Vector3 scale)=>s.Box("North lane marking",p,scale,new Color(.93f,.73f,.26f),false);
        void Tree(Vector3 p){
            s.Part("Pine trunk",PrimitiveType.Cylinder,p+Vector3.up*1.3f,new Vector3(.3f,1.3f,.3f),new Color(.30f,.22f,.13f),true);
            for(int i=0;i<3;i++)s.Part("Pine foliage",PrimitiveType.Sphere,p+Vector3.up*(2.3f+i*.8f),new Vector3(2.8f-i*.6f,1.9f,2.8f-i*.6f),new Color(.13f+i*.035f,.29f+i*.035f,.17f),false);
        }
        void Beacon(){
            var root=s.Group("Lighthouse concept landmark",Lighthouse);
            s.Part("Lighthouse foundation",PrimitiveType.Cylinder,new Vector3(0,.35f,0),new Vector3(5,.35f,5),stone,true,root);
            s.Part("White tower",PrimitiveType.Cylinder,new Vector3(0,7.1f,0),new Vector3(3.3f,6.8f,3.3f),new Color(.85f,.83f,.76f),true,root);
            s.Part("Gallery",PrimitiveType.Cylinder,new Vector3(0,14,0),new Vector3(4.4f,.25f,4.4f),steel,false,root);
            a.Surface("Lantern glass",new Vector3(0,15.1f,0),new Vector3(2.7f,1.9f,2.7f),new Color(.36f,.70f,.80f),"glass",false,root,Vector2.one,.9f);
            s.Part("Lantern roof",PrimitiveType.Sphere,new Vector3(0,16.2f,0),new Vector3(3.8f,1.2f,3.8f),new Color(.25f,.12f,.10f),false,root);
        }
        // Separate adjacent truss and tied-arch concept spans; scenery, not drivable.
        void Beam(Vector3 a,Vector3 b,float width,Color color){
            var o=s.Box("Bridge steel", (a+b)*.5f,new Vector3(width,width,Vector3.Distance(a,b)),color,false);
            o.transform.rotation=Quaternion.LookRotation(b-a);
        }
        void Bridge(float z,bool arch){
            const float x0=112,x1=206,y=9;
            s.Box("Bridge deck",new Vector3((x0+x1)*.5f,y,z),new Vector3(x1-x0,1.1f,8.7f),road,false);
            foreach(float x in new[]{117f,159f,201f})s.Box("Bridge pier",new Vector3(x,3.7f,z),new Vector3(2.7f,10,6),stone,false);
            foreach(float side in new[]{-3.9f,3.9f}){
                Vector3 prev=Vector3.zero;
                for(int i=0;i<=12;i++){
                    float t=i/12f,x=Mathf.Lerp(x0,x1,t);
                    float h=arch?20*Mathf.Sin(t*Mathf.PI):Mathf.Min(15,Mathf.Min(t,1-t)*54);
                    var top=new Vector3(x,y+h,z+side);var low=new Vector3(x,y,z+side);
                    Beam(low,top+Vector3.up*.02f,.20f,steel);
                    if(i>0){Beam(prev,top,.45f,steel);if(!arch)Beam(new Vector3(Mathf.Lerp(x0,x1,(i-1)/12f),y,z+side),top,.24f,steel);}
                    prev=top;
                }
            }
        }
    }
}
