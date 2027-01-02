using UnityEngine;
namespace TBC.Preview {
    // Reference-inspired, gameplay-scaled exteriors, not measured or photogrammetric buildings.
    public static class LandmarkArt040 {
        public const int Bank=25,GasNorth=26,GasWest=27,GasSouth=28,DelhutEast=29,DelhutWest=30;
        public static bool Gas(int i)=>i>=GasNorth&&i<=GasSouth;
        public static bool Housing(int i)=>i==13||i==DelhutEast||i==DelhutWest;
        static readonly Color stone=new Color(.70f,.64f,.53f),cream=new Color(.84f,.81f,.72f),dark=new Color(.17f,.22f,.24f),teal=new Color(.13f,.39f,.34f),brick=new Color(.55f,.30f,.24f);
        static GameObject B(PreviewStage s,Transform r,string n,float x,float y,float z,float w,float h,float d,Color c,bool col=false)=>s.Box(n,new Vector3(x,y,z),new Vector3(w,h,d),c,col,r);
        static GameObject S(DowntownArt a,Transform r,string n,float x,float y,float z,float w,float h,float d,Color c,string kind,bool solid=false)=>a.Surface(n,new Vector3(x,y,z),new Vector3(w,h,d),c,kind,solid,r,new Vector2(Mathf.Max(1,w/2),Mathf.Max(1,Mathf.Max(h,d)/2)));
        static void Label(PreviewStage s,Transform r,string n,Vector3 p,float size,Color color){
            var t=s.Sign(n,p,Vector3.zero,1,color,r);t.transform.localScale=Vector3.one*size;
        }
        static void Window(PreviewStage s,DowntownArt a,Transform r,float x,float y,float z,float w,float h,bool light){
            B(s,r,"Recess surround",x,y,z+.075f,w+.18f,h+.16f,.14f,dark);
            a.Surface("Glazed storefront",new Vector3(x,y,z-.015f),new Vector3(w,h,.065f),light?new Color(.86f,.70f,.42f):new Color(.18f,.31f,.39f),"glass",false,r,Vector2.one,.93f);
            B(s,r,"Vertical mullion",x,y,z-.08f,.07f,h,.055f,dark);
            B(s,r,"Horizontal transom",x,y+.28f*h,z-.08f,w,.075f,.06f,dark);
            B(s,r,"Limestone sill",x,y-h*.5f-.11f,z-.055f,w+.28f,.12f,.16f,stone);
        }
        public static void Sperry(PreviewStage s,DowntownArt a,Transform r){
            const float w=16,d=13,h=10.1f;
            S(a,r,"Sperry's tan-brick corner mass",0,h/2,0,w,h,d,stone,"brick",true);
            foreach(float y in new[]{3.45f,6.85f,9.75f})B(s,r,"Projected cornice",0,y,0,w+.22f,.18f,d+.22f,cream);
            for(int i=0;i<5;i++)for(int floor=0;floor<3;floor++)Window(s,a,r,-6.2f+i*3.1f,1.7f+floor*3.35f,-d*.5f-.05f,2.5f,2.4f,(i+floor)%3==0);
            foreach(float sign in new[]{-1f,1f}){
                var wall=s.Group("Sperry side elevation",new Vector3(sign*w*.5f,0,0),r);wall.localRotation=Quaternion.Euler(0,sign==-1?90:-90,0);
                for(int i=0;i<4;i++)for(int floor=0;floor<3;floor++)Window(s,a,wall,-4.7f+i*3.1f,1.7f+floor*3.35f,-.05f,2.35f,2.4f,(i+floor)%4==0);
                B(s,wall,"Canopy wrap",0,3.05f,-.82f,d+.10f,.22f,1.8f,teal);
                for(int i=0;i<12;i++)S(a,wall,"Side canopy light",-5.8f+i*1.05f,2.91f,-1.1f,.15f,.035f,.16f,new Color(1,.83f,.48f),"light");
            }
            B(s,r,"Green wraparound canopy",0,3.06f,-7.32f,w+.24f,.23f,1.8f,teal);
            for(int i=0;i<23;i++)S(a,r,"Marquee warm downlight",-7.4f+i*.67f,2.91f,-7.52f,.16f,.035f,.16f,new Color(1,.80f,.43f),"light");
            B(s,r,"Green vertical sign",6.05f,7.1f,-7.0f,1.24f,6.3f,.4f,teal);
            string letters="SPERRYS";
            for(int i=0;i<letters.Length;i++)Label(s,r,letters[i].ToString(),new Vector3(6.05f,9.76f-i*.87f,-7.23f),2.1f,cream);
            Label(s,r,"MOVIEHOUSE",new Vector3(2.0f,9.35f,-6.6f),1.75f,dark);
            B(s,r,"Cinema doors",0,1.16f,-6.69f,2.35f,2.32f,.14f,dark);B(s,r,"Door glass",0,1.44f,-6.79f,2.1f,1.62f,.055f,new Color(.28f,.51f,.55f));
        }
        public static void Arena(PreviewStage s,DowntownArt a,Transform r){
            S(a,r,"Main arena brick mass",0,4.7f,1.8f,19,9.4f,13,brick,"brick",true);
            S(a,r,"Central tall limestone facade",0,5.7f,-4.65f,10.8f,11.4f,.65f,stone,"pavers",true);
            foreach(float side in new[]{-1f,1f}){
                S(a,r,"Stepped side volume",side*9.1f,3.6f,2.8f,3.8f,7.2f,10,brick,"brick",true);
                B(s,r,"Wing canopy",side*8.1f,2.25f,-4.9f,3.7f,.22f,2.7f,teal);
                Window(s,a,r,side*7.8f,1.18f,-4.82f,2.4f,1.9f,true);
            }
            var clock=s.Part("Gold civic clock",PrimitiveType.Cylinder,new Vector3(0,8.1f,-5.02f),new Vector3(2.0f,.075f,2.0f),new Color(.76f,.55f,.17f),false,r);clock.transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++){float angle=i*Mathf.PI/6;B(s,r,"Clock hour mark",Mathf.Sin(angle)*.79f,8.1f+Mathf.Cos(angle)*.79f,-5.12f,.065f,.13f,.025f,cream);}
            B(s,r,"Clock hands",0,8.37f,-5.14f,.045f,.58f,.04f,dark);
            Label(s,r,"McMORRAN",new Vector3(0,2.8f,-5.04f),2.4f,cream);
            S(a,r,"Front plaza lawn",0,.04f,-8.2f,18,.08f,6,new Color(.30f,.48f,.22f),"grass");
            B(s,r,"Fountain stone rim",0,.17f,-8.35f,11,.34f,2.6f,stone);
            S(a,r,"Long reflecting pond",0,.345f,-8.35f,10.5f,.025f,2.15f,new Color(.10f,.30f,.37f),"glass");
            foreach(float x in new[]{-2.5f,2.5f}){
                var plinth=s.Group("Sculpture-inspired bronze silhouette",new Vector3(x,.36f,-8.35f),r);
                B(s,plinth,"Pedestal",0,.13f,0,.75f,.26f,.65f,stone);
                var bronze=new Color(.14f,.36f,.30f);
                var body=s.Part("Abstract figure",PrimitiveType.Capsule,new Vector3(0,.69f,0),new Vector3(.31f,.49f,.25f),bronze,false,plinth);body.transform.localRotation=Quaternion.Euler(0,0,x<0?-28:28);
                s.Part("Figure head",PrimitiveType.Sphere,new Vector3(x<0?.18f:-.18f,1.13f,0),Vector3.one*.25f,bronze,false,plinth);
                var arm=B(s,plinth,"Sculptural gesture",x<0?-.30f:.30f,.87f,0,.75f,.12f,.13f,bronze);arm.transform.localRotation=Quaternion.Euler(0,0,x<0?-25:25);
            }
        }
        public static void BankFacade(PreviewStage s,DowntownArt a,Transform r){
            // Fictional bank exterior inspired by civic masonry; no real floorplan or security.
            S(a,r,"Riverbank limestone building",0,5.15f,0,16.8f,10.3f,11,stone,"pavers",true);
            for(int i=0;i<5;i++){
                float x=-6.4f+i*3.2f;
                Window(s,a,r,x,2.0f,-5.57f,2.2f,2.8f,true);
                var arch=s.Part("Arched window crown",PrimitiveType.Cylinder,new Vector3(x,3.35f,-5.6f),new Vector3(2.2f,.04f,1.45f),new Color(.26f,.36f,.47f),false,r);arch.transform.localRotation=Quaternion.Euler(90,0,0);
                for(int k=0;k<2;k++)Window(s,a,r,x,5.35f+k*2.85f,-5.57f,1.65f,1.95f,(i+k)%3==0);
                if(i<4)B(s,r,"Stone pilaster",x+1.57f,2.45f,-5.63f,.24f,4.8f,.22f,cream);
            }
            foreach(float y in new[]{4.22f,7.05f,10.0f})B(s,r,"Stone belt course",0,y,0,17.1f,.20f,11.3f,cream);
            Label(s,r,"RIVER NATIONAL",new Vector3(0,4.13f,-5.78f),2.0f,dark);
        }
        public static void GasStation(PreviewStage s,DowntownArt a,Transform r){
            S(a,r,"Fuel court",0,.045f,0,20,.09f,18,dark,"asphalt",true);
            S(a,r,"Service store",0,1.75f,5.5f,11,3.5f,5.4f,cream,"brick",true);
            foreach(float x in new[]{-3.4f,0,3.4f})Window(s,a,r,x,1.65f,2.75f,2.8f,2.3f,true);
            B(s,r,"Canopy",0,3.7f,-2.7f,14,.42f,7.5f,teal);
            foreach(float x in new[]{-5f,5f})foreach(float z in new[]{-5.4f,.0f})B(s,r,"Canopy column",x,1.8f,z,.38f,3.6f,.38f,cream,true);
            foreach(float x in new[]{-3.2f,3.2f}){
                B(s,r,"Pump island",x,.12f,-2.7f,2.4f,.24f,1.1f,cream,true);
                B(s,r,"Pump cabinet",x,1.1f,-2.7f,.77f,1.96f,.55f,teal,true);
                B(s,r,"Pump display",x,1.43f,-3.0f,.53f,.38f,.055f,dark);
                S(a,r,"Canopy fixture",x,3.46f,-3.0f,1.2f,.04f,.5f,new Color(1,.83f,.46f),"light");
            }
            Label(s,r,"TWIN BRIDGE FUEL",new Vector3(0,3.72f,-6.52f),2.1f,cream);
        }
        public static void Townhomes(PreviewStage s,DowntownArt a,Transform r){
            var siding=new Color(.61f,.59f,.54f);
            for(int row=0;row<2;row++){
                var block=s.Group("Delhut row",new Vector3(row==0?-6.1f:6.1f,0,.6f),r);block.localRotation=Quaternion.Euler(0,row==0?90:-90,0);
                S(a,block,"Two-storey clapboard apartments",0,2.65f,0,13,5.3f,6.7f,siding,"siding",true);
                foreach(float side in new[]{-1f,1f}){
                    var roof=S(a,block,"Gabled roof",0,5.75f,side*1.8f,13.5f,.16f,3.85f,dark,"roof");roof.transform.localRotation=Quaternion.Euler(side*17,0,0);
                }
                for(int i=0;i<4;i++){
                    float x=-4.85f+i*3.23f;
                    Window(s,a,block,x,4.08f,-3.4f,1.35f,1.55f,i%3==0);
                    Window(s,a,block,x+.62f,1.75f,-3.4f,1.15f,1.26f,i%3==1);
                    B(s,block,"Shutter",x-.82f,4.08f,-3.46f,.22f,1.52f,.06f,dark);
                    B(s,block,"Shutter",x+.82f,4.08f,-3.46f,.22f,1.52f,.06f,dark);
                    B(s,block,"Recessed apartment door",x-.62f,1.15f,-3.45f,.92f,2.15f,.13f,cream);
                    B(s,block,"Porch",x,.13f,-4.32f,3.12f,.26f,1.62f,stone,true);
                    B(s,block,"Porch roof",x,2.8f,-4.25f,3.2f,.15f,1.95f,dark);
                    foreach(float col in new[]{-.9f,.9f})B(s,block,"White porch post",x+col,1.55f,-4.95f,.11f,2.5f,.11f,cream);
                }
            }
            S(a,r,"Courtyard green",0,.035f,0,4,.07f,13,new Color(.28f,.46f,.25f),"grass");
            Label(s,r,"DELHUT COURTYARD",new Vector3(0,2.0f,-6.4f),1.6f,cream);
        }
    }
}
