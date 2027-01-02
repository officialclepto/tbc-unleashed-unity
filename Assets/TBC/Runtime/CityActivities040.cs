using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        const string HomeSaved040="TBC.040.HomeSaved", HomeHour040="TBC.040.HomeHour";
        Transform home040, rink040, puck040, keeper040, stick040;
        Vector3 bed040, door040, hockeyReturn040;
        bool hockey040;
        float hockeyAim040, hockeyClock040, hockeyShot040, hockeyTarget040;
        int hockeyShots040, hockeyGoals040;
        string hockeyCall040;
        void BuildHome040(){
            var p=locations.Places[2];home040=stage.Group("Poplar private interior",p.Lot+Vector3.up*38);
            var wood=new Color(.46f,.31f,.21f);var cream=new Color(.82f,.77f,.68f);var navy=new Color(.16f,.23f,.29f);
            art.Surface("Hardwood floor",new Vector3(0,-.12f,0),new Vector3(8,.24f,10),wood,"cedar",true,home040,new Vector2(8,10));
            foreach(float x in new[]{-4f,4f})stage.Box("Plaster wall",new Vector3(x,1.6f,0),new Vector3(.20f,3.2f,10),cream,true,home040);
            foreach(float z in new[]{-5f,5f})stage.Box("Plaster wall",new Vector3(0,1.6f,z),new Vector3(8,3.2f,.20f),cream,true,home040);
            stage.Box("Ceiling",new Vector3(0,3.25f,0),new Vector3(8,.16f,10),cream,true,home040);
            stage.Box("Entry door",new Vector3(0,1.1f,-4.86f),new Vector3(1.1f,2.2f,.12f),wood,false,home040);
            stage.Box("Bed frame",new Vector3(2.4f,.31f,3.25f),new Vector3(2.05f,.56f,2.7f),wood,true,home040);
            stage.Box("Mattress",new Vector3(2.4f,.64f,3.25f),new Vector3(1.98f,.25f,2.63f),cream,false,home040);
            stage.Box("Duvet",new Vector3(2.4f,.79f,2.96f),new Vector3(2,.13f,1.95f),navy,false,home040);
            stage.Box("Pillow",new Vector3(2.4f,.85f,4.21f),new Vector3(1.5f,.20f,.51f),Color.white,false,home040);
            stage.Box("Headboard",new Vector3(2.4f,.87f,4.65f),new Vector3(2.08f,1.74f,.15f),wood,false,home040);
            var living=Resources.Load<GameObject>("Harbor043/Interiors/LivingRoom");var decor=stage.Group("Imported living room",new Vector3(-2,0,-.5f),home040);
            bool installed=HarborLandmark043.Fit(living,decor,new Vector3(3.4f,2.6f,5.3f));
            if(!installed){stage.Box("Sofa base",new Vector3(-2.85f,.32f,.4f),new Vector3(1.55f,.64f,2.9f),navy,true,home040);
            stage.Box("Sofa back",new Vector3(-3.45f,.9f,.4f),new Vector3(.32f,1.05f,2.9f),navy,false,home040);
            stage.Box("Coffee table",new Vector3(-.95f,.44f,.4f),new Vector3(.95f,.88f,1.45f),wood,true,home040);
            }
            stage.Box("Desk",new Vector3(-2.5f,.45f,3.65f),new Vector3(2.1f,.9f,.95f),wood,true,home040);
            if(!installed){stage.Box("TV stand",new Vector3(2.9f,.42f,-.55f),new Vector3(1.8f,.84f,.55f),wood,true,home040);
            stage.Box("TV",new Vector3(2.9f,1.2f,-.55f),new Vector3(1.7f,.78f,.08f),Color.black,false,home040);
            }
            stage.Box("Cash safe",new Vector3(-3.3f,.45f,3.05f),new Vector3(.8f,.9f,.65f),navy,true,home040);
            stage.Box("Safe handle",new Vector3(-3.3f,.55f,2.7f),new Vector3(.28f,.065f,.12f),Color.white,false,home040);
            safe043=home040.TransformPoint(new Vector3(-2.6f,0,2.35f));
            stage.Box("Wardrobe and gear locker",new Vector3(3.35f,1.05f,-3.4f),new Vector3(.95f,2.1f,1.4f),wood,true,home040);
            wardrobe043=home040.TransformPoint(new Vector3(2.4f,0,-3.4f));
            stage.Box("Entry mat",new Vector3(0,.025f,-3.8f),new Vector3(1.8f,.045f,1.2f),navy,false,home040);
            foreach(var q in new[]{new Vector3(0,2.85f,-2.5f),new Vector3(0,2.85f,2.5f)}){
                stage.Box("Warm ceiling fixture",q+Vector3.up*.13f,new Vector3(.42f,.10f,.42f),Color.white,false,home040);
                var l=stage.Group("Interior light",q,home040).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.82f,.62f);l.range=8;l.intensity=2.2f;l.shadows=LightShadows.None;
            }
            bed040=home040.TransformPoint(new Vector3(.9f,0,3.1f));
            door040=home040.TransformPoint(new Vector3(0,0,-4));
            home040.gameObject.SetActive(false);
        }
        void EnterHome040(){
            if(!locations.Places[2].HasLot||people.Restrained){message="Home is not accessible right now.";return;}
            if(!home040)BuildHome040();
            home040.gameObject.SetActive(true);Physics.SyncTransforms();
            inside=2;ExitAt(home040.TransformPoint(new Vector3(0,.15f,-3.5f)),0);pitch=8;
            hide043=0;message=people.Wanted>0?"Stay inside for 18 seconds to lose police attention.":"Poplar home — bed saves; safe stores cash; exit at door.";
        }
        void CloseHome040(){if(home040)home040.gameObject.SetActive(false);}
        void UseHome040(){
            if(Vector3.Distance(player.position,bed040)<2.1f){
                if(people.Wanted>0){message="Wait until police attention is gone before sleeping.";return;}
                health=stamina=100;climate.SetHour(climate.Hour+8);PlayerPrefs.SetInt(HomeSaved040,1);PlayerPrefs.SetFloat(HomeHour040,climate.Hour);PlayerPrefs.Save();
                audio.Reward();message="Slept eight hours. Home checkpoint saved.";
            }else if(Vector3.Distance(player.position,door040)<1.8f){
                var p=locations.Places[2];inside=-1;CloseHome040();ExitAt(p.Marker+Vector3.up*.18f,p.Heading.eulerAngles.y);message="Back at Poplar.";
            }else if(Vector3.Distance(player.position,safe043)<1.9f)message="Use the cash safe panel to deposit or withdraw.";
            else if(Vector3.Distance(player.position,wardrobe043)<1.9f){Stow();message="Gear holstered. Clothing and inventory storage planned.";}
            else message="Approach the bed, cash safe or entry door.";
        }
        void BuildHockey040(){
            var p=locations.Places[1];rink040=stage.Group("McMorran practice rink interior",p.Lot+Vector3.up*42);
            var ice=new Color(.83f,.91f,.96f);var boards=new Color(.92f,.91f,.85f);var red=new Color(.67f,.12f,.15f);var blue=new Color(.15f,.33f,.66f);
            stage.Box("Rink ice",new Vector3(0,-.08f,0),new Vector3(12,.16f,20),ice,true,rink040);
            foreach(float x in new[]{-6f,6f})stage.Box("Rink boards",new Vector3(x,.6f,0),new Vector3(.16f,1.2f,20),boards,true,rink040);
            foreach(float z in new[]{-10f,10f})stage.Box("End boards",new Vector3(0,.6f,z),new Vector3(12,1.2f,.16f),boards,true,rink040);
            foreach(float z in new[]{-3f,3f})stage.Box("Blue line",new Vector3(0,.014f,z),new Vector3(12,.026f,.15f),blue,false,rink040);
            stage.Box("Center line",new Vector3(0,.014f,0),new Vector3(12,.026f,.15f),red,false,rink040);
            stage.Box("Goal line",new Vector3(0,.014f,7.6f),new Vector3(12,.026f,.075f),red,false,rink040);
            foreach(float x in new[]{-1.45f,1.45f}){
                stage.Box("Goal post",new Vector3(x,.70f,7.6f),new Vector3(.095f,1.4f,.095f),red,false,rink040);
                stage.Box("Goal side",new Vector3(x,.08f,8.15f),new Vector3(.08f,.08f,1.1f),red,false,rink040);
            }
            stage.Box("Crossbar",new Vector3(0,1.4f,7.6f),new Vector3(3,.10f,.10f),red,false,rink040);
            for(int i=0;i<15;i++)stage.Box("Goal net cord",new Vector3(-1.4f+.2f*i,.68f,8.68f),new Vector3(.018f,1.36f,.018f),Color.white,false,rink040);
            for(int i=0;i<7;i++)stage.Box("Goal net cord",new Vector3(0,.12f+.2f*i,8.68f),new Vector3(2.9f,.018f,.018f),Color.white,false,rink040);
            keeper040=stage.Group("Moving practice blocker",new Vector3(0,0,7.15f),rink040);
            stage.Box("Practice blocker",new Vector3(0,.52f,0),new Vector3(.78f,1.04f,.17f),blue,false,keeper040);
            puck040=stage.Part("Hockey puck",PrimitiveType.Cylinder,new Vector3(0,.09f,-2.4f),new Vector3(.24f,.05f,.24f),Color.black,false,rink040).transform;
            foreach(float z in new[]{-7f,-2f,3f,8f}){
                stage.Box("Arena roof panel",new Vector3(0,5.3f,z),new Vector3(12.2f,.15f,5),new Color(.27f,.31f,.35f),true,rink040);
                var light=stage.Group("Rink light",new Vector3(0,4.85f,z),rink040).gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=10;light.intensity=2.3f;light.shadows=LightShadows.None;
            }
            stage.Box("Arena side wall",new Vector3(6.2f,3,0),new Vector3(.2f,4.3f,20.2f),blue,true,rink040);
            stage.Box("Arena side wall",new Vector3(-6.2f,3,0),new Vector3(.2f,4.3f,20.2f),blue,true,rink040);
            foreach(float z in new[]{-10.2f,10.2f})stage.Box("Arena end wall",new Vector3(0,3.1f,z),new Vector3(12.6f,4.4f,.2f),blue,true,rink040);
            stick040=stage.Group("Practice hockey stick",Vector3.zero,player);
            stage.Box("Stick shaft",new Vector3(0,-.62f,0),new Vector3(.06f,1.3f,.06f),wood040,false,stick040);
            stage.Box("Stick blade",new Vector3(0,-1.26f,.20f),new Vector3(.075f,.09f,.42f),Color.black,false,stick040);
            rink040.gameObject.SetActive(false);stick040.gameObject.SetActive(false);
        }
        static readonly Color wood040=new Color(.56f,.34f,.17f);
        void BeginHockey040(){
            if(!locations.Places[1].HasLot||people.Wanted>0){message="Rink unavailable while wanted.";return;}
            if(!rink040)BuildHockey040();hockeyReturn040=player.position;gear.Select(0);input.Armed=false;input.Locked=false;
            rink040.gameObject.SetActive(true);stick040.gameObject.SetActive(true);Physics.SyncTransforms();
            inside=1;ExitAt(rink040.TransformPoint(new Vector3(-.48f,.15f,-3.3f)),0);pitch=10;
            hockey040=true;hockeyShots040=hockeyGoals040=0;hockeyAim040=hockeyClock040=hockeyShot040=0;hockeyCall040="Move left/right to aim; STRIKE to shoot.";
        }
        void EndHockey040(){
            if(!hockey040)return;hockey040=false;inside=-1;rink040.gameObject.SetActive(false);stick040.gameObject.SetActive(false);ExitAt(hockeyReturn040+Vector3.up*.08f,0);
            message="McMorran practice: "+hockeyGoals040+"/"+hockeyShots040+" goals.";
        }
        void TickHockey040(float dt){
            if(input.Pressed(0)||input.Pressed(7)){EndHockey040();return;}
            hockeyClock040+=dt;float keeperX=Mathf.Sin(hockeyClock040*2.25f)*1.02f;keeper040.localPosition=new Vector3(keeperX,0,7.15f);
            if(hockeyShot040>0){
                hockeyShot040+=dt;float t=Mathf.Clamp01(hockeyShot040/.58f);
                puck040.localPosition=Vector3.Lerp(new Vector3(0,.09f,-2.4f),new Vector3(hockeyTarget040,.09f,7.9f),t);
                if(hockeyShot040>=.58f){
                    bool goal=Mathf.Abs(hockeyTarget040-keeperX)>.51f;if(goal){hockeyGoals040++;audio.Reward();}hockeyCall040=goal?"GOAL!":"SAVED";hockeyShot040=-.75f;
                }
            }else if(hockeyShot040<0){
                hockeyShot040=Mathf.Min(0,hockeyShot040+dt);
                if(hockeyShot040==0&&hockeyShots040>=10){progress.Earn(hockeyGoals040*15,false);EndHockey040();return;}
            }else{
                hockeyAim040=Mathf.Clamp(hockeyAim040+input.Move.x*dt*1.65f,-1.28f,1.28f);
                puck040.localPosition=new Vector3(0,.09f,-2.4f);
                if(input.Pressed(4)||(!Application.isMobilePlatform&&MouseDown())){hockeyTarget040=hockeyAim040;hockeyShots040++;hockeyShot040=.001f;hockeyCall040="SHOT";}
            }
            avatar.Pose(0,dt,false,hockeyShot040>0?2:-1,Mathf.Clamp01(hockeyShot040/.42f));focus=Focus;
        }
        void LateHockey040(){if(!hockey040)return;stick040.position=avatar.WeaponHandPosition;stick040.rotation=Quaternion.Euler(18,12,24+Mathf.Clamp01(hockeyShot040/.42f)*42);}
        void HockeyHUD040(Rect safe){
            var r=new Rect(safe.center.x-174,12,348,102);front.Paint(r,front.Ink,8);
            Center(new Rect(r.x,r.y+6,r.width,24),"MCMORRAN  /  SHOOTOUT",17,front.Mint);
            Center(new Rect(r.x,r.y+31,r.width,20),$"{hockeyShots040}/10 SHOTS  •  {hockeyGoals040} GOALS",13,Color.white);
            var aim=new Rect(r.x+42,r.y+57,r.width-84,8);front.Paint(aim,new Color(.29f,.36f,.42f),3);front.Paint(new Rect(aim.x+aim.width*(hockeyAim040+1.28f)/2.56f-3,aim.y-3,6,14),front.Mint,3);
            Center(new Rect(r.x,r.y+72,r.width,24),hockeyCall040,12,front.Gold);
        }
    }
}
