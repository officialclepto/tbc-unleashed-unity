using UnityEngine;

namespace TBC.Preview
{
    // Owner-provided facade reference, approximate dimensions; root faces the street at local -Z.
    // Keep home, rear garage, driveway and furniture separate for future imported Meshy assets.
    public static class SurveyPoplarHouse
    {
        static readonly Color Siding=new Color(.42f,.40f,.37f),Trim=new Color(.82f,.79f,.70f),
            Cedar=new Color(.67f,.45f,.26f),Roof=new Color(.13f,.16f,.17f),Stone=new Color(.47f,.46f,.43f),
            Dark=new Color(.20f,.19f,.16f),Glass=new Color(.18f,.26f,.29f),Concrete=new Color(.61f,.60f,.55f);
        public static Vector3 GarageOffset=>new Vector3(-5.3f,0,6.5f);
        public static Vector3 DrivewayPark=>new Vector3(-5.3f,0,-9.8f);
        static void Box(PreviewStage s,Transform r,string n,Vector3 p,Vector3 size,Color col,bool solid=false)=>s.Box(n,p,size,col,solid,r);
        static void Surface(PreviewStage s,DowntownArt a,Transform r,string n,Vector3 p,Vector3 size,Color c,string kind,bool solid=false)
            =>a.Surface(n,p,size,c,kind,solid,r,new Vector2(Mathf.Max(1,size.x/1.2f),Mathf.Max(1,Mathf.Max(size.y,size.z)/1.2f)));
        static void RoofGable(PreviewStage s,DowntownArt a,Transform r,Vector3 center,float width,float depth,float rise,Color endColor){
            // Narrow capped bands are fully hidden under the smooth pitched roof. Textured cedar at front/back.
            for(int i=0;i<20;i++){
                float y=rise*(i+.5f)/20,w=width*(1-i/20f);
                Surface(s,a,r,"Cedar gable band",center+Vector3.up*y,new Vector3(w,rise/20+.014f,depth),endColor,endColor==Cedar?"cedar":"siding");
            }
            float slope=Mathf.Atan2(rise,width*.5f)*Mathf.Rad2Deg;
            foreach(float side in new[]{-1f,1f}){
                float L=Mathf.Sqrt(width*width*.25f+rise*rise)+.28f;
                var roof=a.Surface("Dark shingle roof",center+new Vector3(side*width*.25f,rise*.5f,0),new Vector3(L,.16f,depth+.38f),Roof,"roof",false,r,new Vector2(L/2,depth/2));
                roof.transform.localRotation=Quaternion.Euler(0,0,-side*slope);
                foreach(float z in new[]{-depth*.5f-.16f,depth*.5f+.16f}){
                    var trim=s.Box("White gable rake trim",center+new Vector3(side*width*.25f,rise*.5f,z),new Vector3(L,.17f,.12f),Trim,false,r);
                    trim.transform.localRotation=Quaternion.Euler(0,0,-side*slope);
                }
            }
        }
        static void Window(PreviewStage s,Transform r,Vector3 p,float w,float h){
            Box(s,r,"Weathered cream casing",p,new Vector3(w+.17f,h+.17f,.15f),Trim);
            Box(s,r,"Recessed glazing",p+Vector3.back*.10f,new Vector3(w,h,.045f),Glass);
            for(int i=0;i<9;i++)Box(s,r,"Interior blind slat",p+new Vector3(0,-h*.45f+i*h*.105f,-.128f),new Vector3(w*.94f,.022f,.027f),new Color(.49f,.43f,.32f));
            Box(s,r,"Double-hung sash",p+Vector3.back*.135f,new Vector3(w,.072f,.05f),Trim);
            Box(s,r,"Window sill",p+new Vector3(0,-h*.5f-.04f,-.12f),new Vector3(w+.22f,.09f,.20f),Trim);
        }
        static void SideWindow(PreviewStage s,Transform house,float side,float y,float z,float w,float h){
            var r=s.Group("Side window",new Vector3(side*4.02f,y,z),house);r.localRotation=Quaternion.Euler(0,side<0?90:-90,0);Window(s,r,Vector3.zero,w,h);
        }
        public static GarageDoor043 Build(PreviewStage s,DowntownArt a,Transform lot,GameObject prefab,Vector3 road){
            var house=s.Group("Poplar reference house",new Vector3(2.45f,0,1.4f),lot);
            if(prefab){
                var model=Object.Instantiate(prefab,house,false);model.transform.localRotation=Quaternion.Euler(0,180,0);
                foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
                var col=house.gameObject.AddComponent<BoxCollider>();col.center=new Vector3(0,2.8f,0);col.size=new Vector3(8,5.6f,9.5f);
            }else{
                Surface(s,a,house,"Stone foundation",new Vector3(0,.35f,0),new Vector3(8.1f,.7f,9.7f),Stone,"brick",true);
                Surface(s,a,house,"Gray clapboard two-story house",new Vector3(0,3.0f,0),new Vector3(8,4.6f,9.6f),Siding,"siding",true);
                RoofGable(s,a,house,new Vector3(0,5.3f,0),8.2f,9.8f,3.15f,Cedar);
                // Main triangular attic vent and three closely grouped upstairs windows.
                Box(s,house,"Attic vent frame",new Vector3(0,7.3f,-4.94f),new Vector3(.48f,.65f,.1f),Trim);
                Box(s,house,"Attic vent",new Vector3(0,7.3f,-5.01f),new Vector3(.36f,.52f,.05f),Dark);
                for(int i=0;i<5;i++)Box(s,house,"Vent slat",new Vector3(0,7.08f+i*.1f,-5.05f),new Vector3(.37f,.028f,.035f),Roof);
                foreach(float x in new[]{-1.25f,0,1.25f})Window(s,house,new Vector3(x,4.65f,-4.86f),.94f,1.52f);
                Window(s,house,new Vector3(2.75f,2.15f,-4.86f),1.36f,1.7f);
                Window(s,house,new Vector3(-1.8f,2.06f,-4.86f),1.24f,1.65f);
                foreach(float side in new[]{-1f,1f}){
                    SideWindow(s,house,side,2.05f,-2.55f,1.1f,1.42f);SideWindow(s,house,side,2.05f,2.1f,1.1f,1.42f);
                    SideWindow(s,house,side,4.2f,1.9f,1.0f,1.35f);
                }
                // Left dormer silhouette as shown in reference, with its own pitch roof.
                var dormer=s.Group("Side dormer",new Vector3(-2.65f,0,1.2f),house);
                Surface(s,a,dormer,"Dormer siding",new Vector3(0,5.43f,0),new Vector3(2.5f,1.95f,3.1f),Siding,"siding");
                RoofGable(s,a,dormer,new Vector3(0,6.4f,0),2.7f,3.25f,1.05f,Siding);
                Window(s,dormer,new Vector3(0,5.8f,-1.60f),.84f,1.07f);
                // Smaller cedar-faced front porch gable, white fascia and dark balustrade.
                var porch=s.Group("Covered front porch",new Vector3(-.95f,0,-5.58f),house);
                Box(s,porch,"Raised porch deck",new Vector3(0,.45f,0),new Vector3(4.95f,.26f,1.8f),Dark,true);
                Box(s,porch,"Porch fascia",new Vector3(0,3.24f,-.96f),new Vector3(5.12f,.32f,.15f),Trim);
                RoofGable(s,a,porch,new Vector3(0,3.4f,0),5.1f,2.15f,1.65f,Cedar);
                foreach(float x in new[]{-2.23f,2.23f})Box(s,porch,"Porch support",new Vector3(x,1.84f,-.77f),new Vector3(.17f,2.77f,.17f),Dark,true);
                for(int i=0;i<19;i++){float x=-2.2f+i*.245f;if(x>.6f&&x<1.65f)continue;Box(s,porch,"Porch baluster",new Vector3(x,.94f,-.88f),new Vector3(.065f,.75f,.07f),Dark);}
                foreach(float x in new[]{-1.0f,1.95f})Box(s,porch,"Handrail",new Vector3(x,1.33f,-.88f),new Vector3(x<0?2.6f:.9f,.09f,.14f),Dark);
                Box(s,porch,"Step lower",new Vector3(1.05f,.13f,-1.37f),new Vector3(1.15f,.26f,.78f),Concrete,true);
                Box(s,porch,"Step upper",new Vector3(1.05f,.31f,-1.05f),new Vector3(1.15f,.25f,.42f),Concrete,true);
                Box(s,house,"White front door frame",new Vector3(.75f,1.76f,-4.89f),new Vector3(1.22f,2.33f,.18f),Trim);
                Box(s,house,"Front panel door",new Vector3(.75f,1.76f,-5.01f),new Vector3(1.04f,2.16f,.075f),new Color(.78f,.76f,.67f));
                for(int y=0;y<3;y++)for(int x=0;x<2;x++)Box(s,house,"Door glass pane",new Vector3(.54f+x*.39f,1.95f+y*.28f,-5.07f),new Vector3(.31f,.22f,.045f),Glass);
            }
            // Hero-house glazing is shared across the facade, with one nearby practical porch lamp.
            var fixture=s.Group("Warm porch practical",new Vector3(1.78f,2.43f,-5.08f),house);
            Box(s,fixture,"Porch lantern frame",Vector3.zero,new Vector3(.24f,.37f,.22f),Dark);
            var pane=s.Box("Porch lantern glass",new Vector3(0,0,-.124f),new Vector3(.17f,.25f,.035f),Color.white,false,fixture);
            var light=fixture.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.64f,.29f);light.range=8;light.shadows=LightShadows.None;light.enabled=false;
            var glow=house.gameObject.AddComponent<PoplarLighting041>();glow.Setup(s,house,pane.GetComponent<Renderer>(),light);
            // Distinct detached garage to the left, open for the vehicle gameplay.
            var garage=s.Group("Detached left garage",GarageOffset,lot);
            Surface(s,a,garage,"Garage slab",new Vector3(0,.06f,0),new Vector3(4.25f,.12f,6.5f),Concrete,"pavers");
            foreach(float x in new[]{-2.03f,2.03f})Surface(s,a,garage,"Garage side",new Vector3(x,1.36f,0),new Vector3(.19f,2.72f,6.5f),Siding,"siding",true);
            Surface(s,a,garage,"Garage back",new Vector3(0,1.36f,3.16f),new Vector3(4.25f,2.72f,.18f),Siding,"siding",true);
            RoofGable(s,a,garage,new Vector3(0,2.72f,0),4.4f,6.65f,1.35f,Siding);
            var door=s.Box("Powered garage door",new Vector3(0,1.32f,-3.25f),new Vector3(3.85f,2.58f,.11f),Trim,true,garage);var powered=garage.gameObject.AddComponent<GarageDoor043>();powered.Setup(door.transform);
            Box(s,garage,"Basketball backboard",new Vector3(0,3.25f,-3.44f),new Vector3(1.18f,.79f,.12f),Trim);
            Box(s,garage,"Backboard rectangle",new Vector3(0,3.17f,-3.52f),new Vector3(.48f,.35f,.05f),Dark);
            s.Part("Basketball rim",PrimitiveType.Cylinder,new Vector3(0,2.94f,-3.77f),new Vector3(.42f,.025f,.42f),new Color(.68f,.25f,.08f),false,garage);
            Box(s,garage,"Workbench",new Vector3(1.33f,.64f,2.5f),new Vector3(1.17f,.92f,.65f),Dark,true);
            // Driveway leads from road to garage, paved approach and steps separate from the lawn.
            var start=lot.TransformPoint(new Vector3(-5.3f,0,3.3f));var end=road+lot.right*-5.3f+lot.forward*4.2f;
            var d=end-start;d.y=0;var drive=a.Surface("Driveway from Poplar", (start+end)*.5f+Vector3.up*.09f,new Vector3(3.4f,.035f,d.magnitude),Concrete,"pavers",false,null,new Vector2(2,d.magnitude/2));
            if(d.sqrMagnitude>.01f)drive.transform.rotation=Quaternion.LookRotation(d);
            // Leave the front stairs and contextual entry marker clear. No spherical proxy bushes.
            LocalFoliage043.Hedge(s,lot,new[]{
                new Vector3(-1.08f,.02f,-5.8f),new Vector3(-.39f,.02f,-5.8f),
                new Vector3(.30f,.02f,-5.8f),new Vector3(.99f,.02f,-5.8f),
                new Vector3(1.55f,.02f,-5.83f),new Vector3(4.22f,.02f,-5.65f),
                new Vector3(4.90f,.02f,-5.65f)
            },.94f,34321);
            return powered;
        }
    }
}

