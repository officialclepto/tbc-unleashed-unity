using UnityEngine;

namespace TBC.Preview
{
    // Original compact baseball field and batting challenge; no external sports-game content.
    public static class RiverfrontField
    {
        static readonly Color Turf=new Color(.32f,.56f,.24f), Clay=new Color(.57f,.32f,.17f), Chalk=new Color(.92f,.90f,.81f);
        public static Quaternion Orientation(SurveyLocations.Place p){
            var away=p.Lot-p.Road;away.y=0;return away.sqrMagnitude>.01f?Quaternion.LookRotation(away):p.Heading;
        }
        public static Vector3 Home(SurveyLocations.Place p)=>p.Lot+Orientation(p)*new Vector3(0,.12f,-10);
        public static void Build(PreviewStage s,DowntownArt art,Transform r){
            art.Surface("Ballpark mown turf",new Vector3(0,.035f,0),new Vector3(25,.07f,25),Turf,"grass",false,r,new Vector2(8,8));
            for(int i=-4;i<=4;i++)s.Box("Mowing stripe",new Vector3(i*2.65f,.078f,2),new Vector3(1.35f,.012f,19),new Color(.29f,.44f,.17f),false,r);
            var diamond=s.Box("Clay infield",new Vector3(0,.092f,-3.8f),new Vector3(9.2f,.055f,9.2f),Clay,false,r);diamond.transform.localRotation=Quaternion.Euler(0,45,0);
            s.Part("Pitching mound",PrimitiveType.Cylinder,new Vector3(0,.16f,-3.3f),new Vector3(2.2f,.08f,2.2f),Clay,false,r);
            s.Box("Pitching rubber",new Vector3(0,.25f,-3.3f),new Vector3(.65f,.045f,.22f),Chalk,false,r);
            foreach(Vector3 p in new[]{new Vector3(0,.15f,-10),new Vector3(-6.5f,.15f,-3.8f),new Vector3(6.5f,.15f,-3.8f),new Vector3(0,.15f,2.7f)})
                s.Box("Base",p,new Vector3(.47f,.07f,.47f),Chalk,false,r);
            foreach(int side in new[]{-1,1}){
                var a=new Vector3(0,.13f,-10);var b=new Vector3(side*12,.13f,2);
                var line=s.Box("Foul line",(a+b)*.5f,new Vector3(.10f,.016f,Vector3.Distance(a,b)),Chalk,false,r);line.transform.localRotation=Quaternion.LookRotation(b-a);
                s.Box("Bleacher platform",new Vector3(side*10,.28f,-5),new Vector3(2.6f,.55f,5),new Color(.30f,.35f,.36f),true,r);
                for(int row=0;row<3;row++)s.Box("Bleacher row",new Vector3(side*(9.3f+row*.56f),.62f+row*.36f,-5),new Vector3(.50f,.18f,4.6f),new Color(.62f,.64f,.60f),false,r);
            }
            for(int i=0;i<=12;i++){
                float a=(i-6)*Mathf.PI/12;var p=new Vector3(Mathf.Sin(a)*12,0,Mathf.Cos(a)*10+1);
                s.Box("Outfield fence post",p+Vector3.up*.9f,new Vector3(.10f,1.8f,.10f),new Color(.21f,.32f,.26f),false,r);
                if(i==12)continue;
                float b=(i-5)*Mathf.PI/12;var q=new Vector3(Mathf.Sin(b)*12,0,Mathf.Cos(b)*10+1);
                var rail=s.Box("Outfield rail",(p+q)*.5f+Vector3.up*1.75f,new Vector3(.10f,.10f,Vector3.Distance(p,q)),new Color(.26f,.38f,.27f),false,r);rail.transform.localRotation=Quaternion.LookRotation(q-p);
            }
            s.Box("Scoreboard",new Vector3(0,2.8f,11),new Vector3(5,1.6f,.25f),new Color(.08f,.20f,.16f),false,r);
            s.Sign("PINE GROVE  /  BALLPARK",new Vector3(0,2.8f,10.84f),Vector3.zero,.65f,Color.white,r);
        }
    }
    public sealed partial class SurveyCityPreview
    {
        bool batting; float pitchClock,ballFlight; int pitches,baseHits,homeRuns; string baseballCall;
        Transform baseball,bat,pitcher; PreviewAvatar pitcherAvatar; float batSwing; Vector3 plate,pitcherStand,ballStart,ballEnd,returnFromBat; Quaternion fieldRotation;
        void BeginBaseball(){
            var p=locations.Places[4];if(!p.HasLot){message="The ballpark lot is unavailable.";return;}
            if(mode!=Mode.Foot||people.Wanted>0){message="Return on foot after losing police.";return;}
            Stow();gear.Select(0);input.Armed=false;input.Locked=false;people.Unlock();returnFromBat=player.position;fieldRotation=RiverfrontField.Orientation(p);
            plate=RiverfrontField.Home(p);pitcherStand=plate+fieldRotation*Vector3.forward*6.7f;
            ExitAt(plate-fieldRotation*Vector3.right*.67f,fieldRotation.eulerAngles.y);
            if(!baseball)baseball=stage.Part("Practice baseball",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.125f,Color.white,false).transform;
            if(!bat){var t=stage.Part("Batting practice bat",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.065f,.44f,.065f),new Color(.72f,.49f,.25f),false,player);bat=t.transform;}
            if(!pitcher){
                pitcher=stage.Group("Pine Grove practice pitcher",pitcherStand);
                pitcherAvatar=new PreviewAvatar(stage,pitcher,new Color(.18f,.31f,.48f),"Characters/Civilian2");
            }
            pitcher.SetPositionAndRotation(pitcherStand,fieldRotation*Quaternion.Euler(0,180,0));pitcher.gameObject.SetActive(true);
            batting=true;batSwing=0;pitchClock=-1.0f;ballFlight=0;pitches=baseHits=homeRuns=0;baseballCall="Watch the ball. Strike as it crosses the plate.";
            baseball.gameObject.SetActive(true);bat.gameObject.SetActive(true);first=false;pitch=7;message="Pine Grove batting practice";
        }
        void EndBaseball(){
            if(!batting)return;batting=false;
            if(pitcher)pitcher.gameObject.SetActive(false);if(baseball)baseball.gameObject.SetActive(false);if(bat)bat.gameObject.SetActive(false);
            ExitAt(returnFromBat+Vector3.up*.08f,fieldRotation.eulerAngles.y);
            message="Batting challenge complete: "+baseHits+" hits, "+homeRuns+" home runs.";
        }
        void TickBaseball(float dt){
            if(input.Pressed(7)||input.Pressed(0)){EndBaseball();return;}
            pitchClock+=dt;
            if(ballFlight>0){
                ballFlight+=dt;
                float t=ballFlight;
                baseball.position=Vector3.Lerp(ballStart,ballEnd,Mathf.Clamp01(t/1.35f))+Vector3.up*(Mathf.Sin(Mathf.Clamp01(t/1.35f)*Mathf.PI)*3.8f);
                if(t>1.5f){ballFlight=0;pitchClock=-.92f;}
            }else{
                baseball.position=Vector3.Lerp(pitcherStand+Vector3.up*1.4f,plate+Vector3.up*.95f,Mathf.Clamp01(pitchClock/.83f));
                if(input.Pressed(4)||(!Application.isMobilePlatform&&MouseDown())){
                    batSwing=.38f;float timing=Mathf.Abs(pitchClock-.78f);
                    pitches++;
                    if(timing<.19f){
                        baseHits++;bool homer=timing<.065f;if(homer)homeRuns++;
                        baseballCall=homer?"HOME RUN!": "BASE HIT";
                        ballStart=baseball.position;ballEnd=plate+fieldRotation*new Vector3(homer?1:4,0,homer?23:13);ballFlight=.01f;
                    }else{baseballCall=pitchClock<.78f?"EARLY  /  STRIKE":"LATE  /  STRIKE";pitchClock=-.92f;}
                }else if(pitchClock>1.02f){pitches++;baseballCall="STRIKE  /  MISSED PITCH";pitchClock=-.92f;}
            }
            batSwing=Mathf.Max(0,batSwing-dt);float swing=Mathf.Sin((1-batSwing/.38f)*Mathf.PI);
            bat.localPosition=new Vector3(.38f,1.20f,.18f);bat.localRotation=Quaternion.Euler(30,20+swing*120,-30-swing*45);
            avatar.Pose(0,dt,false,batSwing>0?2:-1,1-batSwing/.38f);pitcherAvatar.Pose(0,dt,false,pitchClock>-.35f&&pitchClock<.35f?1:-1,Mathf.Clamp01((pitchClock+.35f)/.7f));
            if(pitches>=10&&ballFlight==0){progress.Earn(baseHits*10+homeRuns*20,false);EndBaseball();}
            focus=Focus;world.Tick(focus,night,visuals.AllowAuxiliaryLights);
        }
        bool MouseDown()=>UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true;
        void LateBaseball(){if(batting&&bat){bat.position=avatar.WeaponHandPosition+bat.up*.34f;}}
        void BaseballHUD(Rect safe){
            var r=new Rect(safe.center.x-164,12,328,82);
            front.Paint(r,front.Ink,8);Center(new Rect(r.x,r.y+5,r.width,24),"PINE GROVE  /  BATTING",17,front.Mint);
            Center(new Rect(r.x,r.y+29,r.width,22),$"{pitches}/10 PITCHES   •   {baseHits} HITS   •   {homeRuns} HR",13,Color.white);
            Center(new Rect(r.x,r.y+52,r.width,24),baseballCall,12,front.Gold);
        }
    }
}
