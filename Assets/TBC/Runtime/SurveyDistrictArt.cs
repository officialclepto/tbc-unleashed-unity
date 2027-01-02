using UnityEngine;
namespace TBC.Preview
{
    // Fictional interiors on clearance-checked road lots. No real facility floorplans.
    public static class SurveyDistrictArt
    {
        public const int SouthPark=12,Housing=13,Hospital=14,Jail=15,Market=16,Armory=17,Station=18;
        public static bool Enterable(int i)=>i>=Hospital&&i<=Station||i==23||i==24;
        public static bool Retail(int i)=>i==Market||i==23||i==24;
        static readonly Color cream=new Color(.76f,.77f,.73f),dark=new Color(.15f,.20f,.24f),steel=new Color(.35f,.40f,.42f),wood=new Color(.36f,.24f,.16f);
        static void Box(PreviewStage s,Transform r,string n,float x,float y,float z,float w,float h,float d,Color c,bool col=true)=>s.Box(n,new Vector3(x,y,z),new Vector3(w,h,d),c,col,r);
        static void Sign(PreviewStage s,Transform r,string n,float x,float y,float z,float scale,Color tint){var sign=s.Sign(n,new Vector3(x,y,z),Vector3.zero,scale,tint,r);sign.transform.localScale=Vector3.one*2.4f;}
        public static void Perimeter(PreviewStage s,DowntownArt art,Transform r,int id){
            if(id==19){
                for(int j=-1;j<=1;j++){
                    float center=j*6;
                    art.Surface("Cabin",new Vector3(center,1.47f,2),new Vector3(5,2.94f,7),wood,"cedar",true,r,new Vector2(4,3));
                    for(int k=-1;k<=1;k+=2){
                        var roof=art.Surface("Cabin roof",new Vector3(center+1.42f*k,3.65f,2),new Vector3(3.28f,.18f,7.66f),steel,"roof",false,r,new Vector2(3,5));
                        roof.transform.localRotation=Quaternion.Euler(0,0,-k*29);
                    }
                    Box(s,r,"Cabin entry",center-.65f,1.1f,-1.58f,1,2.2f,.13f,dark,false);
                    Box(s,r,"Cabin window",center+.93f,1.66f,-1.58f,1.2f,1.06f,.12f,cream,false);
                }
                Sign(s,r,"NORTHLIGHT",0,2.56f,-1.7f,.7f,cream);return;
            }
            art.Surface("Motor court",new Vector3(0,.013f,0),new Vector3(21,.026f,21),dark,"asphalt",false,r,new Vector2(5,5));
            if(id==20){
                art.Surface("Garage",new Vector3(0,2.89f,4),new Vector3(18,5.78f,9),steel,"brick",true,r,new Vector2(10,4));
                for(int i=-1;i<=1;i++){
                    Box(s,r,"Service bay",i*5.8f,2.04f,-.59f,5,4.08f,.17f,dark,false);
                    for(int j=0;j<7;j++)Box(s,r,"Slats",i*5.8f,j*.55f+.31f,-.71f,5,.054f,.05f,steel,false);
                }
                Sign(s,r,"FRONTIER   /   AUTO SERVICE",0,4.92f,-.67f,.82f,cream);return;
            }
            for(int k=0;k<5;k++){
                var hue=k%2==0?new Color(.42f,.18f,.1f):new Color(.06f,.19f,.23f);
                float x=(k-2)*3.85f;
                for(int layer=0;layer<=k%3;layer++){
                    float y=1.46f+layer*2.92f;
                    Box(s,r,"Cargo",x,y,3,3.62f,2.9f,10,hue);
                    for(int i=-2;i<=2;i++)Box(s,r,"Door rib",x+i*.68f,y,-2.06f,.068f,2.86f,.08f,steel,false);
                }
            }
            Sign(s,r,"SOUTH BASIN",0,4.3f,-2.17f,.68f,cream);
        }
        public static void Build(PreviewStage s,DowntownArt art,Transform r,int i){
            if(i==SouthPark){Park(s,art,r);return;}
            if(i==Housing){HousingBlock(s,art,r);return;}
            string name=i==Hospital?"RIVER MEDICAL CENTER":i==Station?"PORT HURON POLICE":i==Jail?"COUNTY DETENTION":i==Market?"RIVER DISTRICT MARKET":i==23?"QUAY STREET DINER":i==24?"HARBOR CORNER SHOP":"VOLT SPORTING GOODS";
            Color facade=i==Hospital?new Color(.60f,.35f,.28f):i==Station?new Color(.15f,.26f,.39f):i==Jail?new Color(.66f,.38f,.28f):new Color(.53f,.31f,.23f);
            // 12x13m playable floor, two walls flanking a real doorway. Roof collides for aircraft.
            float w=12,d=13,h=4.5f;
            art.Surface("Building floor",new Vector3(0,.045f,0),new Vector3(w,.09f,d),cream,"pavers",true,r,new Vector2(6,6));
            foreach(float x in new[]{-5.9f,5.9f})art.Surface("Side masonry",new Vector3(x,h/2,0),new Vector3(.2f,h,d),facade,"brick",true,r,new Vector2(5,4));
            art.Surface("Rear masonry",new Vector3(0,h/2,d/2-.1f),new Vector3(w,h,.2f),facade,"brick",true,r,new Vector2(6,4));
            foreach(float x in new[]{-3.5f,3.5f})art.Surface("Front flank",new Vector3(x,h/2,-d/2+.1f),new Vector3(5,h,.2f),facade,"brick",true,r,new Vector2(4,4));
            Box(s,r,"Door lintel",0,3.7f,-6.4f,2,1.6f,.22f,facade);
            art.Surface("Roof cap",new Vector3(0,h+.12f,0),new Vector3(w+.5f,.25f,d+.4f),dark,"roof",true,r,new Vector2(5,5));
            Box(s,r,"Entry canopy",0,2.9f,-7.1f,4.3f,.18f,1.5f,dark,false);
            Sign(s,r,name,0,3.77f,-6.59f,.9f,Color.white);
            for(int side=-1;side<=1;side+=2){
                art.Surface("Facade glass",new Vector3(side*3.6f,2,-6.52f),new Vector3(3.6f,2.35f,.06f),new Color(.16f,.34f,.43f),"glass",false,r,Vector2.one,.92f);
                for(int j=-1;j<=1;j++)Box(s,r,"Mullion",side*3.6f+j*1.05f,2,-6.57f,.06f,2.4f,.06f,steel,false);
            }
            for(int j=0;j<4;j++)art.Surface("Ceiling light",new Vector3(j%2==0?-3:3,4.29f,j<2?-3:3),new Vector3(2.1f,.05f,.36f),new Color(.92f,.93f,.85f),"light",false,r,Vector2.one);
            Box(s,r,"Reception counter",0,.75f,3.95f,4.5f,1.5f,.9f,wood);
            Box(s,r,"Countertop",0,1.5f,3.95f,4.65f,.09f,1.05f,cream);
            Box(s,r,"Register",.9f,1.7f,4, .45f,.32f,.37f,dark,false);
            if(i==Hospital||i==Jail)FacilityExterior(s,art,r,i);
            if(i==Hospital){
                for(int k=0;k<3;k++){float z=-3+k*2.7f;Box(s,r,"Exam bed",3.35f,.56f,z,1.25f,.18f,2.1f,steel);Box(s,r,"Mattress",3.35f,.78f,z,1.13f,.27f,1.95f,Color.white);Box(s,r,"Pillow",3.35f,.99f,z+.64f,.8f,.14f,.52f,cream,false);}
                Box(s,r,"Privacy partition",4,1.3f,2.8f,3.5f,2.6f,.12f,new Color(.38f,.63f,.65f));
                Sign(s,r,"CHECK IN / TREATMENT",0,2.65f,6.35f,.72f,Color.white);
            }else if(i==Jail||i==Station){
                // Abstract booking lobby, not a real jail layout; no locks or security systems modeled.
                for(int k=0;k<3;k++){Box(s,r,"Waiting bench",-4,.47f,-3+k*2.8f,1.1f,.16f,2.1f,steel);Box(s,r,"Bench back",-4.45f,.95f,-3+k*2.8f,.13f,.8f,2.1f,steel);}
                for(float x=1.9f;x<5.5f;x+=.40f)Box(s,r,"Decorative booking grille",x,1.8f,1.8f,.065f,3.6f,.065f,steel,false);
                Sign(s,r,i==Station?"CITY POLICE / FRONT DESK":"BOOKING / RELEASE",0,2.7f,6.35f,.72f,Color.white);
            }else{
                Color stock=Retail(i)?new Color(.80f,.45f,.18f):steel;
                foreach(float x in new[]{-4.1f,4.1f})for(int j=0;j<3;j++){
                    float z=-3+j*2.8f;Box(s,r,"Retail shelf frame",x,1,z,.56f,2,2.1f,dark);
                    for(int h0=0;h0<3;h0++){Box(s,r,"Shelf deck",x,.48f+h0*.62f,z,.70f,.06f,2.2f,cream,false);
                        for(int k=0;k<5;k++)Box(s,r,"Packaged stock",x,.74f+h0*.62f,z- .8f+k*.4f,.45f,.4f,.31f,Color.Lerp(stock,cream,k*.14f),false);}
                }
                Sign(s,r,Retail(i)?"GROCERIES / SUPPLIES":"TRAINING GEAR / AMMO",0,2.7f,6.35f,.72f,Color.white);
            }
        }
        static void FacilityExterior(PreviewStage s,DowntownArt art,Transform r,int id){
            // Photo-inspired massing only; service and booking rooms remain fictional.
            var brick=new Color(.56f,.31f,.24f);var stone=new Color(.72f,.72f,.66f);var glass=new Color(.16f,.32f,.40f);
            bool hospital=id==Hospital;
            foreach(float x in new[]{-9.1f,9.1f}){
                float h=hospital?9.8f:5.8f;
                art.Surface("Facility brick wing",new Vector3(x,h*.5f,1),new Vector3(5.6f,h,12),brick,"brick",true,r,new Vector2(4,4));
                art.Surface("Cream panel band",new Vector3(x,h-.68f,1),new Vector3(5.8f,1.4f,12.2f),stone,"pavers",false,r,new Vector2(4,4));
                for(float z=-4;z<=5;z+=2.4f)for(float y=2;y<h-1.0f;y+=2.7f){
                    art.Surface("Wing glazing",new Vector3(x+Mathf.Sign(x)*2.86f,y,z),new Vector3(.06f,1.5f,1.65f),glass,"glass",false,r,Vector2.one,.86f);
                }
                for(float y=2;y<h-1.0f;y+=2.7f)for(float win=-1.8f;win<=1.8f;win+=1.8f)
                    art.Surface("Facade glazing",new Vector3(x+win,y,-5.06f),new Vector3(1.38f,1.5f,.065f),glass,"glass",false,r,Vector2.one,.86f);
            }
            if(hospital){
                art.Surface("Glass stair tower",new Vector3(3.75f,7.9f,3.8f),new Vector3(4.3f,6.8f,4.2f),glass,"glass",true,r,Vector2.one,.92f);
                foreach(float x in new[]{1.56f,2.65f,3.75f,4.85f,5.94f})Box(s,r,"Tower mullion",x,7.9f,1.66f,.085f,6.9f,.085f,steel,false);
                for(float y=4.8f;y<=11;y+=1.55f)Box(s,r,"Tower transom",3.75f,y,1.62f,4.4f,.09f,.08f,steel,false);
                Box(s,r,"Tower crown",3.75f,11.4f,3.8f,4.5f,.22f,4.4f,stone,false);
            }else{
                Box(s,r,"Central civic tower",0,5.05f,1,5.9f,1.15f,7,stone,false);
                for(int j=0;j<6;j++)Box(s,r,"Tapered civic roof",0,5.75f+j*.23f,1,5.9f*(1-j/6f),.24f,7*(1-j/6f),steel,false);
            }
        }
        static void Park(PreviewStage s,DowntownArt art,Transform r){
            art.Surface("Lincoln Park lawn",new Vector3(0,.05f,0),new Vector3(22,.10f,20),new Color(.25f,.40f,.22f),"grass",true,r,new Vector2(10,10));
            art.Surface("Park walking path",new Vector3(0,.11f,0),new Vector3(2.5f,.025f,20),cream,"pavers",false,r,new Vector2(2,12));
            for(int i=0;i<3;i++)foreach(float x in new[]{-3.5f,3.5f}){
                float z=-6+6*i;Box(s,r,"Park bench",x,.48f,z,1.9f,.16f,.55f,wood);Box(s,r,"Bench back",x,.93f,z+.25f,1.9f,.72f,.12f,wood);
                foreach(float leg in new[]{-.72f,.72f})Box(s,r,"Bench leg",x+leg,.23f,z,.11f,.47f,.45f,steel);
            }
            Sign(s,r,"SOUTH PARK",0,2.2f,-9,1,cream);
        }
        static void HousingBlock(PreviewStage s,DowntownArt art,Transform r){
            // Compact, fictional row of brick townhomes around a shared courtyard.
            foreach(float x in new[]{-6.3f,6.3f}){
                art.Surface("Townhome masonry",new Vector3(x,2.7f,1),new Vector3(7.2f,5.4f,12),new Color(.49f,.30f,.25f),"brick",true,r,new Vector2(5,5));
                art.Surface("Townhome roof",new Vector3(x,5.55f,1),new Vector3(7.6f,.3f,12.4f),dark,"roof",true,r);
                for(int j=0;j<3;j++)for(int y=0;y<2;y++){
                    art.Surface("Townhome windows",new Vector3(x-3.64f*Mathf.Sign(x),1.55f+y*2.55f,-3+j*3.4f),new Vector3(.07f,1.45f,1.55f),new Color(.19f,.31f,.39f),"glass",false,r);
                }
                foreach(float z in new[]{-3f,1f,5f})Box(s,r,"Entry step",x-Mathf.Sign(x)*4,.13f,z,.85f,.26f,1.6f,cream);
            }
            art.Surface("Shared courtyard",new Vector3(0,.04f,1),new Vector3(4.6f,.075f,13),cream,"pavers",false,r);
            Sign(s,r,"SOUTHSIDE COURTYARD",0,2.2f,-6.5f,.9f,cream);
        }
    }
}
