using UnityEngine;

namespace TBC.Preview
{
    // An ORIGINAL, fictionalized residential test block. It does not depict the real home.
    // The safehouse lot and its collision boundaries can be replaced with owner-authored geometry.
    public sealed class PoplarDistrict
    {
        public const float West=-126,East=114,South=-59,North=59;
        public static readonly Vector3 Safehouse=new Vector3(-87,0,-3);
        public static readonly Vector3 Helipad=new Vector3(-117,0,0);
        readonly PreviewStage s;readonly DowntownArt a;
        readonly Color asphalt=new Color(.19f,.20f,.21f),concrete=new Color(.65f,.64f,.59f),trim=new Color(.82f,.80f,.73f),roof=new Color(.17f,.19f,.21f),glass=new Color(.14f,.25f,.32f);
        public PoplarDistrict(PreviewStage stage,DowntownArt art){
            s=stage;a=art;
            foreach(float z in new[]{-24f,24f}){
                a.Surface("Residential connector",new Vector3(-82,.018f,z),new Vector3(52,.025f,12),asphalt,"asphalt",false,null,new Vector2(26,6));
                for(float x=-96;x<=-58;x+=8)s.Box("Residential center marking",new Vector3(x,.048f,z),new Vector3(3,.012f,.10f),new Color(.93f,.72f,.30f),false);
                foreach(float shift in new[]{-7.2f,7.2f})a.Surface("Residential sidewalk",new Vector3(-79,.08f,z+shift),new Vector3(46,.16f,2.4f),concrete,"pavers",false,null,new Vector2(23,1));
            }
            a.Surface("Poplar neighborhood street",new Vector3(-102,.02f,0),new Vector3(12,.027f,112),asphalt,"asphalt",false,null,new Vector2(6,56));
            foreach(float z in new[]{-44f,-12f,0f,12f,44f})s.Box("Dashed residential lane",new Vector3(-102,.05f,z),new Vector3(.10f,.012f,3),new Color(.94f,.74f,.30f),false);
            foreach(float x in new[]{-109.2f,-94.8f})foreach(var seg in new[]{new Vector2(-56,-30),new Vector2(-18,18),new Vector2(30,56)})
                a.Surface("Poplar sidewalk",new Vector3(x,.08f,(seg.x+seg.y)*.5f),new Vector3(2.4f,.16f,seg.y-seg.x),concrete,"pavers",false,null,new Vector2(1,(seg.y-seg.x)*.5f));
            a.StreetSign(new Vector3(-94,0,-32),"POPLAR ST","HARBOR WAY");
            a.StreetSign(new Vector3(-94,0,32),"POPLAR ST","QUAY ST");
            int i=0;var paints=new[]{new Color(.76f,.70f,.58f),new Color(.54f,.63f,.66f),new Color(.70f,.71f,.63f)};
            foreach(float z in new[]{-43f,0f,43f}){
                if(z!=0)House(new Vector3(-117,0,z),-90,paints[i%3],false);
                if(z!=0)House(new Vector3(-80,0,z),90,paints[(i+1)%3],false);
                a.Lamp(new Vector3(-94,0,z+5),180);i++;
            }
            House(new Vector3(-80,0,-5),90,new Color(.75f,.73f,.66f),true);
            Garage();
            LandingPad();
            s.Box("Safehouse pad",Safehouse+Vector3.up*.04f,new Vector3(2.2f,.05f,2.2f),new Color(.20f,.70f,.72f),false);
            var sign=s.Sign("CLEPTO'S SAFEHOUSE",new Vector3(-89,2,-3),new Vector3(0,-90,0),1,trim);
            sign.transform.localScale=Vector3.one*2.8f;
        }
        void House(Vector3 pos,float yaw,Color paint,bool safe){
            var root=s.Group(safe?"Clepto safehouse - concept lot":"Residential house",pos);root.localEulerAngles=Vector3.up*yaw;
            const float w=10,d=10,h=3.8f;
            a.Surface("House siding",new Vector3(0,h*.5f+.22f,0),new Vector3(w,h,d),paint,"siding",true,root,new Vector2(5,2));
            a.Surface("House foundation",new Vector3(0,.23f,0),new Vector3(w+.08f,.46f,d+.08f),concrete,"pavers",true,root,new Vector2(5,1));
            for(int side=-1;side<=1;side+=2){
                var panel=a.Surface("Sloping shingle roof",new Vector3(side*2.65f,4.97f,0),new Vector3(6.1f,.22f,d+.9f),roof,"roof",false,root,new Vector2(3,6));
                panel.transform.localEulerAngles=new Vector3(0,0,-side*23);
                foreach(float x in new[]{-2.8f,2.8f}){
                    s.Box("Window casing",new Vector3(x,2.05f,side*5.03f),new Vector3(1.78f,1.55f,.12f),trim,false,root);
                    s.Box("House glass",new Vector3(x,2.05f,side*5.11f),new Vector3(1.54f,1.30f,.035f),glass,false,root);
                    s.Box("Window frame",new Vector3(x,2.05f,side*5.14f),new Vector3(.06f,1.34f,.06f),trim,false,root);
                    s.Box("Window sill",new Vector3(x,1.25f,side*5.15f),new Vector3(1.85f,.12f,.26f),trim,false,root);
                }
            }
            s.Box("Door trim",new Vector3(0,1.55f,-5.04f),new Vector3(1.48f,2.60f,.12f),trim,false,root);
            s.Box("Front door",new Vector3(0,1.55f,-5.12f),new Vector3(1.25f,2.4f,.08f),new Color(.23f,.27f,.28f),false,root);
            s.Box("Porch",new Vector3(0,.20f,-6.1f),new Vector3(3.3f,.4f,2.1f),concrete,true,root);
            s.Box("Porch steps",new Vector3(0,.10f,-7.25f),new Vector3(2,.20f,1.0f),concrete,true,root);
            s.Box("Porch canopy",new Vector3(0,2.85f,-6.1f),new Vector3(3.5f,.18f,2.3f),roof,false,root);
            foreach(float x in new[]{-1.5f,1.5f})s.Box("Porch post",new Vector3(x,1.54f,-7f),new Vector3(.11f,2.65f,.11f),trim,true,root);
        }
        void LandingPad(){
            a.Surface("Helipad",Helipad+Vector3.up*.06f,new Vector3(14,.12f,15),asphalt,"asphalt",false,null,new Vector2(7,7));
            var yellow=new Color(.92f,.75f,.24f);
            for(int side=-1;side<=1;side+=2){
                s.Box("Helipad border",Helipad+new Vector3(side*6.5f,.13f,0),new Vector3(.17f,.016f,14),yellow,false);
                s.Box("Helipad border",Helipad+new Vector3(0,.13f,side*7),new Vector3(13,.016f,.17f),yellow,false);
                s.Box("H marking",Helipad+new Vector3(side*1.1f,.13f,0),new Vector3(.42f,.02f,3.4f),Color.white,false);
            }
            s.Box("H crossbar",Helipad+new Vector3(0,.13f,0),new Vector3(2.4f,.02f,.42f),Color.white,false);
            var prefab=Resources.Load<GameObject>("Vehicles/Helicopter");
            if(prefab){
                var root=s.Group("Parked legacy helicopter - visual preview",Helipad+Vector3.up*.16f);
                var model=Object.Instantiate(prefab,root,false);
                foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
                var collider=root.gameObject.AddComponent<BoxCollider>();collider.center=new Vector3(0,1.0f,0);collider.size=new Vector3(2.0f,2.0f,6.4f);
            }
        }
        void Garage(){
            var r=s.Group("Safehouse open garage",new Vector3(-79,0,9));r.localEulerAngles=Vector3.up*90;
            a.Surface("Garage slab",new Vector3(0,.04f,0),new Vector3(6.4f,.08f,8),concrete,"pavers",false,r,new Vector2(3,4));
            foreach(float x in new[]{-3.15f,3.15f})a.Surface("Garage side",new Vector3(x,1.6f,0),new Vector3(.22f,3.2f,8),trim,"siding",true,r,new Vector2(1,3));
            a.Surface("Garage rear",new Vector3(0,1.6f,3.9f),new Vector3(6.4f,3.2f,.22f),trim,"siding",true,r,new Vector2(3,2));
            a.Surface("Garage roof",new Vector3(0,3.30f,0),new Vector3(6.9f,.23f,8.5f),roof,"roof",true,r,new Vector2(3,4));
            a.Surface("Driveway",new Vector3(0,.035f,-11),new Vector3(5.8f,.07f,14),concrete,"pavers",false,r,new Vector2(3,7));
        }
    }
}
