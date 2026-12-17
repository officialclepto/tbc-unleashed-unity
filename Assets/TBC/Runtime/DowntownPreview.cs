using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TBC.Preview
{
    [DisallowMultipleComponent]
    public sealed class DowntownPreview : MonoBehaviour
    {
        [SerializeField] bool edisonMode;
        CityStory story; bool cityMenu; PreviewHelicopter helicopter; CityWeather weather; VehicleDamageVisual damageVisual; bool flying; int flightGate; bool flightComplete; float flightStarted; Transform flightBeacon;
        BoxCollider carBodyCollider;
        readonly RaycastHit[] carHits=new RaycastHit[12];
        readonly Vector3[] flightRoute={new Vector3(-100,13,65),new Vector3(0,20,100),new Vector3(86,22,130),new Vector3(0,15,75),new Vector3(-113,5,121)};
        EdisonDrive edison; DowntownTraffic traffic; HarborDistrict harbor; HarborJobs jobs; CityProgress progress; CityNavigation navigation;
        VehicleCondition condition; CityAudio audio; CityVisuals visuals; CityVehicleLights vehicleLights; bool showTouch; float lastImpactSound=-10,walkSound; Transform practiceBag; float bagSwing,stamina=100,queuedStrikeUntil; int practiceHits; bool strikeResolved;
        enum PolicePhase{Patrol,Report,Dispatch,Respond,Search,Warning}
        PolicePhase police; float policeUntil,contactTime;
        Vector3[] officerRoute=new Vector3[0];int officerIndex;
        Vector3 playerSpawn=new Vector3(-24,.1f,-42),carSpawn=new Vector3(-24,.6f,-35); Quaternion spawnHeading=Quaternion.identity;
        float routeStarted=-1,lastLoop,bestLoop; bool routeFinished;
        PreviewStage stage; DowntownArt art; PreviewControls input; Camera cam; CharacterController motor;
        PreviewAvatar avatar; Transform player; Rigidbody vehicle;
        Renderer[] playerRenderers; Light sun; readonly List<Light> nightLights=new List<Light>(); Transform routeMarker; int routeIndex; int completedLoops; Vector3[] route=new[]{new Vector3(-24,0,24),new Vector3(24,0,24),new Vector3(24,0,-24),new Vector3(-24,0,-24)}; PhysicsMaterial carContact; float throttleReadout, steeringReadout, wheelSpin, carLookOffset; Transform[] wheelSteering, wheelRolling; Transform coupeFacingBody; Quaternion coupeFacingBase=Quaternion.identity; bool facingOverride; float wheelRadius=.32f; bool driving,night,first; float yaw=0,pitch=14,vertical,fps,hitTime,comboClock; int combo=-1;
        string message="Walk to the crimson coupe and enter.";
        readonly List<Civilian> civilians=new List<Civilian>();
        Civilian officer; Vector3 reportPosition;
        readonly Color asphalt=new Color(.15f,.17f,.19f), concrete=new Color(.52f,.53f,.52f), cream=new Color(.76f,.69f,.55f), dark=new Color(.10f,.15f,.19f), grass=new Color(.19f,.28f,.20f), brick=new Color(.49f,.25f,.19f);
        class Civilian { public Transform root; public CharacterController motor; public PreviewAvatar avatar; public Vector3[] path; public int next; public float stuck; public float walkSpeed=1.35f; public float hitUntil,downUntil; public bool ignoresCar; public Vector3 recoil; }
        void Awake(){
            Application.targetFrameRate=60; Screen.orientation=ScreenOrientation.LandscapeLeft;
            Debug.Log($"TBC Build 009 | {Application.platform} | Unity {Application.unityVersion} | {Screen.width}x{Screen.height} | {SystemInfo.graphicsDeviceType} | RAM {SystemInfo.systemMemorySize} MB");
            stage=new PreviewStage(transform);art=new DowntownArt(stage);input=new PreviewControls(
                new PreviewControls.ActionKey("ENTER / EXIT",Key.E),new PreviewControls.ActionKey("JUMP / BRAKE",Key.Space),
                new PreviewControls.ActionKey("SPRINT",Key.LeftShift),new PreviewControls.ActionKey("VIEW",Key.V),
                new PreviewControls.ActionKey("STRIKE",Key.F),new PreviewControls.ActionKey("LIGHT",Key.L),
                new PreviewControls.ActionKey("RESET",Key.R),new PreviewControls.ActionKey("USE",Key.Q));
            progress=new CityProgress();BuildWorld();if(!edisonMode)ClearRoadObstructions();
            if(!edisonMode){navigation=new CityNavigation();jobs=new HarborJobs(stage,progress);story=new CityStory(stage,progress);CreatePracticeBag();}
            SpawnPlayer();SpawnVehicle();audio=new CityAudio(transform,vehicle.transform);if(!edisonMode){SpawnCivilians();SpawnTraffic();}SpawnCamera();visuals=new CityVisuals(sun,cam,edisonMode);vehicleLights=new CityVehicleLights(stage,vehicle.transform);damageVisual=new VehicleDamageVisual(stage,vehicle.transform);weather=new CityWeather(stage);showTouch=Application.isMobilePlatform;CreateRouteMarker();
        }
        void BuildWorld(){
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.62f,.70f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=65;RenderSettings.fogEndDistance=160;RenderSettings.fogColor=new Color(.54f,.65f,.73f);
            var lightObj=new GameObject("Sun");lightObj.transform.SetParent(transform);sun=lightObj.AddComponent<Light>();
            sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.shadowStrength=.82f;sun.intensity=1.6f;sun.color=new Color(1,.87f,.72f);sun.transform.rotation=Quaternion.Euler(38,-38,0);
            RenderSettings.sun=sun;
            if(edisonMode){
                edison=new EdisonDrive(stage,art);
                playerSpawn=edison.Spawn;carSpawn=edison.CarSpawn;spawnHeading=edison.Heading;route=edison.Checkpoints;
                yaw=spawnHeading.eulerAngles.y;
                RenderSettings.fogStartDistance=100;RenderSettings.fogEndDistance=260;
                message="Edison survey drive — enter the coupe and follow checkpoints.";
                return;
            }
            art.Surface("Ground",new Vector3(-6,-.3f,0),new Vector3(242,.6f,134),grass,"grass",true,null,new Vector2(60,34));
            // Deliberately provisional city block; actual GIS coordinates are staged separately.
            foreach(float x in new[]{-24f,24f}) {
                art.Surface("North-south asphalt",new Vector3(x,.013f,0),new Vector3(12,.025f,112),asphalt,"asphalt",false,null,new Vector2(6,56));
                for(int i=-5;i<=5;i++)if(Mathf.Abs(Mathf.Abs(i*9)-24)>7f)Mark(new Vector3(x,.04f,i*9),new Vector3(.11f,.012f,3.2f),new Color(.92f,.72f,.31f));
                foreach(float shift in new[]{-7.2f,7.2f})foreach(var segment in new[]{new Vector2(-56,-30),new Vector2(-18,18),new Vector2(30,56)}){
                    float mid=(segment.x+segment.y)*.5f,length=segment.y-segment.x;
                    art.Surface("Sidewalk",new Vector3(x+shift,.08f,mid),new Vector3(2.4f,.16f,length),concrete,"pavers",false,null,new Vector2(1,length*.5f));
                    Mark(new Vector3(x+Mathf.Sign(shift)*5.7f,.052f,mid),new Vector3(.09f,.012f,length),new Color(.86f,.87f,.80f));
                }
            }
            foreach(float z in new[]{-24f,24f}){
                art.Surface("East-west asphalt",new Vector3(0,.018f,z),new Vector3(112,.025f,12),asphalt,"asphalt",false,null,new Vector2(56,6));
                for(int i=-5;i<=5;i++)if(Mathf.Abs(Mathf.Abs(i*9)-24)>7f)Mark(new Vector3(i*9,.044f,z),new Vector3(3.2f,.012f,.11f),new Color(.92f,.72f,.31f));
                foreach(float shift in new[]{-7.2f,7.2f})foreach(var segment in new[]{new Vector2(-56,-30),new Vector2(-18,18),new Vector2(30,56)}){
                    float mid=(segment.x+segment.y)*.5f,length=segment.y-segment.x;
                    art.Surface("Sidewalk",new Vector3(mid,.08f,z+shift),new Vector3(length,.16f,2.4f),concrete,"pavers",false,null,new Vector2(length*.5f,1));
                    Mark(new Vector3(mid,.052f,z+Mathf.Sign(shift)*5.7f),new Vector3(length,.012f,.09f),new Color(.86f,.87f,.80f));
                }
            }
            // Break sidewalk collision at intersections (replace the continuous east-west curb mesh with non-blocking visuals for the slice).
            foreach(var c in GetComponentsInChildren<BoxCollider>())if(c.gameObject.name=="Sidewalk")c.enabled=false;
            foreach(float x in new[]{-24f,24f})foreach(float z in new[]{-24f,24f}){
                for(int i=0;i<7;i++){Mark(new Vector3(x-4.5f+i*1.5f,.055f,z-6.8f),new Vector3(.7f,.015f,2.0f),Color.white);Mark(new Vector3(x-6.8f,.055f,z-4.5f+i*1.5f),new Vector3(2,.015f,.7f),Color.white);}
            }
            art.Surface("Central plaza pavers",new Vector3(0,.03f,0),new Vector3(32,.06f,32),concrete,"pavers",false,null,new Vector2(16,16));
            art.McMorran(new Vector3(-5,0,8.2f));
            art.Sperry(new Vector3(-5,0,-9.1f));
            for(int i=0;i<4;i++){
                art.Storefront(new[]{"RECORDS","COFFEE","MARKET","STUDIO"}[i],new Vector3(-42,0,-39+i*25),15,6+i%2*3,17,i%2==0?brick:cream,-90,i);
                art.Storefront(new[]{"DINER","BOOKS","LOFT","HOTEL"}[i],new Vector3(42,0,-39+i*25),15,7+i%2*4,17,i%2==0?cream:brick,90,i+1);
            }
            // Fill previously empty north/south blocks with street-facing buildings.
            art.Storefront("BLUE WATER CAFE",new Vector3(-8.3f,0,43),15,7.4f,17,cream,0,3);
            art.Storefront("RIVER CITY LOFTS",new Vector3(8.3f,0,43),15,12f,17,brick,0,2);
            art.Storefront("CORNER DELI",new Vector3(-8.3f,0,-43),15,6.5f,17,brick,180,1);
            art.Storefront("LAKESIDE MOTORS",new Vector3(8.3f,0,-43),15,7.5f,17,cream,180,0);
            for(int i=0;i<4;i++){art.Details(new Vector3(-13+i*8,0,32.7f),0);art.Lamp(new Vector3(-13+i*8,0,-32.7f),90);}
            // Street furniture and street names use the fictionalized downtown layout.
            for(int j=-2;j<=2;j++){Tree(new Vector3(12,0,j*7));Tree(new Vector3(-52,0,j*11));Tree(new Vector3(52,0,j*11));}
            for(int i=0;i<5;i++){
                art.Lamp(new Vector3(-17,0,-46+i*22),180);
                art.Lamp(new Vector3(17,0,-46+i*22),0);
            }
            foreach(float x in new[]{-24f,24f})foreach(float z in new[]{-24f,24f}){
                art.StreetSign(new Vector3(x+7.6f,0,z+7.6f),x<0?"HURON AVE":"MILITARY ST",z>0?"McMORRAN BLVD":"QUAY ST");
                art.Signal(new Vector3(x-7.4f,0,z-7.4f),x<0?0:180);
            }
            for(int i=0;i<3;i++)art.Details(new Vector3(8,0,-10+i*10),90);
            // Paved lots fill the gaps between the west-side storefronts, away from sidewalks.
            foreach(float z in new[]{-26.5f,-1.5f,23.5f}){
                art.Surface("Paved parking lot",new Vector3(-42,.023f,z),new Vector3(15.8f,.04f,8.5f),asphalt,"asphalt",false,null,new Vector2(8,4));
                for(int i=0;i<5;i++)Mark(new Vector3(-48f+i*3.0f,.052f,z),new Vector3(.09f,.016f,5.6f),Color.white);
            }
            ParkedCar(new Vector3(-45.8f,.52f,-26.5f),0,new Color(.24f,.34f,.46f));
            ParkedCar(new Vector3(-41.5f,.52f,-1.5f),0,new Color(.72f,.73f,.73f));
            ParkedCar(new Vector3(-44.6f,.52f,23.5f),180,new Color(.18f,.19f,.23f));
            // A few modest warm pools of illumination rather than dozens of shadow-casting lights.
            foreach(float z in new[]{-9f,8f}){var l=new GameObject("Landmark illumination").AddComponent<Light>();l.transform.SetParent(transform);l.transform.position=new Vector3(-14,3.1f,z);l.type=LightType.Point;l.range=7;l.intensity=2.4f;l.color=new Color(1,.67f,.34f);l.enabled=false;nightLights.Add(l);}
            harbor=new HarborDistrict(stage,art,nightLights);
            new PoplarDistrict(stage,art);
            new NorthDistrict(stage,art);
            helicopter=new PreviewHelicopter(stage,PoplarDistrict.Helipad);
            flightBeacon=stage.Group("Flight checkpoint",flightRoute[0]);
            stage.Part("Flight beacon",PrimitiveType.Sphere,Vector3.zero,Vector3.one*2.1f,new Color(.20f,.88f,.96f),false,flightBeacon);
            flightBeacon.gameObject.SetActive(false);
            stage.Box("West district edge",new Vector3(PoplarDistrict.West,.65f,0),new Vector3(.8f,1.3f,118),concrete);
            foreach(float z in new[]{-59f})stage.Box("District edge",new Vector3(-6,.65f,z),new Vector3(240,1.3f,.8f),concrete);
            
        }
        void ClearRoadObstructions(){
            var surfaces=new List<Bounds>();
            foreach(var r in GetComponentsInChildren<Renderer>()){
                string n=r.gameObject.name.ToLowerInvariant();
                if(n.Contains("asphalt")||n.Contains("connector")||n=="poplar neighborhood street"||n=="riverside avenue")surfaces.Add(r.bounds);
            }
            foreach(var t in GetComponentsInChildren<Transform>()){
                if(t.name!="Downtown streetlight"&&t.name!="Street corner signs"&&t.name!="Traffic signal")continue;
                Vector3 p=t.position;
                bool blocked=false;foreach(var b in surfaces)if(p.x>b.min.x-.25f&&p.x<b.max.x+.25f&&p.z>b.min.z-.25f&&p.z<b.max.z+.25f){blocked=true;break;}
                if(blocked)t.gameObject.SetActive(false); // Remove unsafe fixtures rather than reposition into another road.
            }
        }
        void Mark(Vector3 p,Vector3 size,Color c)=>stage.Box("Road marking",p,size,c,false);
        void Tree(Vector3 p){
            var r=stage.Group("Street tree",p);
            stage.Part("Trunk",PrimitiveType.Cylinder,new Vector3(0,1.5f,0),new Vector3(.28f,1.5f,.28f),brick,true,r);
            var colors=new[]{new Color(.16f,.29f,.12f),new Color(.27f,.39f,.15f),new Color(.34f,.43f,.17f)};
            for(int i=0;i<6;i++){float angle=i*2.4f;
                var offset=new Vector3(Mathf.Sin(angle)*.85f,3.05f+.18f*(i%3),Mathf.Cos(angle)*.85f);
                stage.Part("Leaf crown",PrimitiveType.Sphere,offset,new Vector3(1.95f,2.1f,1.85f),colors[i%3],false,r);
            }
        }
        void ParkedCar(Vector3 p,float angle,Color color){
            var r=stage.Group("Parked car",p);r.localEulerAngles=Vector3.up*angle;
            stage.Box("Car collision",Vector3.zero,new Vector3(1.8f,1.1f,4.1f),color,true,r).GetComponent<Renderer>().enabled=false;
            int variant=1+Mathf.Abs(Mathf.RoundToInt(p.z))%3;
            var imported=Resources.Load<GameObject>("Vehicles/Traffic"+variant);
            if(imported){
                var visual=stage.Group("Corrected traffic visual",Vector3.zero,r);visual.localRotation=Quaternion.Euler(0,180,0);
                if(!LegacyVehicleVisual.TryBuild(imported,visual,variant,stage,out _,out _,out _,out _)){
                    var m=Instantiate(imported,visual);foreach(var c in m.GetComponentsInChildren<Collider>())c.enabled=false;
                }
            }else BuildCarVisual(r,color,false);
        }
        void BuildCarVisual(Transform t,Color paint,bool animate){
            Color tire=new Color(.035f,.04f,.045f), alloy=new Color(.57f,.59f,.62f), black=new Color(.08f,.10f,.13f);
            // Lower sculpted body, bumpers and glass panels. Original GLB slot takes precedence.
            stage.Box("Rocker panels",new Vector3(0,.02f,0),new Vector3(1.86f,.40f,4.05f),paint,false,t);
            stage.Part("Rounded main body",PrimitiveType.Sphere,new Vector3(0,.20f,0),new Vector3(1.90f,.64f,4.18f),paint,false,t);
            stage.Box("Hood",new Vector3(0,.41f,1.14f),new Vector3(1.63f,.13f,1.79f),paint,false,t);
            stage.Box("Trunk deck",new Vector3(0,.41f,-1.58f),new Vector3(1.62f,.14f,.65f),paint,false,t);
            stage.Part("Glass cabin",PrimitiveType.Sphere,new Vector3(0,.65f,-.28f),new Vector3(1.48f,.79f,2.12f),new Color(.12f,.23f,.31f),false,t);
            stage.Box("Roof",new Vector3(0,.99f,-.34f),new Vector3(1.17f,.09f,1.05f),paint,false,t);
            stage.Box("Front grille",new Vector3(0,.15f,2.05f),new Vector3(1.08f,.25f,.08f),black,false,t);
            stage.Box("Front lip",new Vector3(0,-.02f,2.08f),new Vector3(1.78f,.13f,.12f),black,false,t);
            stage.Box("Rear bumper",new Vector3(0,.01f,-2.06f),new Vector3(1.75f,.16f,.12f),black,false,t);
            stage.Box("License plate",new Vector3(0,.17f,-2.14f),new Vector3(.40f,.15f,.035f),cream,false,t);
            if(animate){wheelSteering=new Transform[4];wheelRolling=new Transform[4];}
            int i=0;
            foreach(float x in new[]{-.90f,.90f})foreach(float z in new[]{-1.27f,1.27f}){
                var pivot=stage.Group("Wheel steering pivot",new Vector3(x,-.17f,z),t);
                var roll=stage.Group("Rolling axle",Vector3.zero,pivot);
                var w=stage.Part("Tire",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.66f,.145f,.66f),tire,false,roll);
                w.transform.localEulerAngles=new Vector3(0,0,90);
                var hub=stage.Part("Rim",PrimitiveType.Cylinder,new Vector3(Mathf.Sign(x)*.15f,0,0),new Vector3(.41f,.026f,.41f),alloy,false,roll);hub.transform.localEulerAngles=new Vector3(0,0,90);
                for(int n=0;n<5;n++){float angle=n*72;
                    var spoke=stage.Box("Alloy spoke",new Vector3(Mathf.Sign(x)*.179f,0,0),new Vector3(.028f,.35f,.045f),black,false,roll);
                    spoke.transform.localEulerAngles=new Vector3(angle,0,0);
                }
                if(animate){wheelSteering[i]=pivot;wheelRolling[i]=roll;}i++;
            }
            foreach(float x in new[]{-.66f,.66f}){
                stage.Box("LED headlights",new Vector3(x,.29f,2.04f),new Vector3(.43f,.13f,.09f),cream,false,t);
                stage.Box("Tail lamp",new Vector3(x,.25f,-2.065f),new Vector3(.48f,.15f,.09f),new Color(.8f,.06f,.095f),false,t);
                stage.Box("Mirror",new Vector3(Mathf.Sign(x)*.89f,.66f,.43f),new Vector3(.27f,.12f,.25f),paint,false,t);
                stage.Box("Door handle",new Vector3(Mathf.Sign(x)*.90f,.40f,-.65f),new Vector3(.04f,.055f,.25f),alloy,false,t);
            }
        }
        CharacterController Controller(Transform t){var m=t.gameObject.AddComponent<CharacterController>();m.height=1.8f;m.radius=.32f;m.center=Vector3.up*.9f;m.stepOffset=.25f;m.skinWidth=.035f;return m;}
        void SpawnPlayer(){player=stage.Group("Player",playerSpawn);player.rotation=spawnHeading;player.gameObject.layer=2;motor=Controller(player);avatar=new PreviewAvatar(stage,player,new Color(.11f,.12f,.15f),"Characters/Clepto");playerRenderers=player.GetComponentsInChildren<Renderer>();}
        void SpawnVehicle(){
            var t=stage.Group("Crimson coupe",carSpawn);t.rotation=spawnHeading;t.gameObject.layer=2;
            var body=t.gameObject.AddComponent<BoxCollider>();carBodyCollider=body;body.size=new Vector3(1.85f,1.1f,4.15f);body.center=new Vector3(0,.05f,0);
            condition=t.gameObject.AddComponent<VehicleCondition>();vehicle=t.gameObject.AddComponent<Rigidbody>();vehicle.mass=1250;vehicle.linearDamping=.04f;vehicle.angularDamping=5;vehicle.useGravity=true;vehicle.isKinematic=false;vehicle.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;vehicle.interpolation=RigidbodyInterpolation.Interpolate;vehicle.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            // A low-friction body collider plus controlled planar velocity avoids static-friction lockup.
            carContact=new PhysicsMaterial("Arcade vehicle contact"){staticFriction=0f,dynamicFriction=0f,bounciness=0f,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};body.sharedMaterial=carContact;
            var model=Resources.Load<GameObject>("Vehicles/Coupe");
            if(model){
                if(!LegacyVehicleVisual.TryBuild(model,t,0,stage,out wheelSteering,out wheelRolling,out wheelRadius,out coupeFacingBody)){
                    var m=Instantiate(model,t);foreach(var c in m.GetComponentsInChildren<Collider>())c.enabled=false;coupeFacingBody=m.transform;
                }
            }else BuildCarVisual(t,new Color(.42f,.045f,.065f),true);
            if(coupeFacingBody)coupeFacingBase=coupeFacingBody.localRotation;
        }
        Civilian Person(string name,Vector3[] path,Color c,string res){
            var root=stage.Group(name,path[0]);var p=new Civilian{root=root,motor=Controller(root),path=path,next=1,avatar=new PreviewAvatar(stage,root,c,res)};return p;
        }
        void SpawnCivilians(){
            // Paths run down distinct sidewalks with individual pacing; no random reorientation.
            for(int i=0;i<8;i++){
                float x=new[]{-32f,-16f,16f,32f}[i%4];
                float start=i<4?-15f:15f,end=-start;
                var p=Person("Resident "+i,new[]{new Vector3(x,.12f,start),new Vector3(x,.12f,end)},Color.HSVToRGB((i*.19f+.08f)%1,.48f,.65f),"Characters/Civilian"+(i%3+1));
                // Offset opposing walks so they can pass on the same sidewalk.
                if(i>=4){p.path[0].x+=.85f;p.path[1].x+=.85f;p.root.position=p.path[0];}
                p.walkSpeed=1.13f+(i%4)*.16f;civilians.Add(p);
            }
            for(int i=0;i<4;i++){
                float x=i%2==0?102:80;float z=i<2?-17:17;
                var p=Person("Riverwalk visitor "+i,new[]{new Vector3(x,.12f,z),new Vector3(x,.12f,-z)},Color.HSVToRGB((i*.23f+.2f)%1,.46f,.63f),"Characters/Civilian"+(i%3+1));
                if(i>=2){p.path[0].x+=.85f;p.path[1].x+=.85f;p.root.position=p.path[0];}
                p.walkSpeed=1.1f+.13f*i;civilians.Add(p);
            }
            for(int i=0;i<4;i++){
                float x=i%2==0?-16:16;float z=i<2?68:138;
                var p=Person("North shore pedestrian "+i,new[]{new Vector3(x,.12f,z),new Vector3(x,.12f,i<2?93:112)},Color.HSVToRGB(.14f+i*.2f,.45f,.64f),"Characters/Civilian"+(i%3+1));
                p.walkSpeed=1.18f+i*.12f;civilians.Add(p);
            }
            officer=Person("Patrol officer",new[]{new Vector3(-32,.1f,-50),new Vector3(-32,.1f,-32),new Vector3(-34,.1f,-18),new Vector3(-34,.1f,18),new Vector3(-32,.1f,50)},new Color(.12f,.19f,.34f),"Characters/Officer");
        }
        void SpawnTraffic(){
            traffic=new DowntownTraffic();
            Color[] paints={new Color(.19f,.31f,.43f),new Color(.64f,.65f,.62f),new Color(.15f,.19f,.20f)};
            for(int i=0;i<3;i++){
                var t=stage.Group("Traffic car "+(i+1),traffic.StartingPoint(i));t.rotation=traffic.StartingRotation(i);
                var col=t.gameObject.AddComponent<BoxCollider>();col.size=new Vector3(1.83f,1.05f,4.10f);col.center=Vector3.up*.05f;
                var body=t.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                var model=Resources.Load<GameObject>("Vehicles/Traffic"+(i+1));
                Transform[] steer=null,roll=null;float radius=.34f;
                if(model){
                    var visual=stage.Group("Corrected traffic visual",Vector3.zero,t);visual.localRotation=Quaternion.Euler(0,180,0);
                    if(!LegacyVehicleVisual.TryBuild(model,visual,i+1,stage,out steer,out roll,out radius,out _)){
                        var imported=Instantiate(model,visual);foreach(var c in imported.GetComponentsInChildren<Collider>())c.enabled=false;
                    }
                }else BuildCarVisual(t,paints[i],false);
                traffic.Register(body,i,roll,radius);
            }
        }
        void SpawnCamera(){var o=new GameObject("Preview camera");o.transform.SetParent(transform);cam=o.AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.15f;cam.farClipPlane=edisonMode?290:230;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;o.AddComponent<AudioListener>();}
        void Update(){
            float dt=Time.deltaTime;input.Poll(driving,flying);if(!edisonMode&&Keyboard.current!=null&&Keyboard.current.tabKey.wasPressedThisFrame&&!driving&&!flying)cityMenu=!cityMenu;if(cityMenu)return;fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,dt),dt*2);if(driving||flying){carLookOffset=Mathf.Clamp(carLookOffset+input.Look.x*.18f,-120f,120f);if(Mathf.Abs(input.Look.x)<.01f)carLookOffset=Mathf.MoveTowards(carLookOffset,0,dt*38f);}else yaw+=input.Look.x*.18f;pitch=Mathf.Clamp(pitch-input.Look.y*.15f,-18,58);
            if(input.Pressed(0)){ToggleVehicle();if(driving||flying){strikeResolved=true;queuedStrikeUntil=0;hitTime=0;}}
            if(input.Pressed(7)&&!flying)UseNearby();
            if(condition!=null&&driving&&condition.LastImpactTime>lastImpactSound){lastImpactSound=condition.LastImpactTime;audio?.Crash();message="Impact! Vehicle condition reduced.";}
            if(input.Pressed(3))first=!first;
            if(input.Pressed(5)){night=!night;visuals.SetNight(night);ApplyNightLights();}
            var keyboard=Keyboard.current;
            if(keyboard!=null&&keyboard.pKey.wasPressedThisFrame)CycleGraphics();
            if(keyboard!=null&&keyboard.bKey.wasPressedThisFrame)CycleWeather();
            if(keyboard!=null&&keyboard.kKey.wasPressedThisFrame)showTouch=!showTouch;
            if(keyboard!=null&&keyboard.nKey.wasPressedThisFrame&&coupeFacingBody){
                facingOverride=!facingOverride;
                coupeFacingBody.localRotation=coupeFacingBase*Quaternion.Euler(0,facingOverride?180:0,0);
                message=facingOverride?"Coupe visual facing flipped.":"Coupe visual facing restored.";
            }
            vehicleLights?.Tick(night,driving,driving&&input.IsHeld(1),visuals.AllowAuxiliaryLights);
            if(input.Pressed(6))ResetPreview();
            if(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame&&TrySwitchDistrict())return;
            if(edison!=null&&edison.IsOutside(driving?vehicle.position:player.position))ResetPreview();
            if(!edisonMode){Vector3 pos=driving?vehicle.position:flying?helicopter.Root.position:player.position;if(pos.y< -4||pos.x>115||pos.x<PoplarDistrict.West-3||pos.z< -62||pos.z>NorthDistrict.North+3)ResetPreview();}
            helicopter?.Tick(flying,input.Move,input.IsHeld(2),input.IsHeld(1),dt);
            damageVisual?.Tick(condition.Health,Time.time);
            weather?.Tick(driving?vehicle.position:flying?helicopter.Root.position:player.position,cam.transform.right,dt,!visuals.AllowAuxiliaryLights);
            if(flying&&!flightComplete&&flightBeacon){
                if(Vector3.Distance(helicopter.Root.position,flightRoute[flightGate])<7f){
                    flightGate++;
                    if(flightGate>=flightRoute.Length){flightComplete=true;flightBeacon.gameObject.SetActive(false);progress.Earn(350,true);audio?.Reward();message=$"Air tour complete in {Time.time-flightStarted:0}s. +$350. Land on a clear area.";}
                    else {flightBeacon.position=flightRoute[flightGate];message=$"Air tour {flightGate}/{flightRoute.Length}. Follow the cyan beacon.";}
                }
            }
            if(practiceBag){bagSwing=Mathf.MoveTowards(bagSwing,0,dt*65);practiceBag.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*16)*bagSwing,0,0);}
            if(!driving&&!flying){
                var d=Quaternion.Euler(0,yaw,0)*new Vector3(input.Move.x,0,input.Move.y);
                bool sprint=input.IsHeld(2)&&stamina>5&&d.sqrMagnitude>.01f;
                stamina=Mathf.Clamp(stamina+dt*(sprint?-14:18),0,100);
                float run=sprint?5.8f:2.8f;
                if(d.sqrMagnitude>.01f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(d),dt*13);
                if(motor.isGrounded){vertical=-2;if(input.Pressed(1))vertical=5;}
                vertical+=-18*dt;Vector3 oldPosition=player.position;motor.Move((d*run+Vector3.up*vertical)*dt);
                float traveled=new Vector2(player.position.x-oldPosition.x,player.position.z-oldPosition.z).magnitude;
                walkSound=motor.isGrounded?Mathf.Clamp01(traveled/Mathf.Max(.001f,dt*5.8f)):0;
                if(input.Pressed(4))queuedStrikeUntil=Time.time+.25f;
                if(queuedStrikeUntil>0&&Time.time<=queuedStrikeUntil&&Time.time>=hitTime&&stamina>=8){if(d.sqrMagnitude<.01f)player.rotation=Quaternion.Euler(0,yaw,0);combo=Time.time-comboClock<.9f?(combo+1)%4:0;comboClock=Time.time;hitTime=Time.time+.42f;strikeResolved=false;stamina-=8;queuedStrikeUntil=0;audio?.Strike();message="Strike "+(combo+1)+" / 4";}
                if(!strikeResolved&&hitTime>0&&Time.time>=comboClock+.16f){strikeResolved=true;RegisterStrike();}
                avatar.Pose(Mathf.Clamp01(traveled/Mathf.Max(.001f,dt*5.8f)),dt,Time.time<hitTime,Time.time<hitTime?combo:-1,Mathf.Clamp01((Time.time-comboClock)/.42f));
            }
            if(driving||flying){stamina=Mathf.Min(100,stamina+dt*18);walkSound=0;}
            audio?.Flight(flying,dt);
            audio?.Tick(driving,new Vector2(vehicle.linearVelocity.x,vehicle.linearVelocity.z).magnitude,walkSound,throttleReadout,dt);
            if(driving&&!routeFinished&&Vector3.Distance(new Vector3(vehicle.position.x,0,vehicle.position.z),route[routeIndex])<(edisonMode?9f:6f)){
                routeIndex++;
                if(routeIndex>=route.Length){
                    lastLoop=routeStarted<0?0:Time.time-routeStarted;bestLoop=bestLoop<=0?lastLoop:Mathf.Min(bestLoop,lastLoop);
                    completedLoops++;progress.Earn(edisonMode?250:100);audio?.Reward();
                    if(edisonMode){routeFinished=true;routeIndex=route.Length-1;message="Survey drive complete!  $250 earned. R to drive again.";}
                    else{routeIndex=0;routeStarted=Time.time;message="Downtown loop complete!  $100 earned.";}
                }else message="Checkpoint reached. Follow the next amber beacon.";
                UpdateRouteMarker();
            }
            foreach(var p in civilians){
                if(p.ignoresCar&&Time.time>=p.downUntil&&Vector3.Distance(p.root.position,vehicle.position)>3.2f){Physics.IgnoreCollision(p.motor,carBodyCollider,false);p.ignoresCar=false;}
                if(p.ignoresCar||Time.time<p.downUntil){p.motor.Move((p.recoil*Mathf.Max(0,p.hitUntil-Time.time)*2f+Vector3.down*2)*dt);p.avatar.Pose(0,dt,false,knocked:true);continue;}
                if(Time.time<p.hitUntil){p.motor.Move((p.recoil*2.0f+Vector3.down*2)*dt);p.avatar.Pose(0,dt,true);continue;}
                Walk(p,p.path[p.next],p.walkSpeed,dt);
            }
            if(officer!=null){
                if(officer.ignoresCar&&Time.time>=officer.downUntil&&Vector3.Distance(officer.root.position,vehicle.position)>3.2f){Physics.IgnoreCollision(officer.motor,carBodyCollider,false);officer.ignoresCar=false;}
                if(officer.ignoresCar||Time.time<officer.downUntil){officer.motor.Move((officer.recoil*Mathf.Max(0,officer.hitUntil-Time.time)*2f+Vector3.down*2)*dt);officer.avatar.Pose(0,dt,false,knocked:true);}
                else TickPolice(dt);
            }
        }
        void ApplyNightLights(){foreach(var l in nightLights)l.enabled=night&&visuals.AllowAuxiliaryLights;}
        void CycleGraphics(){visuals.Cycle();ApplyNightLights();message="Graphics: "+visuals.Label;}
        void CycleWeather(){if(weather==null)return;weather.Cycle();visuals.SetWeather(weather.Mode);art.SetWeather(weather.Mode);message="Weather: "+weather.Label;}
        void UseNearby(){
            if(edisonMode){message="Finish the Edison route or press R to reset.";return;}
            var pos=driving?vehicle.position:player.position;
            if(story!=null&&story.Use(pos,driving,out var storyResult)){message=storyResult;audio?.Reward();return;}
            if(!driving&&Vector3.Distance(new Vector3(pos.x,0,pos.z),NorthDistrict.Hospital)<3.2f){stamina=100;audio?.Reward();message="Health station: stamina restored.";return;}
            if(!driving&&Vector3.Distance(new Vector3(pos.x,0,pos.z),PoplarDistrict.Safehouse)<3.2f){stamina=100;audio?.Reward();message="Safehouse: stamina restored.";return;}
            if(driving&&Vector3.Distance(new Vector3(pos.x,0,pos.z),HarborDistrict.Repair)<4.2f){
                if(vehicle.linearVelocity.magnitude>1.2f){message="Stop inside the service bay first.";return;}
                if(condition.Health>=99){message="Vehicle condition is already full.";return;}
                // A free first recovery avoids stranding a new tester without credits.
                if(progress.Spend(50)){condition.Repair();lastImpactSound=-10;message="Service complete. -$50.";}
                else{condition.Repair();lastImpactSound=-10;message="Preview recovery: complimentary repair.";}
                return;
            }
            if(story!=null&&story.Active){message="Follow the orange story marker.";return;}
            if(jobs!=null&&jobs.Use(pos,driving,out var result)){message=result;audio?.Reward();return;}
            message=driving?"Park at the service bay or exit near the green marker.":"Follow the green marker. Q / USE to interact.";
        }
        void CreatePracticeBag(){
            var anchor=stage.Group("Training bag stand",HarborDistrict.Practice);
            stage.Box("Bag frame left",new Vector3(-.8f,1.5f,0),new Vector3(.12f,3,.12f),dark,true,anchor);
            stage.Box("Bag frame right",new Vector3(.8f,1.5f,0),new Vector3(.12f,3,.12f),dark,true,anchor);
            stage.Box("Bag frame top",new Vector3(0,3,0),new Vector3(1.75f,.12f,.12f),dark,false,anchor);
            practiceBag=stage.Group("Bag swing",new Vector3(0,2.9f,0),anchor);
            stage.Box("Suspension",new Vector3(0,-.22f,0),new Vector3(.06f,.44f,.06f),dark,false,practiceBag);
            stage.Part("Training heavy bag",PrimitiveType.Capsule,new Vector3(0,-1.08f,0),new Vector3(.49f,.68f,.49f),new Color(.64f,.09f,.13f),false,practiceBag);
        }
        bool Visible(Vector3 from,Vector3 to,Transform expected){
            return !Physics.Linecast(from+Vector3.up*1.1f,to+Vector3.up*1.1f,out var hit,~(1<<2),QueryTriggerInteraction.Ignore)||hit.transform==expected;
        }
        void BeginReport(Vector3 location){
            if(officer==null||police!=PolicePhase.Patrol)return;
            reportPosition=location;police=PolicePhase.Report;policeUntil=Time.time+7;message="Witness report pending.";
        }
        void SetOfficerRoute(Vector3 target){
            officerRoute=navigation.Plan(officer.root.position,target);officerIndex=0;
        }
        bool FollowOfficerRoute(float dt,float speed){
            if(officerIndex>=officerRoute.Length){officer.avatar.Pose(0,dt);return true;}
            Vector3 target=officerRoute[officerIndex];
            Vector3 d=target-officer.root.position;d.y=0;
            if(d.magnitude<.65f){officerIndex++;officer.avatar.Pose(0,dt);return officerIndex>=officerRoute.Length;}
            Walk(officer,target,speed,dt,false);return false;
        }
        void TickPolice(float dt){
            switch(police){
                case PolicePhase.Patrol:Walk(officer,officer.path[officer.next],1.2f,dt);break;
                case PolicePhase.Report:
                    Walk(officer,officer.path[officer.next],1.2f,dt);
                    if(Time.time>=policeUntil){police=PolicePhase.Dispatch;policeUntil=Time.time+5;message="Dispatch: officer assigned to reported area.";}
                    break;
                case PolicePhase.Dispatch:
                    Walk(officer,officer.path[officer.next],1.2f,dt);
                    if(Time.time>=policeUntil){police=PolicePhase.Respond;policeUntil=Time.time+55;SetOfficerRoute(reportPosition);}
                    break;
                case PolicePhase.Respond:
                    if(FollowOfficerRoute(dt,2.6f)||Time.time>policeUntil){police=PolicePhase.Search;policeUntil=Time.time+16;message="Officer searching the reported area.";}
                    break;
                case PolicePhase.Search:
                    officer.avatar.Pose(0,dt);
                    if(!driving&&!flying&&Vector3.Distance(officer.root.position,player.position)<7&&Visible(officer.root.position,player.position,player)){
                        police=PolicePhase.Warning;policeUntil=Time.time+13;contactTime=0;message="Officer requesting you stop.";
                    }else if(Time.time>=policeUntil)ClearPolice("Incident search expired.");
                    break;
                case PolicePhase.Warning:
                    if(driving||flying||Time.time>=policeUntil){ClearPolice("Contact ended; patrol resumed.");break;}
                    float distance=Vector3.Distance(officer.root.position,player.position);
                    if(distance>2.2f&&Visible(officer.root.position,player.position,player)){Walk(officer,player.position,2.2f,dt,false);contactTime=0;}
                    else if(distance<2.2f){officer.avatar.Pose(0,dt);contactTime+=dt;
                        if(contactTime>=3){int fine=Mathf.Min(progress.Credits,50);progress.Spend(fine);ClearPolice("Incident resolved. Warning / fee $"+fine+".");}}
                    else {officer.avatar.Pose(0,dt);contactTime=0;}
                    break;
            }
        }
        void ClearPolice(string status){police=PolicePhase.Patrol;contactTime=0;officerRoute=new Vector3[0];officerIndex=0;message=status;}
        void Walk(Civilian p,Vector3 target,float speed,float dt,bool cycle=true){
            var d=target-p.root.position;d.y=0;
            if(d.magnitude<.5f){if(cycle)p.next=(p.next+1)%p.path.Length;p.stuck=0;p.avatar.Pose(0,dt);return;}
            d.Normalize();p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(d),dt*6);
            Vector3 old=p.root.position;p.motor.Move((d*speed+Vector3.down*2)*dt);
            float moved=new Vector2(old.x-p.root.position.x,old.z-p.root.position.z).magnitude;
            if(cycle&&moved<speed*dt*.15f){p.stuck+=dt;if(p.stuck>3f){p.next=(p.next+1)%p.path.Length;p.stuck=0;}}else p.stuck=0;
            float actualSpeed=moved/Mathf.Max(.001f,dt);
            float blend=actualSpeed<=1.3f?.5f*Mathf.Clamp01(actualSpeed/1.3f):.5f+.5f*Mathf.InverseLerp(1.3f,3.2f,actualSpeed);
            p.avatar.Pose(blend,dt,metersPerSecond:actualSpeed);
        }
        void RegisterStrike(){
            if(practiceBag){
                Vector3 d=HarborDistrict.Practice-player.position;d.y=0;
                if(d.magnitude<1.65f&&Vector3.Dot(player.forward,d.normalized)>.15f){
                    bagSwing=24;practiceHits++;audio?.Contact();
                    if(practiceHits%6==0){progress.Earn(60);audio?.Reward();message="Training set complete! +$60.";}
                    else message="Bag training "+(practiceHits%6)+"/6.";
                    return;
                }
            }
            Civilian victim=null;float distance=1.8f;
            foreach(var p in civilians){
                Vector3 d=p.root.position-player.position;d.y=0;
                if(Time.time<p.downUntil||d.magnitude>distance||Vector3.Dot(player.forward,d.normalized)<.25f||!Visible(player.position,p.root.position,p.root))continue;
                distance=d.magnitude;victim=p;
            }
            if(victim==null){message="Training strike "+(combo+1)+" / 4";return;}
            victim.hitUntil=Time.time+.65f;if(combo==3)victim.downUntil=Time.time+2.5f;Vector3 recoil=victim.root.position-player.position;recoil.y=0;victim.recoil=recoil.normalized;
            message=combo==3?"Combo finisher — knockdown.":"Contact — resident recoils.";audio?.Contact();
            // Victim or a local witness must have line of sight; no spontaneous police spawn.
            if(Visible(victim.root.position,player.position,player))BeginReport(player.position);
            else foreach(var witness in civilians)if(witness!=victim&&Vector3.Distance(witness.root.position,player.position)<8&&Visible(witness.root.position,player.position,player)){BeginReport(player.position);break;}
        }
        void ToggleVehicle(){
            if(flying){
                if(!helicopter.ExitPoint(out var exit)){message="Land on clear ground and stop before exiting.";return;}
                flying=false;flightBeacon.gameObject.SetActive(false);player.position=exit;player.gameObject.SetActive(true);motor.enabled=true;yaw=helicopter.Root.eulerAngles.y;vertical=0;message="Helicopter parked.";return;
            }
            if(!driving&&helicopter!=null&&Vector3.Distance(player.position,helicopter.Root.position)<4.2f&&Vector3.Distance(player.position,helicopter.Root.position)<Vector3.Distance(player.position,vehicle.position)){
                flying=true;motor.enabled=false;player.gameObject.SetActive(false);UpdateRouteMarker();yaw=helicopter.Root.eulerAngles.y;carLookOffset=0;pitch=17;
                flightGate=0;flightComplete=false;flightStarted=Time.time;flightBeacon.position=flightRoute[0];flightBeacon.gameObject.SetActive(true);
                message="SHIFT climb / SPACE descend. W/S fly, A/D turn. Follow cyan air tour.";return;
            }
            if(driving){
                if(vehicle.linearVelocity.magnitude>2.0f){message="Stop the coupe before exiting.";return;}
                var exit=vehicle.position+vehicle.transform.right*1.65f;exit.y=.15f;
                if(Physics.CheckCapsule(exit+Vector3.up*.34f,exit+Vector3.up*1.45f,.30f,~(1<<2))){message="Exit blocked.";return;}
                driving=false;UpdateRouteMarker();yaw=vehicle.rotation.eulerAngles.y;player.position=exit;player.gameObject.SetActive(true);motor.enabled=true;message="On foot";
            }else if(Vector3.Distance(player.position,vehicle.position)<3.4f){
                driving=true;if(routeStarted<0)routeStarted=Time.time;UpdateRouteMarker();motor.enabled=false;player.gameObject.SetActive(false);yaw=vehicle.rotation.eulerAngles.y;carLookOffset=0;vehicle.WakeUp();message="Follow the amber checkpoint. W accelerate / S reverse / SPACE brake";
            }else message="Move closer to the coupe or helicopter.";
        }
        void HitPedestrian(Civilian p,Vector3 driven,float speed,float dt){
            if(p==null||speed<4.2f||p.ignoresCar||Time.time<p.downUntil)return;
            Vector3 relative=vehicle.transform.InverseTransformPoint(p.root.position);
            float forward=Vector3.Dot(driven,vehicle.transform.forward);
            if(Mathf.Abs(relative.x)>1.35f||Mathf.Abs(relative.y)>.95f)return;
            float reach=2.35f+speed*dt;
            if(forward>=0?(relative.z<.45f||relative.z>reach):(relative.z>-.45f||relative.z< -reach))return;
            p.downUntil=Time.time+3.2f;p.hitUntil=Time.time+.8f;p.ignoresCar=true;Physics.IgnoreCollision(p.motor,carBodyCollider,true);
            p.recoil=driven.normalized;condition.ApplyImpact(speed,.32f);audio?.Contact();
            BeginReport(vehicle.position);message="Pedestrian collision. Slow down.";
        }
        void FixedUpdate(){
            traffic?.Tick(Time.fixedDeltaTime);
            if(!vehicle || input==null)return;
            var velocity=vehicle.linearVelocity;
            var forward=vehicle.rotation*Vector3.forward;
            var side=vehicle.rotation*Vector3.right;
            float dt=Time.fixedDeltaTime;
            if(!driving||cityMenu){
                throttleReadout=steeringReadout=0;
                var parked=Vector3.MoveTowards(new Vector3(velocity.x,0,velocity.z),Vector3.zero,dt*12f);
                vehicle.linearVelocity=new Vector3(parked.x,velocity.y,parked.z);
                return;
            }
            var command=input.Move;
            // Keyboard and touch both feed the same controller; arrow keys are a second keyboard option.
            var k=Keyboard.current;
            if(k!=null){
                var arrows=new Vector2((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0),(k.upArrowKey.isPressed?1:0)-(k.downArrowKey.isPressed?1:0));
                if(arrows.sqrMagnitude>.001f)command=Vector2.ClampMagnitude(arrows,1);
            }
            throttleReadout=command.y;steeringReadout=command.x;
            float longitudinal=Vector3.Dot(velocity,forward);
            float lateral=Vector3.Dot(velocity,side);
            bool brake=input.IsHeld(1);
            float target=brake?0:command.y*(command.y<0?7f:19f)*(condition!=null?condition.SpeedFactor:1f);
            bool reversing=Mathf.Abs(longitudinal)>.2f&&Mathf.Abs(target)>.1f&&Mathf.Sign(longitudinal)!=Mathf.Sign(target);
            float acceleration=brake?24f:reversing?17f:Mathf.Abs(target)<.1f?3.3f:9.5f;
            longitudinal=Mathf.MoveTowards(longitudinal,target,acceleration*dt);
            lateral=Mathf.MoveTowards(lateral,0,dt*16f);
            // Directly control the planar velocity but preserve solver-driven vertical movement.
            // Dynamic body + continuous collision detection still resolve contact with the environment.
            if(Mathf.Abs(longitudinal)>.1f || Mathf.Abs(command.y)>.1f)vehicle.WakeUp();
            float steerRate=Mathf.Lerp(76f,35f,Mathf.InverseLerp(1f,19f,Mathf.Abs(longitudinal)));
            float turn=Mathf.Abs(longitudinal)>.12f?command.x*Mathf.Sign(longitudinal)*steerRate*dt:0;
            Quaternion heading=vehicle.rotation*Quaternion.Euler(0,turn,0);
            if(Mathf.Abs(turn)>.001f)vehicle.MoveRotation(heading);
            Vector3 driven=heading*Vector3.forward*longitudinal + heading*Vector3.right*lateral;
            float speed=driven.magnitude;
            if(speed>3.2f){
                foreach(var resident in civilians)HitPedestrian(resident,driven,speed,dt);
                HitPedestrian(officer,driven,speed,dt);
                int count=Physics.BoxCastNonAlloc(vehicle.position+Vector3.up*.07f,new Vector3(.88f,.46f,2.02f),driven.normalized,carHits,vehicle.rotation,speed*dt+.08f,~(1<<2),QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)if(carHits[i].collider&&Mathf.Abs(carHits[i].normal.y)<.55f&&!(carHits[i].collider is CharacterController)){
                    condition.ApplyImpact(Mathf.Abs(Vector3.Dot(driven,carHits[i].normal)));break;
                }
            }
            vehicle.linearVelocity=new Vector3(driven.x,velocity.y,driven.z);
            wheelSpin=(wheelSpin+longitudinal*dt*180f/(Mathf.PI*Mathf.Max(.1f,wheelRadius)))%360f;
            if(wheelRolling!=null)for(int i=0;i<wheelRolling.Length;i++){
                if(!wheelRolling[i])continue;
                wheelRolling[i].localRotation=Quaternion.Euler(wheelSpin,0,0);
                wheelSteering[i].localRotation=Quaternion.Euler(0,i%2==1?command.x*25f:0,0);
            }
        }
        void LateUpdate(){
            if(!driving&&!flying)avatar?.LatePose();foreach(var resident in civilians)resident.avatar.LatePose();officer?.avatar.LatePose();
            if(!cam)return;
            var target=flying?helicopter.Root.position+Vector3.up*(first?1.5f:1.95f)+(first?helicopter.Root.forward*.95f:Vector3.zero):driving?vehicle.transform.position+Vector3.up*(first?1.20f:.82f)+(first?vehicle.transform.forward*.46f:Vector3.zero):player.position+Vector3.up*1.48f;
            if(driving||flying)yaw=Mathf.LerpAngle(yaw,flying?helicopter.Root.eulerAngles.y:vehicle.rotation.eulerAngles.y,1-Mathf.Exp(-Time.deltaTime*5f));float angle=yaw+(driving||flying?carLookOffset:0f);
            var rot=Quaternion.Euler(pitch,angle,0);var dir=rot*Vector3.forward;float dist=first?(driving?.48f:0.08f):(flying?11f:driving?6.8f:4.2f);var pos=first?target+dir*.14f:target-dir*dist;
            if(!first&&Physics.SphereCast(target,.22f,-dir,out var hit,dist,~(1<<2),QueryTriggerInteraction.Ignore))pos=target-dir*Mathf.Max(.2f,hit.distance-.12f);
            cam.transform.position=first?pos:Vector3.Lerp(cam.transform.position,pos,1-Mathf.Exp(-Time.deltaTime*15));cam.transform.rotation=rot;
            float speed=driving?new Vector2(vehicle.linearVelocity.x,vehicle.linearVelocity.z).magnitude:0;
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,driving?Mathf.Lerp(64,72,Mathf.Clamp01(speed/19f)):60,1-Mathf.Exp(-Time.deltaTime*4));
            if(!driving&&!flying){foreach(var rr in playerRenderers)rr.enabled=!first;}
        }
        void ResetPreview(){cityMenu=false;story?.Cancel();flying=false;helicopter?.Reset();if(flightBeacon)flightBeacon.gameObject.SetActive(false);flightGate=0;flightComplete=false;driving=false;player.gameObject.SetActive(true);motor.enabled=false;player.position=playerSpawn;player.rotation=spawnHeading;vertical=0;motor.enabled=true;vehicle.position=carSpawn;vehicle.rotation=spawnHeading;vehicle.linearVelocity=Vector3.zero;vehicle.angularVelocity=Vector3.zero;ClearPolice("Reset");jobs?.Cancel();condition?.Repair();lastImpactSound=-10;stamina=100;hitTime=0;queuedStrikeUntil=0;strikeResolved=true;practiceHits=0;first=false;routeIndex=completedLoops=0;routeStarted=-1;routeFinished=false;lastLoop=0;UpdateRouteMarker();throttleReadout=steeringReadout=carLookOffset=0;yaw=spawnHeading.eulerAngles.y;pitch=14;message="Preview reset.";}
        void CreateRouteMarker(){
            routeMarker=stage.Group("Checkpoint beacon",Vector3.zero);
            var c=new Color(1f,.64f,.12f);
            stage.Part("Checkpoint ring",PrimitiveType.Cylinder,new Vector3(0,.025f,0),new Vector3(5.6f,.018f,5.6f),new Color(.64f,.42f,.12f),false,routeMarker);
            stage.Part("Destination beacon",PrimitiveType.Cylinder,new Vector3(0,3.5f,0),new Vector3(.27f,3.5f,.27f),c,false,routeMarker);
            stage.Part("Destination crown",PrimitiveType.Sphere,new Vector3(0,7f,0),Vector3.one*.75f,c,false,routeMarker);
            UpdateRouteMarker();
        }
        void UpdateRouteMarker(){if(!routeMarker)return;routeMarker.position=route[routeIndex];routeMarker.gameObject.SetActive(driving&&!routeFinished);}
        void MapRect(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        Vector2 MapPoint(Vector3 p,Rect r){
            if(edison==null){float downtownScale=(r.width-10)/240f;return new Vector2(r.center.x+(p.x+6)*downtownScale,r.center.y-(p.z-46)*downtownScale);}
            var b=edison.Bounds;float scale=(r.height-10)/b.size.z;
            return new Vector2(r.center.x+(p.x-b.center.x)*scale,r.center.y-(p.z-b.center.z)*scale);
        }
        void MapLine(Vector2 a,Vector2 b,float width,Color color){
            var previous=GUI.matrix;float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle,a);MapRect(new Rect(a.x,a.y-width*.5f,Vector2.Distance(a,b),width),color);GUI.matrix=previous;
        }
        void DrawMiniMap(Rect safe){
            if(safe.width<760||safe.height<440)return;
            var r=new Rect(safe.xMax-143,safe.y+12,130,130);
            MapRect(r,new Color(.04f,.07f,.09f,.92f));
            if(edison!=null){for(int i=1;i<edison.Points.Length;i++)MapLine(MapPoint(edison.Points[i-1],r),MapPoint(edison.Points[i],r),3,new Color(.4f,.48f,.5f));}
            else {
                foreach(float x in new[]{-102f,-24f,24f,72f})MapLine(MapPoint(new Vector3(x,0,-56),r),MapPoint(new Vector3(x,0,145),r),7,new Color(.29f,.34f,.37f));
                foreach(float z in new[]{-24f,24f,101f})MapLine(MapPoint(new Vector3(-108,0,z),r),MapPoint(new Vector3(102,0,z),r),7,new Color(.29f,.34f,.37f));
                var river=MapPoint(new Vector3(111,0,150),r);MapRect(new Rect(river.x,river.y,Mathf.Max(2,r.xMax-river.x),MapPoint(new Vector3(111,0,-58),r).y-river.y),new Color(.11f,.34f,.43f));
                var job=MapPoint(jobs.Goal,r);MapRect(new Rect(job.x-3,job.y-3,6,6),new Color(.18f,.92f,.65f));
                var pad=MapPoint(PoplarDistrict.Helipad,r);MapRect(new Rect(pad.x-3,pad.y-3,6,6),new Color(1,.73f,.25f));
                var home=MapPoint(PoplarDistrict.Safehouse,r);MapRect(new Rect(home.x-3,home.y-3,6,6),new Color(.20f,.84f,.91f));
                var garage=MapPoint(HarborDistrict.Repair,r);MapRect(new Rect(garage.x-2,garage.y-2,4,4),new Color(.45f,.74f,1));
            }
            if(story!=null&&story.Active){var dest=MapPoint(story.Goal,r);MapRect(new Rect(dest.x-4,dest.y-4,8,8),new Color(1,.44f,.15f));}
            if(!edisonMode){var landmark=MapPoint(NorthDistrict.Lighthouse,r);MapRect(new Rect(landmark.x-2,landmark.y-2,4,4),Color.white);}
            var p=MapPoint(driving?vehicle.position:flying?helicopter.Root.position:player.position,r);MapRect(new Rect(p.x-3,p.y-3,6,6),Color.white);
            if(helicopter!=null){var h=MapPoint(helicopter.Root.position,r);MapRect(new Rect(h.x-2,h.y-2,4,4),new Color(.20f,.88f,.96f));if(flying&&!flightComplete){var dest=MapPoint(flightRoute[flightGate],r);MapRect(new Rect(dest.x-4,dest.y-4,8,8),new Color(.20f,.88f,.96f));}}
            if(!driving){var v=MapPoint(vehicle.position,r);MapRect(new Rect(v.x-3,v.y-3,6,6),new Color(.82f,.16f,.21f));}
            if(driving&&!routeFinished){var h=MapPoint(route[routeIndex],r);MapRect(new Rect(h.x-4,h.y-4,8,8),new Color(1,.65f,.2f));}
            GUI.Label(new Rect(r.x+4,r.y+2,32,20),"N  ↑");
            if(driving)GUI.Label(new Rect(r.x-14,r.yMax+2,170,21),routeFinished?"ROUTE COMPLETE":$"CP {routeIndex+1}/{route.Length} • LOOP {completedLoops}");
        }
        bool TrySwitchDistrict(){
            string next=edisonMode?"Build001":"Build003Edison";
            if(!Application.CanStreamedLevelBeLoaded(next))return false;
            SceneManager.LoadScene(next);return true;
        }
        void Travel(Vector3 destination){
            if(driving||flying){message="Exit the vehicle before quick travel.";cityMenu=false;return;}
            destination.y=.18f;
            if(Physics.CheckCapsule(destination+Vector3.up*.34f,destination+Vector3.up*1.45f,.32f,~(1<<2),QueryTriggerInteraction.Ignore)){message="Destination blocked; choose another.";cityMenu=false;return;}
            story?.Cancel();jobs?.Cancel();motor.enabled=false;player.position=destination;motor.enabled=true;vertical=0;cityMenu=false;message="Quick travel complete. Active jobs cancelled; car stays parked.";
        }
        void DrawCityMenu(Rect safe){
            float width=Mathf.Min(680,safe.width-24),height=Mathf.Min(420,safe.height-16);
            var r=new Rect(safe.center.x-width*.5f,safe.center.y-height*.5f,width,height);
            MapRect(safe,new Color(0,0,0,.58f));MapRect(r,new Color(.028f,.045f,.065f,.98f));
            var title=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};title.normal.textColor=Color.white;
            GUI.Label(new Rect(r.x+18,r.y+8,width-110,30),"CITY GUIDE  /  STORY & TRAVEL",title);
            if(GUI.Button(new Rect(r.xMax-91,r.y+9,79,31),"BACK")){cityMenu=false;return;}
            float column=(width-54)*.5f;
            GUI.Label(new Rect(r.x+18,r.y+48,column,22),"STORY & SIDE JOBS");
            GUI.Label(new Rect(r.x+column+35,r.y+48,column,22),"QUICK TRAVEL  •  ON FOOT");
            float row=Mathf.Min(42,(height-110)/6f);
            for(int i=0;i<story.Jobs.Length;i++){
                GUI.enabled=story.Unlocked(i)&&!driving&&!flying;
                if(GUI.Button(new Rect(r.x+18,r.y+75+i*row,column,row-5),story.Jobs[i].Title+"  +$"+story.Jobs[i].Reward)){
                    jobs.Cancel();message=story.Start(i);cityMenu=false;
                }
            }
            GUI.enabled=true;
            string[] labels={"Downtown","Poplar safehouse","Helipad","Pine Grove park","Lighthouse","Parked coupe"};
            Vector3[] places={playerSpawn,PoplarDistrict.Safehouse,new Vector3(-109,0,0),new Vector3(0,0,86),new Vector3(83,0,127),vehicle.position+vehicle.transform.right*2.6f};
            for(int i=0;i<labels.Length;i++){
                GUI.enabled=!driving&&!flying;
                if(GUI.Button(new Rect(r.x+column+35,r.y+75+i*row,column,row-5),labels[i]))Travel(places[i]);
            }
            GUI.enabled=true;
            GUI.Label(new Rect(r.x+18,r.yMax-28,width-36,22),"Travel cancels active jobs. Chapter "+story.Completed+" / 3 completed.");
        }
        void OnGUI(){
            if(input==null||progress==null||condition==null||visuals==null)return;var actual=input.Safe;
            var previous=GUI.matrix;
            float scale=Mathf.Clamp(Mathf.Min(actual.width/900f,actual.height/500f),.65f,2.6f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(actual.x,actual.y,0),Quaternion.identity,new Vector3(scale,scale,1));
            var safe=new Rect(0,0,actual.width/scale,actual.height/scale);
            if(cityMenu&&!edisonMode){DrawCityMenu(safe);GUI.matrix=previous;return;}
            float hudWidth=Mathf.Min(392,safe.width*.48f),hudHeight=edisonMode?121:145;
            var panel=new Rect(safe.x+12,safe.y+10,hudWidth,hudHeight);
            MapRect(panel,new Color(.025f,.045f,.065f,.80f));
            MapRect(new Rect(panel.x,panel.y,2,hudHeight),new Color(1,.69f,.25f));
            var title=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=15};title.normal.textColor=new Color(.89f,.94f,.97f);
            var status=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=22};status.normal.textColor=Color.white;
            var note=new GUIStyle(GUI.skin.label){fontSize=12};note.normal.textColor=new Color(.82f,.90f,.94f);
            GUI.Label(new Rect(panel.x+12,panel.y+5,hudWidth-22,22),edisonMode?"EDISON PARKWAY":"TWIN BRIDGE CITY",title);
            GUI.Label(new Rect(panel.x+12,panel.y+25,hudWidth-22,30),flying?$"{helicopter.Speed*3.6f:0} km/h    ALT {helicopter.Altitude:0} m":driving?$"{new Vector2(vehicle.linearVelocity.x,vehicle.linearVelocity.z).magnitude*3.6f:0} km/h   |   ${progress.Credits}":$"${progress.Credits}     ON FOOT",status);
            float elapsed=routeStarted<0?0:routeFinished?lastLoop:Time.time-routeStarted;
            GUI.Label(new Rect(panel.x+12,panel.y+54,hudWidth-20,19),flying?$"AIR TOUR  •  {fps:0} FPS  •  BUILD 009":driving?$"CAR {condition.Health:0}%  •  TIME {elapsed:0.0}s  •  {fps:0} FPS":$"STAMINA {stamina:0}%  •  {fps:0} FPS  •  BUILD 009",note);
            var bar=new Rect(panel.x+12,panel.y+75,hudWidth-24,5);
            MapRect(bar,new Color(.11f,.18f,.23f));MapRect(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01((driving?condition.Health:stamina)/100),bar.height),new Color(.24f,.76f,.69f));
            if(!edisonMode)GUI.Label(new Rect(panel.x+12,panel.y+84,hudWidth-22,21),flying?(flightComplete?"AIR TOUR COMPLETE":$"AIR TOUR  {flightGate}/{flightRoute.Length}"):story.Active?story.Objective:jobs.Objective,note);
            var feedback=new GUIStyle(note){wordWrap=true};
            GUI.Label(new Rect(panel.x+12,panel.y+(edisonMode?82:103),hudWidth-24,37),message,feedback);
            DrawMiniMap(safe);
            string next=edisonMode?"Build001":"Build003Edison";
            if(Application.CanStreamedLevelBeLoaded(next)&&safe.width>760){
                if(GUI.Button(new Rect(safe.xMax-305,safe.y+12,146,36),edisonMode?"DOWNTOWN":"EDISON DRIVE"))TrySwitchDistrict();
            }
            if(GUI.Button(new Rect(safe.x+12,safe.y+(edisonMode?142:166),148,30),"GRAPHICS: "+visuals.Label))CycleGraphics();
            if(GUI.Button(new Rect(safe.x+166,safe.y+(edisonMode?142:166),130,30),weather.Label))CycleWeather();
            if(!edisonMode&&!driving&&!flying&&GUI.Button(new Rect(safe.x+12,safe.y+201,146,32),"CITY / JOBS"))cityMenu=true;
            if(Application.CanStreamedLevelBeLoaded("Build012PortHuron")&&GUI.Button(new Rect(safe.x+166,safe.y+201,146,32),"SURVEY CITY"))SceneManager.LoadScene("Build012PortHuron");
            if(first&&!driving&&!flying){MapRect(new Rect(safe.center.x-9,safe.center.y-1,18,2),new Color(1,1,1,.72f));MapRect(new Rect(safe.center.x-1,safe.center.y-9,2,18),new Color(1,1,1,.72f));}
            if(!showTouch)GUI.Label(new Rect(safe.x+15,safe.yMax-30,Mathf.Min(680,safe.width-28),24),flying?"W/S fly • A/D turn • SHIFT climb • SPACE descend • E exit landed • B weather":"WASD • SHIFT run • E enter • Q use • F strike • L lights • B weather • P graphics • K touch • R reset");
            GUI.matrix=previous;if(showTouch)input.Draw(driving,flying);
        }
        void OnDestroy(){weather?.Dispose();vehicleLights?.Dispose();visuals?.Dispose();audio?.Dispose();edison?.Dispose();harbor?.Dispose();art?.Dispose();input?.Dispose();stage?.Dispose();if(carContact!=null)Destroy(carContact);}
    }
}
