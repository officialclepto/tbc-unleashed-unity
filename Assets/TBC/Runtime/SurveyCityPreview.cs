using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TBC.Preview
{
    [DisallowMultipleComponent]
    public sealed partial class SurveyCityPreview : MonoBehaviour
    {
        enum Mode{Foot,Car,Flight,Parachute}
        Mode mode;
        PreviewStage stage;DowntownArt art;SurveyRoadNetwork roads;SurveyLocations locations;SurveyCityWorld world;SurveyMap map;SurveyWaterfront waterfront;SurveyClimate climate;
        SurveyFrontEnd front;SurveyGear gear;bool frontOpen=true,started;int inside=-1;Vector2 destinationScroll;
        SurveyNativeCar car;SurveyTraffic traffic;PreviewHelicopter heli;PreviewAvatar avatar;
        PreviewControls input;CityVisuals visuals;CityWeather weather;CityAudio audio;CityProgress progress;
        Transform player,canopy;CharacterController motor;Renderer[] playerRenderers;Camera cam;Light sun;
        Vector3 spawn,focus,lastSafe,lookVelocity;Quaternion spawnHeading;float yaw,pitch=14,orbit,vertical,stamina=100,health=100,fps,comboTime,attackEnd,hitAt,lastCrash=-10,bailConfirm,routeRefresh,stepVolume,strikeQueuedUntil;
        int combo=-1,carVariant;bool hitDone,first,night,showTouch,menu,garage;
        int destination=-1;int[] route=Array.Empty<int>();Vector3 routeOrigin,waypoint;bool hasWaypoint;
        string streetName="Huron Ave";float streetRefresh;
        string message="Explore Huron Avenue. Tap MAP for the real street network.";
        string[] jobNames={"Dead Air","The Missing Verse","Own the Night","Harbor Courier","Air Mail","Riverfront Runner","Southside Delivery","Community Relief"};
        readonly int[][] jobStops={new[]{0,5,3},new[]{3,6,2},new[]{2,4,1},new[]{5,6,4},new[]{8,3,7},new[]{9,10,11},new[]{16,13,12},new[]{14,16,4}};
        readonly int[] rewards={350,550,950,420,600,500,620,700};int job=-1,jobStep,chapters;bool airLeg;
        Transform beacon,routeArrow;float nextRoutePoint;float evadeUntil,evadeReady,impactShake,damageFlash;Vector3 evadeDirection;
        Crowd people;CityContacts040 contacts;HarborReflections reflections;NearFieldGrass meadow;
        bool loadout,focusAim,fireTap,fireHeld,guarding,downHit,pauseApplied,previousMute,headHit,crouched;
        float slideUntil,slideReady;Vector3 slideDirection;
        float guardStart=-10,hitUntil,previousScale=1,triggerBuffer;
        bool mouseCaptured;
        CursorLockMode previousLock;
        bool previousCursor;
        void Capture(bool active){
            if(mouseCaptured==active)return;
            if(active){previousLock=Cursor.lockState;previousCursor=Cursor.visible;}
            Cursor.lockState=active?CursorLockMode.Locked:previousLock;
            Cursor.visible=active?false:previousCursor;mouseCaptured=active;
        }
        void OnApplicationFocus(bool active){
            if(!active){Capture(false);if(started){frontOpen=true;menu=loadout=garage=false;SyncPause(true);}}
        }
        void Contact(RaycastHit contact,bool area,Vector3 position){
            headHit=!area&&gear.HeadHit;
            if(signalActive){SignalContact(contact,area,position);return;}
            if(rangeActive){ScoreRange(contact);return;}
            bool down;
            bool hit=area?people.Pulse(position,player,out down):people.ArcadeShot(contact,player,gear.DamageFor(contact),out down);
            if(!area&&traffic.ShotContact(contact,gear.DamageFor(contact),out var trafficDown)){hit=true;down=trafficDown;people.StoreIncident(player.position);}
            if(hit){hitUntil=Time.time+.18f;downHit=down;headHit=gear.HeadHit;audio.Contact();}
        }
        Vector3 movement;
        bool Paused=>frontOpen||menu||garage||loadout||phone041||gymSelect041||gymDone041||raceDone041||rangeDone||signalDone;
        bool ArmedOutside=>mode==Mode.Foot&&inside<0&&gear.Armed&&!people.SparringActive&&!people.Restrained;
        void SyncPause(bool pause){
            if(pause==pauseApplied)return;
            pauseApplied=pause;
            if(pause){Capture(false);triggerBuffer=0;previousScale=Time.timeScale;previousMute=AudioListener.pause;Time.timeScale=0;AudioListener.pause=true;}
            else{Time.timeScale=previousScale;AudioListener.pause=previousMute;}
        }
        void Equip(int slot){
            if(signalActive&&!SignalHasKit(slot)){message="Find that kit in a gold supply case first.";return;}
            if(rangeActive&&slot==0){message="Choose a firearm for this event.";return;}
            if(mode!=Mode.Foot||people.SparringActive||batting||hockey040||gym041){message="Finish the sparring round first.";return;}
            if(!gear.Select(slot)){message="Unlock the expanded Volt armory for $220.";return;}
            triggerBuffer=0;focusAim=false;people.Unlock();strikeQueuedUntil=attackEnd=0;hitDone=true;
            input.Armed=gear.Armed;message=gear.Label;if(!gear.Armed){crouched=false;slideUntil=0;avatar.ReleaseCombat();}
            if(gear.Armed)pitch=Mathf.Clamp(pitch,-12,3);
        }
        void Stow(){
            avatar?.Restraint(0);
            gear.Holster();avatar?.ReleaseCombat();crouched=false;slideUntil=0;if(motor){motor.height=1.8f;motor.center=Vector3.up*.9f;}triggerBuffer=0;focusAim=fireTap=fireHeld=guarding=false;movement=Vector3.zero;guardStart=-10;
        }
        Vector3 Focus=>mode==Mode.Car?car.Root.position:mode==Mode.Flight?heli.Root.position:player.position;
        bool InVehicle=>mode==Mode.Car||mode==Mode.Flight;
        void Awake(){
            Application.targetFrameRate=60;Screen.orientation=ScreenOrientation.LandscapeLeft;
            stage=new PreviewStage(transform);art=new DowntownArt(stage,true);roads=new SurveyRoadNetwork();locations=new SurveyLocations(roads);
            input=new PreviewControls(new PreviewControls.ActionKey("ENTER",Key.E),new PreviewControls.ActionKey("JUMP",Key.Space),new PreviewControls.ActionKey("RUN",Key.LeftShift),
                new PreviewControls.ActionKey("VIEW",Key.V),new PreviewControls.ActionKey("STRIKE",Key.F),new PreviewControls.ActionKey("LIGHT",Key.L),new PreviewControls.ActionKey("RESET",Key.R),new PreviewControls.ActionKey("USE",Key.Q),new PreviewControls.ActionKey("LOCK",Key.T),new PreviewControls.ActionKey("GEAR",Key.G),new PreviewControls.ActionKey("LOAD",Key.X),new PreviewControls.ActionKey("CROUCH",Key.C));
            input.SurveyTheme=true;
            progress=new CityProgress();chapters=Mathf.Clamp(PlayerPrefs.GetInt("TBC.Survey.Story",0),0,3);
            world=new SurveyCityWorld(roads,stage,art,locations.Reservations);locations.Build(stage,art,roads);waterfront=new SurveyWaterfront(stage,art,roads,locations);world.UseRiverMaterial(waterfront.RiverMaterial);map=new SurveyMap(roads);
            var start=locations.Places[0];world.Tick(start.Road,false,true);Physics.SyncTransforms();spawn=SafeRoadside(start.Road,start.Heading,8);spawnHeading=start.Heading;yaw=spawnHeading.eulerAngles.y;
            player=stage.Group("Clepto native player",spawn+Vector3.up*.15f);player.rotation=spawnHeading;player.gameObject.layer=2;
            motor=player.gameObject.AddComponent<CharacterController>();motor.height=1.8f;motor.radius=.32f;motor.center=Vector3.up*.9f;motor.skinWidth=.035f;motor.stepOffset=.22f;
            avatar=new PreviewAvatar(stage,player,new Color(.14f,.15f,.18f),"Characters/Clepto");playerRenderers=player.GetComponentsInChildren<Renderer>();
            Vector3 carStart=start.Road+start.Heading*Vector3.right*1.6f;car=new SurveyNativeCar(stage,carStart,spawnHeading,0);
            // Safe landing site is the separate concept airfield. An open lot fallback is checked for road clearance.
            var air=locations.Places[8];Vector3 heliStart=air.Lot;
            if(roads.Clearance(heliStart)<7||roads.InWater(heliStart))heliStart=FindOpen(air.Road,8);
            heli=new PreviewHelicopter(stage,heliStart,roads.Min+Vector2.one*3,roads.Max-Vector2.one*3,105,36,roads.Unsafe);
            traffic=new SurveyTraffic(roads,stage);
            var cameraObj=new GameObject("Survey gameplay camera");cameraObj.transform.SetParent(transform,false);cam=cameraObj.AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.13f;cam.fieldOfView=62;cameraObj.AddComponent<AudioListener>();
            gear=new SurveyGear(stage,player,avatar,cam);front=new SurveyFrontEnd(gear.PackWeapons+art.PackSurfaces);reflections=new HarborReflections(transform);
            var light=new GameObject("Port Huron sun");light.transform.SetParent(transform,false);sun=light.AddComponent<Light>();sun.type=LightType.Directional;RenderSettings.sun=sun;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            visuals=new CityVisuals(sun,cam,true,true);weather=new CityWeather(stage);climate=new SurveyClimate(visuals,weather,art,waterfront);audio=new CityAudio(transform,car.Root);
            people=new Crowd(stage,roads,progress);contacts=new CityContacts040(stage,roads,locations);meadow=new NearFieldGrass(transform,roads);
            canopy=stage.Group("Parachute visual",Vector3.up*2.85f,player);stage.Part("Canopy",PrimitiveType.Sphere,new Vector3(0,.45f,0),new Vector3(3.7f,.78f,2.2f),new Color(.94f,.52f,.14f),false,canopy);
            foreach(float x in new[]{-1.25f,1.25f})foreach(float z in new[]{-.55f,.55f}){
                var a=new Vector3(x,.28f,z);var b=new Vector3(x*.2f,-1.7f,z*.2f);
                var rope=stage.Box("Parachute line",(a+b)*.5f,new Vector3(.025f,.025f,Vector3.Distance(a,b)),new Color(.12f,.13f,.15f),false,canopy);rope.transform.localRotation=Quaternion.LookRotation(a-b);
            }
            canopy.gameObject.SetActive(false);
            beacon=stage.Group("Destination beacon",Vector3.zero);stage.Part("Destination light",PrimitiveType.Cylinder,Vector3.up*2.7f,new Vector3(.16f,2.7f,.16f),new Color(1,.67f,.12f),false,beacon);
            stage.Part("Destination ring",PrimitiveType.Cylinder,Vector3.up*.075f,new Vector3(3.5f,.025f,3.5f),new Color(1,.67f,.12f),false,beacon);beacon.gameObject.SetActive(false);
            routeArrow=stage.Group("Street route checkpoint",Vector3.zero);stage.Part("Route guide",PrimitiveType.Sphere,Vector3.up*1.6f,Vector3.one*.65f,new Color(.16f,.86f,.81f),false,routeArrow);routeArrow.gameObject.SetActive(false);
            showTouch=Application.isMobilePlatform;lastSafe=spawn;world.Tick(spawn,false,visuals.AllowAuxiliaryLights);Physics.SyncTransforms();
            cam.transform.position=player.position-player.forward*5+Vector3.up*2;
            cam.transform.LookAt(player.position+Vector3.up*1.22f);splashStart041=Time.unscaledTime;SyncPause(true);
            Debug.Log("TBC Build 041 Overdrive | GIS street graph | native WheelCollider driving | "+Application.unityVersion);
        }
        Vector3 FindOpen(Vector3 p,float clearance){
            for(int radius=9;radius<120;radius+=5)for(int a=0;a<20;a++){
                float angle=a*Mathf.PI/10;var q=p+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                if(roads.InBounds(q)&&!roads.InWater(q)&&roads.Clearance(q)>clearance)return q;
            }
            return p;
        }
        Vector3 SafeRoadside(Vector3 p,Quaternion rot,float offset){
            foreach(float sign in new[]{1f,-1f})for(float d=offset;d<offset+14;d+=2){
                var q=p+rot*Vector3.right*sign*d;
                if(!roads.Unsafe(q)&&!roads.InWater(q)&&!Physics.CheckCapsule(q+Vector3.up*.45f,q+Vector3.up*1.45f,.36f,~(1<<2),QueryTriggerInteraction.Ignore))return q;
            }
            return p;
        }
        void Update(){
            float dt=Mathf.Min(Time.deltaTime,.06f);impactShake=Mathf.MoveTowards(impactShake,0,dt*3);damageFlash=Mathf.MoveTowards(damageFlash,0,dt*1.5f);fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.deltaTime),dt*2);
            fireTap=fireHeld=guarding=false;
            Capture(Application.isFocused&&!Application.isMobilePlatform&&ArmedOutside&&!Paused&&Mouse.current!=null&&Keyboard.current?.leftAltKey.isPressed!=true);
            input.Practice=(Competitive&&!Dropping)||race041;input.NearVehicle=mode==Mode.Foot&&!Competitive&&!gym041&&inside<0&&(Vector3.Distance(player.position,car.Root.position)<3.6f||Vector3.Distance(player.position,heli.Root.position)<4.8f);input.NearDoor=mode==Mode.Foot&&!Competitive&&!gym041&&(inside>=0||Vector3.Distance(Flat(player.position),locations.Places[1].Marker)<8||Vector3.Distance(Flat(player.position),locations.Places[2].Marker)<8);input.Deploying=Dropping;input.ReservedHud0411=HotbarVisible0411()?HotbarScreen0411():new Rect();PollHotbar0411();input.Poll(mode==Mode.Car,mode==Mode.Flight,Paused||rangeDone);
            var keyboard=Keyboard.current;
            if(keyboard!=null){
                if(keyboard.escapeKey.wasPressedThisFrame&&started){if(loadout||menu||garage||phone041){loadout=menu=garage=phone041=false;}
                    else if(front.Settings)front.Settings=false;
                    else frontOpen=!frontOpen;}
                if(!frontOpen&&!loadout&&!Competitive&&keyboard.tabKey.wasPressedThisFrame){menu=!menu;garage=false;}
                if(keyboard.bKey.wasPressedThisFrame)CycleWeather();
                if(keyboard.oKey.wasPressedThisFrame){climate.ToggleAuto();message=climate.Automatic?"Automatic weather enabled.":"Automatic weather paused."; }
                if(keyboard.pKey.wasPressedThisFrame)visuals.Cycle();
                if(keyboard.kKey.wasPressedThisFrame)showTouch=!showTouch;
                if(!frontOpen&&!loadout&&!Competitive&&keyboard.mKey.wasPressedThisFrame){menu=!menu;garage=false;}
            }
            SyncPause(Paused);
            if(Paused||rangeDone)return;
            if(input.Pressed(5)){climate.NextTime();message="Time: "+climate.Clock;}
            climate.Tick(dt);night=climate.Night;
            if(gym041){TickGym041(dt);return;}if(race041){TickRace041(dt);return;}
            if(input.Pressed(6)){Restart();return;}
            if(batting){TickBaseball(dt);return;}
            if(hockey040){TickHockey040(dt);return;}
            if(signalActive&&TickSignalDeployment(dt))return;
            if(mode==Mode.Foot){
                if(input.Pressed(9)){if(signalActive){for(int i=1;i<=gear.Available;i++){int next=(gear.Selected+i)%gear.Available;if(SignalHasKit(next)){Equip(next);break;}}}else Equip(Competitive?1+gear.Selected%(gear.Available-1):(gear.Selected+1)%gear.Available);}
                if(keyboard!=null){
                    if(keyboard.digit1Key.wasPressedThisFrame)Equip(0);
                    if(keyboard.digit2Key.wasPressedThisFrame)Equip(1);
                    if(keyboard.digit3Key.wasPressedThisFrame)Equip(2);
                    if(keyboard.digit4Key.wasPressedThisFrame)Equip(3);
                    if(keyboard.digit5Key.wasPressedThisFrame)Equip(4);
                    if(keyboard.digit6Key.wasPressedThisFrame)Equip(5);
                    if(keyboard.digit7Key.wasPressedThisFrame)Equip(6);
                    if(keyboard.digit8Key.wasPressedThisFrame)Equip(7);
                    if(keyboard.iKey.wasPressedThisFrame&&inside<0&&!people.SparringActive){loadout=true;SyncPause(true);return;}
                }
                if(ArmedOutside&&input.Pressed(8))focusAim=!focusAim;
                if(ArmedOutside&&input.Pressed(10)&&!gear.Reload()&&gear.Empty)message="Out of ammo. Restock at Volt Sporting Goods.";
            }
            bool firing=input.IsHeld(4)||mouseCaptured&&Mouse.current?.leftButton.isPressed==true||triggerBuffer>Time.time;
            bool wantsAim=ArmedOutside&&(focusAim||Mouse.current?.rightButton.isPressed==true||gear.FireStyle==1&&firing);
            gear.Stance(crouched,Time.time<slideUntil);
            gear.Tick(dt,wantsAim,input.Move.magnitude,input.IsHeld(2)&&!firing&&stamina>3);
            audio.ReloadProgress(ArmedOutside?gear.ReloadPhase:0);
            if(gear.AdvanceRocket(dt,out var rocketHit,out var blast)){
                audio.Detonate();impactShake=Mathf.Max(impactShake,Mathf.Clamp01(1-Vector3.Distance(blast,Focus)/28)*.38f);
                Contact(rocketHit,true,blast);
            }
            input.Armed=gear.Armed;
            if(input.Pressed(3)){if(mode==Mode.Car)CycleCarView0411();else first=!first;}
            if(!Competitive&&inside>=0&&SurveyDistrictArt.Retail(inside)&&input.Pressed(4)&&Time.time>storeIncidentReady){
                storeIncidentReady=Time.time+60;
                progress.Earn(75,false);people.StoreIncident(player.position);message="Store incident reported. +$75 / wanted alert.";
            }
            if(input.Pressed(0)&&!Competitive&&!people.Restrained)EnterExit();
            if(input.Pressed(7)&&!Competitive&&!people.Restrained){
                if(mode==Mode.Foot&&people.Target&&!gear.Armed&&Time.time>=attackEnd)guardStart=Time.time;
                else if(!people.Target)Use();
            }
            if(mode!=Mode.Foot)people.Unlock();
            var look=input.Look*Mathf.Lerp(1,gear.Selected==6?.32f:.52f,gear.Aim);
            if(gear.Assist&&ArmedOutside&&gear.Aim>.40f&&!Competitive&&look.sqrMagnitude>.001f)look*=people.TouchDrag(cam);
            if(InVehicle){orbit=Mathf.Clamp(orbit+look.x*.16f,-125,125);if(Mathf.Abs(look.x)<.01f)orbit=Mathf.MoveTowards(orbit,0,dt*25);}else yaw+=look.x*.17f;
            pitch=Mathf.Clamp(pitch-look.y*.16f,ArmedOutside?-50:-12,65);
            if(mode==Mode.Foot||mode==Mode.Parachute)Walk(dt);
            else if(mode==Mode.Flight){heli.Tick(true,input.Move,input.IsHeld(2),input.IsHeld(1),dt);stamina=Mathf.Min(100,stamina+dt*12);}
            else {stamina=Mathf.Min(100,stamina+dt*12);stepVolume=0;}
            if(!signalActive&&mode!=Mode.Flight)heli.Tick(false,Vector2.zero,false,false,dt);
            focus=Focus;
            if(Time.time>streetRefresh){streetRefresh=Time.time+.7f;StreetReadout();}
            if(!Competitive&&mode!=Mode.Flight&&mode!=Mode.Parachute&&(roads.Unsafe(focus)||world.CrossingUnsafe(focus)||focus.y<-4)){Recover("Recovered from water or map boundary.");return;}
            if(mode==Mode.Foot&&inside>=0&&Vector3.Distance(Flat(focus),locations.Places[inside].Lot)>8.8f){inside=-1;message="Back outside.";}
            if(mode==Mode.Foot&&inside<0&&!Competitive)for(int i=0;i<locations.Places.Length;i++){
                    if(!SurveyDistrictArt.Enterable(i))continue;
                var room=locations.Places[i];if(!room.HasLot||Vector3.Distance(Flat(focus),room.Lot)>7.5f)continue;
                var away=Flat(room.Lot-room.Road).normalized;var local=Quaternion.Inverse(Quaternion.LookRotation(away))*Flat(focus-room.Lot);
                if(Mathf.Abs(local.x)<5.6f&&Mathf.Abs(local.z)<6.1f){inside=i;Stow();people.Unlock();message="Inside "+room.Name+" — USE near counter or exit.";break;}
            }
            if(mode==Mode.Foot&&!Competitive&&motor.isGrounded&&inside<0&&!roads.Unsafe(focus)&&!roads.InWater(focus))lastSafe=player.position;
            if(car.Condition.LastImpactTime>lastCrash){lastCrash=car.Condition.LastImpactTime;if(mode==Mode.Car){audio.Crash();if(Racing)runPenalty+=2;impactShake=Mathf.Clamp01(car.Condition.LastDamage/22);damageFlash=1;message=$"{car.Condition.ImpactZone} IMPACT  −{car.Condition.LastDamage:0}%";}}
            if(mode==Mode.Car&&car.Fuel<.01f&&car.Speed<1)message="Out of fuel — use a service marker or reset.";
            if(mode==Mode.Car&&Vector3.Dot(car.Root.up,Vector3.up)<.15f&&car.Speed<.7f)message="Vehicle overturned. R to recover.";
            input.Locked=mode==Mode.Foot&&people.Target!=null;
            float priorHealth=health;
            contacts.Tick(focus,player,dt,inside<0&&!Competitive);
            if(inside<0&&!Competitive&&traffic.PatrolContact(focus))people.PatrolSighting(focus);
            if(inside<0&&!Competitive)people.Tick(focus,player,mode==Mode.Foot,car,mode==Mode.Car,dt,ref health,guarding,guardStart);
            if(signalActive){TickSignal(dt);Physics.SyncTransforms();if(signalDone)return;}
            if(people.ConsumeOfficerShot())audio.DistantShot(14);if(health<priorHealth){avatar.React();damageFlash=.8f;impactShake=.18f;}
            if(people.ConsumeArrested()){Recover("Released from county booking. USE to leave.",false,SurveyDistrictArt.Jail);return;}
            if(people.ConsumeSparringWin()){progress.Earn(125,false);audio.Reward();message="Sparring round won! +$125";}
            if(!signalActive&&health<=0){progress.Spend(Mathf.Min(50,progress.Credits));Recover("Medical treatment complete. USE to leave.",true,SurveyDistrictArt.Hospital);return;}
            world.Tick(focus,night,visuals.AllowAuxiliaryLights);meadow.Tick(focus,visuals.AllowAuxiliaryLights,visuals.UseReflections,climate.Snow);reflections.Tick(focus,visuals.UseReflections);weather.Tick(rangeActive?spawn:focus,cam.transform.right,dt,!visuals.AllowAuxiliaryLights);
            if(!signalActive)car.VisualTick(night,visuals.AllowAuxiliaryLights);audio.Tick(mode==Mode.Car,car.Speed,mode==Mode.Foot?stepVolume:0,car.Throttle,dt);audio.Flight(mode==Mode.Flight,dt);audio.Weather(climate.WeatherIndex==2?climate.Wetness:0,dt);
            if(rangeActive){TickRange();Physics.SyncTransforms();}else if(Racing)TickRun();else UpdateNavigation();
            if(job==4&&jobStep==1&&mode==Mode.Flight&&Vector3.Distance(Flat(focus),locations.Places[3].Road)<30&&heli.Altitude>10){airLeg=true;NextJob();}
        }
        void FixedUpdate(){
            if(signalActive||gym041||car==null||input==null||Paused)return;
            if(race041){car.Tick(input.Move,Time.time>=raceStart041,Time.time<raceStart041||input.IsHeld(1),false,Time.fixedDeltaTime,input.IsHeld(8));TickRaceRivals041(Time.fixedDeltaTime);return;}
            car.Tick(input.Move,mode==Mode.Car&&!OnGrid,OnGrid||input.IsHeld(1),climate!=null&&climate.Slippery,Time.fixedDeltaTime,input.IsHeld(8));
            traffic?.Tick(Focus,Time.fixedDeltaTime,visuals!=null&&visuals.AllowAuxiliaryLights,people!=null?people.Wanted:0);
        }
        static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
        void Walk(float dt){
            avatar.Restraint(0);
            if(people.Restrained&&!Competitive&&mode==Mode.Foot){
                bool escaped=people.Resist(input.Pressed(1)||input.Pressed(4),dt);
                if(escaped){message="Broke free — move!";impactShake=.28f;avatar.Restraint(0);return;}
                avatar.Restraint(Mathf.Clamp01(people.ArrestProgress*4));avatar.Pose(0,dt,true);
                movement=Vector3.zero;motor.Move(Vector3.down*2*dt);stepVolume=0;fireTap=fireHeld=false;return;
            }
            Vector3 direction=Quaternion.Euler(0,yaw,0)*new Vector3(input.Move.x,0,input.Move.y);
            if(!people.Target&&!gear.Armed&&direction.sqrMagnitude>.015f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*13));
            if(mode==Mode.Parachute){
                vertical=-4.6f;motor.Move((direction*6+Vector3.up*vertical)*dt);avatar.AirPose0411(false,input.Move,dt);stepVolume=0;
                if(motor.isGrounded||player.position.y<.24f){canopy.gameObject.SetActive(false);mode=Mode.Foot;vertical=0;avatar.EndAir0411(true);if(roads.Unsafe(player.position))Recover("Parachute recovery from water.");else message="Parachute landing complete.";}
                return;
            }
            // F auto-acquires a nearby visible opponent. T / LOCK toggles without attacking.
            if(gear.Armed||Competitive)people.Unlock();else people.MaintainLock(player);
            if(input.Pressed(8)&&!gear.Armed&&!Competitive){
                if(people.Target){people.Unlock();message="Target released.";}
                else message=people.Acquire(player,Quaternion.Euler(0,yaw,0)*Vector3.forward,5.5f)?"Target locked — circle, guard or strike.":"No nearby target in sight.";
            }
            if(gear.Armed){
                var mouse=Mouse.current;
                bool aimingMouse=mouse!=null&&mouseCaptured&&Cursor.lockState==CursorLockMode.Locked;
                fireTap=input.Pressed(4)||(aimingMouse&&mouse.leftButton.wasPressedThisFrame);
                fireHeld=input.IsHeld(4)||(aimingMouse&&mouse.leftButton.isPressed);
                if(fireTap&&!gear.Reloading&&ArmedOutside)triggerBuffer=Time.time+.40f;
                if(triggerBuffer>Time.time&&!gear.Reloading)fireTap=true;
                if(fireTap&&inside>=0)message="Equipment disabled indoors.";
                else if(fireTap&&gear.Empty)message="Out of ammo. Restock at Volt Sporting Goods.";
            }else if(!Competitive&&input.Pressed(4)&&inside<0)strikeQueuedUntil=Time.time+.32f;
            int nextCombo=Time.time-comboTime<1.05f?(combo+1)%4:0;
            bool wantsStrike=Time.time>=evadeUntil&&inside<0&&!gear.Armed&&strikeQueuedUntil>=Time.time&&strikeQueuedUntil>0&&Time.time>=attackEnd&&stamina>=(nextCombo==3?13:7);
            if(wantsStrike&&!people.Target)people.Acquire(player,Quaternion.Euler(0,yaw,0)*Vector3.forward);
            var target=people.Target;input.Locked=target!=null;
            if(target){
                var axis=Flat(target.position-player.position).normalized;
                if(axis.sqrMagnitude>.001f){
                    player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(axis),1-Mathf.Exp(-dt*28));
                    yaw=Mathf.LerpAngle(yaw,Quaternion.LookRotation(axis).eulerAngles.y,1-Mathf.Exp(-dt*12));
                    var right=Vector3.Cross(Vector3.up,axis);
                    direction=Vector3.ClampMagnitude(axis*input.Move.y+right*input.Move.x,1);
                    if(Vector3.Distance(Flat(target.position),Flat(player.position))<1.08f&&input.Move.y>0)direction=right*input.Move.x;
                }
            }
            if(gear.Armed)player.rotation=Quaternion.Euler(0,yaw,0);
            if(!wantsStrike&&target&&input.Pressed(1)&&Time.time>=evadeReady&&Time.time>=attackEnd&&stamina>=16&&motor.isGrounded){
                evadeDirection=direction.sqrMagnitude>.04f?direction.normalized:-player.forward;evadeUntil=Time.time+.28f;evadeReady=Time.time+.85f;stamina-=16;message="Quick step";
            }
            if(mode==Mode.Foot&&inside<0&&input.Pressed(11)&&motor.isGrounded){
                if(!crouched&&Time.time>=slideReady&&input.IsHeld(2)&&direction.sqrMagnitude>.3f){
                    crouched=true;slideDirection=direction.normalized;slideUntil=Time.time+.58f;slideReady=Time.time+1.6f;
                }else if(!crouched)crouched=true;
                else if(Time.time>=slideUntil&&!Physics.CheckCapsule(player.position+Vector3.up*.89f,player.position+Vector3.up*1.42f,.30f,~(1<<2),QueryTriggerInteraction.Ignore))crouched=false;
            }
            bool sliding=Time.time<slideUntil;
            if(sliding)direction=slideDirection;
            float height=crouched?1.23f:1.8f;
            motor.height=Mathf.MoveTowards(motor.height,height,dt*6);motor.center=Vector3.up*(motor.height*.5f);
            bool evade=Time.time<evadeUntil;
            if(evade)direction=evadeDirection;
            bool sprint=!crouched&&!sliding&&!target&&(!gear.Armed||(!fireTap&&!fireHeld&&!gear.Reloading))&&gear.Aim<.2f&&input.IsHeld(2)&&stamina>3&&direction.sqrMagnitude>.02f;bool guard=target&&!gear.Armed&&!evade&&!wantsStrike&&input.IsHeld(7)&&Time.time>=attackEnd;guarding=guard;
            if(sprint)stamina=Mathf.Max(0,stamina-dt*13);else stamina=Mathf.Min(100,stamina+dt*10);
            if(motor.isGrounded){vertical=-2;if(!Competitive&&input.Pressed(1)&&stamina>6&&!target){vertical=5.3f;stamina-=6;}}
            else vertical-=18*dt;
            bool punching=Time.time<attackEnd;float speed=sliding?Mathf.Lerp(3.1f,7.1f,Mathf.Clamp01((slideUntil-Time.time)/.58f)):evade?6.6f:punching?1.25f:guard?1.75f:target?2.1f:sprint?5.8f:2.85f*gear.MoveScalar;
            float accel=motor.isGrounded?(direction.sqrMagnitude<.01f?33:24):8;
            movement=evade?direction*speed:Vector3.MoveTowards(movement,direction*speed,dt*accel);
            var before=player.position;motor.Move((movement+Vector3.up*vertical)*dt);
            float traveled=Flat(player.position-before).magnitude/Mathf.Max(.001f,dt);
            stepVolume=motor.isGrounded?Mathf.Clamp01(traveled/5.8f):0;
            if(wantsStrike){
                strikeQueuedUntil=0;combo=nextCombo;comboTime=Time.time;
                bool kicking=combo==3&&avatar.ProceduralKick;
                attackEnd=Time.time+(kicking?.78f:combo==3?.64f:.43f);
                hitAt=Time.time+(kicking?.32f:combo==3?.26f:.17f);
                hitDone=false;stamina=Mathf.Max(0,stamina-(combo==3?13:7));
                if(!target&&direction.sqrMagnitude<.02f)player.rotation=Quaternion.Euler(0,yaw,0);
                audio.Strike();message=kicking?"Front kick":new[]{"Jab","Cross","Hook","Uppercut"}[combo];
            }
            if(!hitDone&&attackEnd>0&&Time.time>=hitAt){hitDone=true;var result=people.Strike(player,combo,combo==3&&avatar.ProceduralKick);if(result!=null){audio.Contact();impactShake=combo==3?.18f:.09f;message=result;}else message="Missed — close the distance.";}
            float phase=Mathf.Clamp01((Time.time-comboTime)/Mathf.Max(.01f,attackEnd-comboTime));
            avatar.Pose(Mathf.Clamp01(traveled/5.8f),dt,guard||ArmedOutside||target||Time.time<attackEnd,Time.time<attackEnd?combo:-1,phase,metersPerSecond:traveled);
            avatar.CombatState(dt,ArmedOutside,gear.Selected,input.Move,traveled,sprint,crouched,!motor.isGrounded);
            avatar.StreetState(dt,traveled,sprint,ArmedOutside,guard,!motor.isGrounded,gear.ReloadPhase,pitch,
                evade?Vector3.Dot(evadeDirection,player.right):0,damageFlash,gear.Kick);
        }
        void EnterExit(){
            if(mode==Mode.Car){
                if(car.Speed>1.7f){message="Stop before leaving the car.";return;}
                var side=car.Root.position+car.Root.right*1.95f;if(!Physics.Raycast(side+Vector3.up*1.3f,Vector3.down,out var ground,3.5f,~(1<<2),QueryTriggerInteraction.Ignore)){message="No safe place to exit.";return;}
                side.y=ground.point.y+.13f;
                if(Physics.CheckCapsule(side+Vector3.up*.34f,side+Vector3.up*1.45f,.31f,~(1<<2),QueryTriggerInteraction.Ignore)||roads.Unsafe(side)){message="Exit blocked.";return;}
                ExitAt(side,car.Root.eulerAngles.y);return;
            }
            if(mode==Mode.Flight){
                if(heli.ExitPoint(out var p)){ExitAt(p,heli.Root.eulerAngles.y);return;}
                if(heli.Altitude<12){message="Land on clear ground before exiting.";return;}
                if(Time.time>bailConfirm){bailConfirm=Time.time+2.5f;message="Press ENTER/EXIT again to deploy parachute.";return;}
                var drop=heli.Root.position+heli.Root.right*2.5f+Vector3.up*.8f;ExitAt(drop,heli.Root.eulerAngles.y);mode=Mode.Parachute;canopy.gameObject.SetActive(true);first=false;heli.Reset();message="Parachute deployed. Steer to dry land. Helicopter returned to airfield.";return;
            }
            if(mode==Mode.Parachute)return;
            if(inside==2){UseHome040();return;}
            float dCar=Vector3.Distance(player.position,car.Root.position),dHeli=Vector3.Distance(player.position,heli.Root.position);
            if(dHeli<4.8f&&dHeli<dCar){Stow();mode=Mode.Flight;player.gameObject.SetActive(false);motor.enabled=false;orbit=0;first=false;message="SHIFT/UP climb • SPACE/DOWN descend • ENTER twice to parachute above 12m.";if(job==4&&jobStep==0&&Vector3.Distance(Flat(heli.Root.position),locations.Places[8].Lot)<120)NextJob();return;}
            if(dCar<3.6f){Stow();mode=Mode.Car;player.gameObject.SetActive(false);motor.enabled=false;ResetCarView0411();message="Drive: WASD or GAS / REVERSE + joystick. BRAKE to stop.";return;}
            if(inside<0&&people.Wanted==0&&Vector3.Distance(Flat(Focus),locations.Places[1].Marker)<8&&!people.SparringActive){gear.Select(0);Stow();message=people.StartSparring(player)?"Arena sparring — guard, circle and counter.":"Move to a clear space near the arena.";return;}
            if(inside<0&&Vector3.Distance(Flat(Focus),locations.Places[2].Marker)<8){garage=true;message="Choose a vehicle.";return;}
            message="Approach the coupe or helicopter to enter.";
        }
        void ExitAt(Vector3 p,float angle){
            if(Racing)StopRun();Stow();people?.Unlock();mode=Mode.Foot;avatar.EndAir0411();player.gameObject.SetActive(true);motor.enabled=false;player.SetPositionAndRotation(p,Quaternion.Euler(0,angle,0));motor.enabled=true;yaw=angle;vertical=0;first=false;stepVolume=0;attackEnd=0;strikeQueuedUntil=0;hitDone=true;message="On foot.";
        }
        void Use(){
            if(mode==Mode.Parachute)return;
            if(mode==Mode.Car&&car.Speed<1.4f){
                for(int i=LandmarkArt040.GasNorth;i<=LandmarkArt040.GasSouth;i++){
                    var gas=locations.Places[i];if(!gas.HasLot||Vector3.Distance(Flat(Focus),gas.Lot)>13)continue;
                    int cost=Mathf.CeilToInt((100-car.Fuel)*.65f);
                    if(cost==0){message="Tank is already full.";return;}
                    if(progress.Spend(cost)){car.Refuel();audio.Reward();message="Refueled for $"+cost;}else message="Refueling costs $"+cost;return;
                }
            }
            if(mode==Mode.Foot&&inside==2){UseHome040();return;}
            if(mode==Mode.Foot&&inside>=0){
                var room=locations.Places[inside];
                var axis=(room.Road-room.Lot).normalized;
                if(Vector3.Distance(Flat(player.position),room.Lot+axis*4.8f)<2.4f||inside==SurveyDistrictArt.Jail||inside==SurveyDistrictArt.Station||inside==SurveyDistrictArt.Hospital){
                    int old=inside;inside=-1;ExitAt(room.Marker+Vector3.up*.18f,Quaternion.LookRotation(axis).eulerAngles.y);message="Left "+locations.Places[old].Name;return;
                }
                if(Vector3.Distance(Flat(player.position),room.Lot)>5.5f){message="Walk toward the service counter or exit." ;return;}
                if(SurveyDistrictArt.Retail(inside)){if(progress.Spend(15)){health=stamina=100;message="Supplies purchased — health restored.";}else message="Supplies cost $15.";}
                else if(inside==SurveyDistrictArt.Armory)message=gear.Purchase(progress);
                
                return;
            }
            if(mode==Mode.Foot&&job<0&&people.Wanted==0){
                int contactJob=contacts.Interact(player.position,out var friend);
                if(contactJob>=0){StartJob(contactJob);message=friend+": Can you help with this community delivery? Follow the waypoint.";return;}
            }
            if(job>=0&&jobStep<jobStops[job].Length){
                int place=jobStops[job][jobStep];
                if(Vector3.Distance(Flat(Focus),locations.Places[place].Marker)<8){
                    if(job==4&&jobStep==0){if(mode!=Mode.Flight){message="Board helicopter and press USE / Q to collect air mail.";return;}}
                    else if(mode!=Mode.Foot){message="Land / park and exit to interact.";return;}
                    NextJob();return;
                }
                if(job==4&&jobStep==0&&mode==Mode.Flight&&Vector3.Distance(Flat(Focus),Flat(heli.Root.position))<1&&heli.Altitude<4){NextJob();return;}
            }
            if(Vector3.Distance(Flat(Focus),locations.Places[2].Marker)<8){
                if(mode==Mode.Car&&car.Speed<1.2f){car.Condition.Repair();message="Garage repaired vehicle.";return;}
                if(mode==Mode.Foot){EnterHome040();return;}
            }
            if(mode==Mode.Foot&&Vector3.Distance(Flat(Focus),locations.Places[4].Marker)<8&&!people.SparringActive&&people.Wanted==0){
                BeginBaseball();return;
            }
            if(mode==Mode.Foot&&people.Wanted==0&&Vector3.Distance(Flat(Focus),locations.Places[1].Marker)<8&&!people.SparringActive){
                BeginHockey040();return;
            }
            if(mode==Mode.Foot){
                for(int i=0;i<locations.Places.Length;i++){
                    if(!SurveyDistrictArt.Enterable(i))continue;
                    var p=locations.Places[i];if(p.HasLot&&Vector3.Distance(Flat(Focus),p.Marker)<4.8f){EnterInterior(i);return;}
                }
            }
            message=mode==Mode.Foot?"Hold USE / Q to guard; interact near a marker.":"Visit a marked destination.";
        }
        float storeIncidentReady;
        void EnterInterior(int i){
            var room=locations.Places[i];if(!room.HasLot)return;
            inside=i;Stow();people.Unlock();var axis=(room.Road-room.Lot).normalized;
            ExitAt(room.Lot+axis*2.5f+Vector3.up*.18f,Quaternion.LookRotation(-axis).eulerAngles.y);
            if(i==SurveyDistrictArt.Hospital)health=stamina=100;
            message=SurveyDistrictArt.Retail(i)?"USE: buy supplies ($15). STRIKE: fictional store incident. Exit near doorway.":i==SurveyDistrictArt.Armory?"USE: unlock rifle + Atlas ($220) or reload supplies ($30).":i==SurveyDistrictArt.Jail||i==SurveyDistrictArt.Station?"Booking lobby — USE to leave.":"Medical care — USE near front door to leave.";
        }
        void ChangeCar(int variant){
            if(mode!=Mode.Foot)return;var h=locations.Places[2];var toward=(h.Road-h.Lot).normalized;Quaternion lotHeading=toward.sqrMagnitude>.01f?Quaternion.LookRotation(-toward):h.Heading;Vector3 spot=h.Lot+lotHeading*SurveyPoplarHouse.DrivewayPark;Quaternion parkedHeading=Quaternion.LookRotation(toward.sqrMagnitude>.01f?toward:lotHeading*Vector3.back);
            if(Vector3.Distance(Flat(player.position),spot)<3){message="Move away from the road before changing car.";return;}
            audio?.Dispose();car.Dispose();car.Root.gameObject.SetActive(false);Destroy(car.Root.gameObject);
            carVariant=variant;car=new SurveyNativeCar(stage,spot,parkedHeading,variant);audio=new CityAudio(transform,car.Root);lastCrash=-10;garage=false;message=car.Name+" is parked outside the Poplar garage.";
        }
        void ResetToHome(){if(batting)EndBaseball();if(hockey040)EndHockey040();CloseHome040();inside=-1;job=-1;jobStep=0;ClearWaypoint();airLeg=false;heli.Reset();var h=locations.Places[0];car.Reset(h.Road+h.Heading*Vector3.right*1.6f,h.Heading);ExitAt(spawn+Vector3.up*.16f,spawnHeading.eulerAngles.y);health=stamina=100;people.Clear();canopy.gameObject.SetActive(false);message="City reset; saved cash and story progress preserved.";}
        float outcomeUntil;string outcome;
        void Recover(string reason,bool medical=false,int facility=-1){
            CloseHome040();inside=-1;
            if(facility>=0){
                outcome=medical?"TREATED    /    RIVER MEDICAL":"ARRESTED    /    COUNTY BOOKING";outcomeUntil=Time.time+3;
                job=-1;jobStep=0;ClearWaypoint();airLeg=false;people.Suspend();Stow();
                if(mode==Mode.Flight)heli.Reset();
            }
            var p=medical?locations.Places[SurveyDistrictArt.Hospital].Marker:roads.Unsafe(lastSafe)?spawn:lastSafe;
            if(facility>=0&&locations.Places[facility].HasLot)p=locations.Places[facility].Marker;
            world.Tick(p,night,visuals.AllowAuxiliaryLights);Physics.SyncTransforms();
            if(mode==Mode.Car){int e=roads.NearestEdge(Flat(car.Root.position),true);var edge=roads.Edges[e];var a=roads.Nodes[edge.a].Position;var b=roads.Nodes[edge.b].Position;var q=Quaternion.LookRotation(b-a);car.Reset(Vector3.Lerp(a,b,.5f)+q*Vector3.right*1.5f,q);}
            if(Physics.CheckCapsule(p+Vector3.up*.34f,p+Vector3.up*1.45f,.31f,~(1<<2),QueryTriggerInteraction.Ignore))p=SafeRoadside(p,Quaternion.Euler(0,yaw,0),5);
            ExitAt(p+Vector3.up*.15f,yaw);canopy.gameObject.SetActive(false);health=stamina=100;people.Clear();if(facility>=0&&locations.Places[facility].HasLot)EnterInterior(facility);message=reason;
        }
        void CycleWeather(){climate.NextWeather();message="Weather transitioning: "+climate.Label;}
        void StartJob(int index){
            if(index<3&&index>chapters){message="Complete the previous story chapter.";return;}
            job=index;jobStep=0;airLeg=false;SetDestination(jobStops[job][0]);menu=false;message=index==4?"Board the helicopter at the north airfield.":"Story: "+jobNames[job]+". Follow the amber waypoint.";
        }
        void NextJob(){
            jobStep++;
            if(jobStep>=jobStops[job].Length){
                if(job==4&&!airLeg){jobStep=1;SetDestination(jobStops[job][1]);message="Complete the airborne leg before landing.";return;}
                int reward=rewards[job];progress.Earn(reward,true);if(job<3&&job==chapters){chapters++;PlayerPrefs.SetInt("TBC.Survey.Story",chapters);PlayerPrefs.Save();}
                message=jobNames[job]+" completed! +$"+reward;audio.Reward();job=-1;ClearWaypoint();return;
            }
            SetDestination(jobStops[job][jobStep]);message=job==4&&jobStep==1?"Fly over Edison waterfront above 10m.":job==4&&jobStep==2?"Land near the lighthouse and deliver on foot.":"Next stop: "+locations.Places[jobStops[job][jobStep]].Name;
        }
        void QuickTravel(int index){
            if(people.Wanted>0){message="Lose police attention before travelling.";menu=false;return;}
            if(mode!=Mode.Foot){message="Exit vehicle before travelling.";return;}
            var place=locations.Places[index];var p=place.Marker+Vector3.up*.18f;
            world.Tick(p,night,visuals.AllowAuxiliaryLights);Physics.SyncTransforms();
            if(roads.Unsafe(p)||Physics.CheckCapsule(p+Vector3.up*.34f,p+Vector3.up*1.45f,.32f,~(1<<2),QueryTriggerInteraction.Ignore))p=SafeRoadside(place.Road,place.Heading,5)+Vector3.up*.18f;
            if(hockey040)EndHockey040();CloseHome040();inside=-1;job=-1;airLeg=false;ClearWaypoint();ExitAt(p,(index>=9||index==2)?Quaternion.LookRotation(index==11?Vector3.right:Flat(place.Lot-p)).eulerAngles.y:place.Heading.eulerAngles.y);menu=false;message="Arrived at "+place.Name+". Vehicle remains parked.";
        }
        void SetDestination(int index){if(Racing)StopRun();destination=index;SetWaypoint(locations.Places[index].Marker);}
        void SetWaypoint(Vector3 point){
            pinName="Street pin";waypoint=point;hasWaypoint=true;beacon.position=waypoint;beacon.gameObject.SetActive(true);
            RecalculateRoute();
        }
        void ClearWaypoint(){hasWaypoint=false;destination=-1;route=Array.Empty<int>();beacon.gameObject.SetActive(false);routeArrow.gameObject.SetActive(false);}
        void RecalculateRoute(){
            routeOrigin=Flat(Focus);route=roads.Route(roads.NearestNode(Focus),roads.NearestNode(waypoint));routeRefresh=Time.time+1.45f;nextRoutePoint=0;cueRefresh=0;
            if(route.Length>1){
                var firstPoint=roads.Nodes[route[0]].Position;var along=roads.Nodes[route[1]].Position-firstPoint;
                if(Vector3.Dot(routeOrigin-firstPoint,along)>0)nextRoutePoint=1;
            }
        }
        void UpdateNavigation(){
            if(!hasWaypoint)return;
            if(Time.time>routeRefresh&&Vector3.Distance(Flat(focus),routeOrigin)>18)RecalculateRoute();
            int next=Mathf.Clamp((int)nextRoutePoint,0,Mathf.Max(0,route.Length-1));
            while(next<route.Length-1&&Vector3.Distance(Flat(focus),roads.Nodes[route[next]].Position)<12)next++;
            nextRoutePoint=next;NextTurn(next);if(route.Length>0){routeArrow.position=roads.Nodes[route[next]].Position;routeArrow.gameObject.SetActive(true);}
            if(job<0&&Vector3.Distance(Flat(focus),waypoint)<6){ClearWaypoint();message="Waypoint reached.";}
        }
        void LateUpdate(){
            if(!cam||player==null||Paused||rangeDone)return;
            if(gym041)gymAvatar041?.LatePose();
            if(signalActive&&dropPhase==DropPhase.Aircraft&&transport){
                var aircraftFocus=transport.position+Vector3.up*.5f;
                var aircraftCamera=aircraftFocus-transport.forward*23+transport.right*10+Vector3.up*9;
                cam.transform.position=aircraftCamera;cam.transform.LookAt(aircraftFocus+transport.forward*3);
                cam.fieldOfView=68;gear.Show(false);LateSignal();return;
            }
            avatar.LatePose();people?.LatePose();contacts?.LatePose();if(batting){pitcherAvatar?.LatePose();LateBaseball();}if(hockey040)LateHockey040();
            if(signalActive)LateSignal();
            if(mode==Mode.Car){DriveCamera0411();gear.Show(false);return;}
            if(mode==Mode.Flight)yaw=Mathf.LerpAngle(yaw,heli.Root.eulerAngles.y,1-Mathf.Exp(-Time.deltaTime*4));
            float angle=yaw+(InVehicle?orbit:0);
            float bank=mode==Mode.Car?Mathf.Clamp(-Vector3.Dot(car.Body.linearVelocity,car.Root.right)*.38f,-3.5f,3.5f):0;
            var rotation=Quaternion.Euler(pitch-(ArmedOutside?gear.Lift:0),angle+gear.SideKick,bank);var dir=rotation*Vector3.forward;
            var target=Focus+Vector3.up*(mode==Mode.Car?.9f:mode==Mode.Flight?1.8f:crouched?1.04f:1.48f);
            float distance=mode==Mode.Car?6.8f+Mathf.Min(2,car.Speed*.05f):mode==Mode.Flight?13f:mode==Mode.Parachute?7.5f:4.8f;
            if(mode==Mode.Foot&&people.Target&&!first){
                var opponent=people.Target.position+Vector3.up*1.35f;
                target=Vector3.Lerp(target,opponent,.24f);distance=5.4f;
            }
            if(ArmedOutside)distance=Mathf.Lerp(3.45f,1.92f,gear.Aim);
            if(!InVehicle&&!first&&!gear.Scoped)target+=rotation*Vector3.right*(ArmedOutside?.69f:.48f);
            bool eyes=first||ArmedOutside&&gear.Scoped;
            Vector3 desired=eyes?target+dir*(mode==Mode.Car?.8f:.10f):target-dir*distance;
            bool snap=eyes||Vector3.Distance(cam.transform.position,target)>distance+10;
            if(!eyes&&Physics.SphereCast(target,.22f,-dir,out var hit,distance,~(1<<2),QueryTriggerInteraction.Ignore)){
                desired=target-dir*Mathf.Max(.12f,hit.distance-.12f);snap=true;
            }
            if(snap)lookVelocity=Vector3.zero;
            cam.transform.position=snap?desired:Vector3.SmoothDamp(cam.transform.position,desired,ref lookVelocity,ArmedOutside?.038f:.095f);cam.transform.rotation=rotation*Quaternion.Euler(Mathf.Sin(Time.unscaledTime*29)*impactShake*1.8f,0,Mathf.Cos(Time.unscaledTime*24)*impactShake*1.25f);
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,mode==Mode.Car?62+Mathf.Clamp(car.Speed*.52f,0,13):mode==Mode.Flight?72:gear.FieldOfView,Time.deltaTime*20);
            if(mode==Mode.Foot||mode==Mode.Parachute)foreach(var r in playerRenderers)r.enabled=!eyes||mode==Mode.Parachute;
            gear.Show(ArmedOutside,eyes);
            // The pose, hand socket and camera now all describe the same rendered frame.
            Transform softTarget=null;
            if(ArmedOutside&&(gear.Assist||gear.FireStyle==2)){
                if(signalActive){
                    float bestDot=-1;foreach(var rival in rivals)if(rival!=null&&rival.hp>0&&rival.motor.enabled&&gear.TargetInView(rival.root)){
                        float dot=Vector3.Dot(cam.transform.forward,(rival.root.position+Vector3.up*1.25f-cam.transform.position).normalized);
                        if(dot>bestDot){softTarget=rival.root;bestDot=dot;}
                    }
                }
                else if(!rangeActive)softTarget=people.AimCandidate(cam,gear);
            }
            if(gear.Assist&&gear.Aim>.48f&&softTarget&&input.Look.sqrMagnitude>.02f){
                var dirTo=softTarget.position+Vector3.up*1.3f-cam.transform.position;
                var aimRotation=Quaternion.LookRotation(dirTo);
                float maxCorrection=Time.deltaTime*12f;
                yaw=Mathf.MoveTowardsAngle(yaw,aimRotation.eulerAngles.y,maxCorrection);
                pitch=Mathf.MoveTowardsAngle(pitch,Mathf.DeltaAngle(0,aimRotation.eulerAngles.x),maxCorrection*.65f);
            }
            bool assistedFire=gear.FireStyle==2&&gear.Aim>.62f&&gear.AimOnTarget(softTarget);
            if(ArmedOutside&&(!rangeActive||!rangeDone)&&gear.Fire(fireTap||assistedFire,fireHeld||assistedFire,out var contact,softTarget)){
                triggerBuffer=0;audio.Shot(gear.Selected);impactShake=Mathf.Max(impactShake,.036f+gear.Kick*.035f);
                if(rangeActive&&drillStart<0)drillStart=Time.time;
                if(gear.Selected!=4)Contact(contact,false,Vector3.zero);
            }
        }
        static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Line(Vector2 a,Vector2 b,float width,Color c){var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y-width*.5f,Vector2.Distance(a,b),width),c);GUI.matrix=old;}
        static void Marker(Vector2 p,float size,Color c)=>Fill(new Rect(p.x-size*.5f,p.y-size*.5f,size,size),c);
        GUIStyle heading,caption,large,action;
        void SetupUI(){
            if(heading!=null)return;
            heading=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=15};heading.normal.textColor=new Color(.92f,.95f,.96f);
            caption=new GUIStyle(GUI.skin.label){fontSize=11,wordWrap=true};caption.normal.textColor=new Color(.78f,.86f,.90f);
            large=new GUIStyle(heading){fontSize=24};
            action=front.ButtonStyle();
        }
        void DrawMap(Rect r,bool full){
            var window=MapWindow(full);map.Radar(r,window,!full);
            Vector2 Pos(Vector3 p)=>map.OnWindow(p,r,window);
            Color cyan=new Color(.20f,.91f,.83f),gold=new Color(1,.65f,.19f);
            if(signalActive)SignalRadar(r);
            else{
                if(full)MapLabels(r,window);
                int begin=Racing?0:Mathf.Max(0,(int)nextRoutePoint);
                for(int i=begin;i<route.Length;i++){
                    var a=Pos(i==begin?Focus:roads.Nodes[route[i-1]].Position);
                    MapLine(r,a,Pos(roads.Nodes[route[i]].Position),2.3f,cyan);
                }
                if(hasWaypoint){
                    var pin=Pos(waypoint);
                    if(!Racing)MapLine(r,Pos(route.Length>0?roads.Nodes[route[route.Length-1]].Position:Focus),pin,2.2f,cyan);
                    if(r.Contains(pin))Marker(pin,7,gold);
                }
                if(r.Contains(Pos(car.Root.position)))Marker(Pos(car.Root.position),5,new Color(.91f,.16f,.24f));
                if(r.Contains(Pos(heli.Root.position)))Marker(Pos(heli.Root.position),5,cyan);
                if(full)foreach(var place in locations.Places)if(r.Contains(Pos(place.Marker)))Marker(Pos(place.Marker),4,new Color(.88f,.90f,.94f));
            }
            var dot=Pos(Focus);
            dot.x=Mathf.Clamp(dot.x,r.x+4,r.xMax-4);dot.y=Mathf.Clamp(dot.y,r.y+4,r.yMax-4);
            Marker(dot,6,Color.white);
            float angle=yaw*Mathf.Deg2Rad;var dir=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
            MapLine(r,dot,dot+dir*10,2.8f,Color.white);
            GUI.Label(new Rect(r.x+5,r.y+2,40,22),"N  ↑",caption);
        }
        void DrawMenu(Rect safe){
            Fill(safe,new Color(.015f,.025f,.035f,.98f));float y=safe.y+12;
            GUI.Label(new Rect(safe.x+15,y,310,30),"PORT HURON  /  CITY MAP",heading);
            if(GUI.Button(new Rect(safe.xMax-100,y,85,31),"CLOSE",action)){menu=false;return;}
            float h=Mathf.Min(safe.height-74,575f),width=h*.627f;var r=new Rect(safe.x+16,y+38,width,h);
            if(front.Button(new Rect(r.xMax+16,y,170,31),zoomLevel==0?"ZOOM   /   DISTRICT":zoomLevel==1?"ZOOM   /   STREET":"ZOOM   /   CITY"))zoomLevel=(zoomLevel+1)%3;
            DrawMap(r,true);
            // Click/tap anywhere on the full survey map to place a waypoint at the nearest connected street.
            if(Event.current.type==EventType.MouseUp&&Event.current.button==0&&r.Contains(Event.current.mousePosition)){
                if(Racing)StopRun();var tap=Event.current.mousePosition;var window=MapWindow(true);
                var p=map.World(new Vector2(window.x+window.width*(tap.x-r.x)/r.width,window.y+window.height*(1-(tap.y-r.y)/r.height)));
                var e=roads.Edges[roads.NearestEdge(p,true)];SetWaypoint(roads.Closest(e,p));pinName=e.name;destination=-1;job=-1;message="Custom street waypoint set.";Event.current.Use();
            }
            float x=r.xMax+14,col=(safe.xMax-x-20)*.50f;
            if(front.Button(new Rect(x,y+37,col*.49f,25),"PLACES",!streetsOpen))streetsOpen=false;
            if(front.Button(new Rect(x+col*.51f,y+37,col*.49f,25),"FIND STREET",streetsOpen))streetsOpen=true;
            float row=34;
            var viewport=new Rect(x,y+67,col,safe.yMax-y-80);
            if(streetsOpen)StreetList(viewport);else{
            destinationScroll=GUI.BeginScrollView(viewport,destinationScroll,new Rect(0,0,col-17,locations.Places.Length*row));
            for(int i=0;i<locations.Places.Length;i++){
                float yy=i*row,buttonWidth=col-74;
                if(GUI.Button(new Rect(0,yy,buttonWidth,row-3),locations.Places[i].Name,action)){if(job>=0)job=-1;SetDestination(i);menu=false;}
                GUI.enabled=mode==Mode.Foot;
                if(GUI.Button(new Rect(buttonWidth+4,yy,47,row-3),"GO",action))QuickTravel(i);
                GUI.enabled=true;
            }
            GUI.EndScrollView();}
            float jx=x+col+8,jw=safe.xMax-jx-12;
            GUI.Label(new Rect(jx,y+40,jw,24),"STORY & JOBS",heading);
            for(int i=0;i<jobNames.Length;i++){
                GUI.enabled=i>=3||i<=chapters;
                if(GUI.Button(new Rect(jx,y+67+i*30,jw,27),jobNames[i]+"   $"+rewards[i],action))StartJob(i);
                GUI.enabled=true;
            }
            if(GUI.Button(new Rect(jx,y+313,jw,33),"CLEAR ROUTE",action)){job=-1;if(Racing)StopRun();else ClearWaypoint();}
            GUI.Label(new Rect(jx,y+350,jw,60),"Tap a destination for a route; GO travels on foot. At Pine Grove Park, USE starts a sparring round.",caption);
            if(Application.CanStreamedLevelBeLoaded("Build001")&&GUI.Button(new Rect(jx,safe.yMax-40,jw,30),"BUILD 009 CLASSIC",action))SceneManager.LoadScene("Build001");
        }
        void OnGUI(){
            if(input==null||map==null||visuals==null)return;SetupUI();var actual=input.Safe;var previous=GUI.matrix;
            float scale=Mathf.Max(.1f,Mathf.Min(actual.width/960f,actual.height/500f));
            GUI.matrix=Matrix4x4.TRS(new Vector3(actual.x,actual.y,0),Quaternion.identity,new Vector3(scale,scale,1));
            var safe=new Rect(0,0,actual.width/scale,actual.height/scale);
            if(StudioSplash041(safe)){GUI.matrix=previous;return;}
            if(frontOpen){
                int pick=front.Draw(safe,started,visuals.Label,climate.Label,climate.Clock,climate.Automatic,showTouch,()=>visuals.Cycle(),()=>CycleWeather(),()=>climate.NextTime(),()=>climate.ToggleAuto(),()=>showTouch=!showTouch,gear.Assist,gear.FireStyleName,()=>gear.ToggleAssist(),()=>gear.CycleFireStyle());
                if(pick>=0){
                    frontOpen=false;front.Settings=false;
                    if(pick!=4)StartSession(pick);
                    SyncPause(Paused);
                }
                GUI.matrix=previous;return;
            }
            if(gymSelect041||gymDone041){DrawGymMenu041(safe);GUI.matrix=previous;return;}
            if(raceDone041){DrawRaceResults041(safe);GUI.matrix=previous;return;}
            if(phone041){DrawPhone041(safe);GUI.matrix=previous;return;}
            if(menu){DrawMenu(safe);GUI.matrix=previous;return;}
            if(garage){
                Fill(safe,new Color(.018f,.027f,.040f,.95f));float x=safe.center.x-180,y=safe.center.y-135;
                GUI.Label(new Rect(x,y,360,30),"POPLAR GARAGE  /  SELECT RIDE",large);
                for(int i=0;i<4;i++)if(GUI.Button(new Rect(x,y+44+i*43,360,36),new[]{"CRIMSON COUPE   /   RWD","URBAN SUV   /   AWD","PICKUP   /   AWD","SEDAN   /   RWD"}[i],action))ChangeCar(i);
                if(GUI.Button(new Rect(x,y+222,360,34),"BACK",action))garage=false;GUI.matrix=previous;return;
            }
            if(signalDone){SignalResults(safe);GUI.matrix=previous;return;}
            if(rangeDone){RangeResults(safe);GUI.matrix=previous;return;}
            if(loadout){DrawLoadout(safe);GUI.matrix=previous;return;}
            if(gym041)DrawGymHUD041(safe);else if(race041)DrawRaceHUD041(safe);else DrawPortHUD(safe,actual,scale);if(batting)BaseballHUD(safe);if(hockey040)HockeyHUD040(safe);
            GUI.matrix=previous;if(showTouch)input.Draw(mode==Mode.Car,mode==Mode.Flight);
        }
        void OnDisable(){Capture(false);SyncPause(false);}
        void OnDestroy(){gymAvatar041?.ReleaseCombat();Capture(false);DisposeSignal();DisposeScope();SyncPause(false);DisposeRun();meadow?.Dispose();avatar?.ReleaseCombat();gear?.Dispose();reflections?.Dispose();input?.Dispose();front?.Dispose();audio?.Dispose();car?.Dispose();weather?.Dispose();visuals?.Dispose();world?.Dispose();waterfront?.Dispose();map?.Dispose();art?.Dispose();stage?.Dispose();}
    }
}
