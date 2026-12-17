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
        EdisonDrive edison; DowntownTraffic traffic;
        Vector3 playerSpawn=new Vector3(-24,.1f,-42),carSpawn=new Vector3(-24,.6f,-35); Quaternion spawnHeading=Quaternion.identity;
        float routeStarted=-1,lastLoop,bestLoop; int credits; bool routeFinished;
        PreviewStage stage; DowntownArt art; PreviewControls input; Camera cam; CharacterController motor;
        PreviewAvatar avatar; Transform player; Rigidbody vehicle;
        Renderer[] playerRenderers; Light sun; readonly List<Light> nightLights=new List<Light>(); Transform routeMarker; int routeIndex; int completedLoops; Vector3[] route=new[]{new Vector3(-24,0,24),new Vector3(24,0,24),new Vector3(24,0,-24),new Vector3(-24,0,-24)}; PhysicsMaterial carContact; float throttleReadout, steeringReadout, wheelSpin, carLookOffset; Transform[] wheelSteering, wheelRolling; bool driving,night,first; float yaw=0,pitch=14,vertical,fps,hitTime,dispatchAt=-1,reportedAt=-1,comboClock; int combo=-1;
        string message="Walk to the crimson coupe and enter.";
        readonly List<Civilian> civilians=new List<Civilian>();
        Civilian officer; Vector3 reportPosition;
        readonly Color asphalt=new Color(.15f,.17f,.19f), concrete=new Color(.52f,.53f,.52f), cream=new Color(.76f,.69f,.55f), dark=new Color(.10f,.15f,.19f), grass=new Color(.19f,.28f,.20f), brick=new Color(.49f,.25f,.19f);
        class Civilian { public Transform root; public CharacterController motor; public PreviewAvatar avatar; public Vector3[] path; public int next; public float stuck; public float walkSpeed=1.35f; }
        void Awake(){
            Application.targetFrameRate=60; Screen.orientation=ScreenOrientation.LandscapeLeft;
            stage=new PreviewStage(transform);art=new DowntownArt(stage);input=new PreviewControls(
                new PreviewControls.ActionKey("ENTER / EXIT",Key.E),new PreviewControls.ActionKey("JUMP / BRAKE",Key.Space),
                new PreviewControls.ActionKey("SPRINT",Key.LeftShift),new PreviewControls.ActionKey("VIEW",Key.V),
                new PreviewControls.ActionKey("STRIKE",Key.F),new PreviewControls.ActionKey("LIGHT",Key.L),
                new PreviewControls.ActionKey("RESET",Key.R));
            BuildWorld(); SpawnPlayer();SpawnVehicle();if(!edisonMode){SpawnCivilians();SpawnTraffic();}SpawnCamera();CreateRouteMarker();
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
            stage.Box("Ground",new Vector3(0,-.3f,0),new Vector3(134,.6f,134),grass);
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
            // Boundary colliders are visible low concrete planters, not an invisible map edge.
            foreach(float x in new[]{-59f,59f})stage.Box("District edge",new Vector3(x,.45f,0),new Vector3(.8f,.9f,118),concrete);
            foreach(float z in new[]{-59f,59f})stage.Box("District edge",new Vector3(0,.45f,z),new Vector3(118,.9f,.8f),concrete);
            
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
            BuildCarVisual(r,color,false);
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
            var body=t.gameObject.AddComponent<BoxCollider>();body.size=new Vector3(1.85f,1.1f,4.15f);body.center=new Vector3(0,.05f,0);
            vehicle=t.gameObject.AddComponent<Rigidbody>();vehicle.mass=1250;vehicle.linearDamping=.04f;vehicle.angularDamping=5;vehicle.useGravity=true;vehicle.isKinematic=false;vehicle.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;vehicle.interpolation=RigidbodyInterpolation.Interpolate;vehicle.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            // A low-friction body collider plus controlled planar velocity avoids static-friction lockup.
            carContact=new PhysicsMaterial("Arcade vehicle contact"){staticFriction=0f,dynamicFriction=0f,bounciness=0f,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};body.sharedMaterial=carContact;
            var model=Resources.Load<GameObject>("Vehicles/Coupe");
            if(model){var m=Instantiate(model,t);foreach(var c in m.GetComponentsInChildren<Collider>())c.enabled=false;}
            else BuildCarVisual(t,new Color(.42f,.045f,.065f),true);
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
            officer=Person("Patrol officer",new[]{new Vector3(-32,.1f,-50),new Vector3(-32,.1f,-32),new Vector3(-34,.1f,-18),new Vector3(-34,.1f,18),new Vector3(-32,.1f,50)},new Color(.12f,.19f,.34f),"Characters/Officer");
        }
        void SpawnTraffic(){
            traffic=new DowntownTraffic();
            Color[] paints={new Color(.19f,.31f,.43f),new Color(.64f,.65f,.62f),new Color(.15f,.19f,.20f)};
            for(int i=0;i<3;i++){
                var t=stage.Group("Traffic car "+(i+1),traffic.StartingPoint(i));t.rotation=traffic.StartingRotation(i);
                var col=t.gameObject.AddComponent<BoxCollider>();col.size=new Vector3(1.83f,1.05f,4.10f);col.center=Vector3.up*.05f;
                var body=t.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                BuildCarVisual(t,paints[i],false);
                traffic.Register(body,i);
            }
        }
        void SpawnCamera(){var o=new GameObject("Preview camera");o.transform.SetParent(transform);cam=o.AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.15f;cam.farClipPlane=edisonMode?290:180;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;o.AddComponent<AudioListener>();}
        void Update(){
            float dt=Time.deltaTime;input.Poll();fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,dt),dt*2);if(driving){carLookOffset=Mathf.Clamp(carLookOffset+input.Look.x*.18f,-120f,120f);if(Mathf.Abs(input.Look.x)<.01f)carLookOffset=Mathf.MoveTowards(carLookOffset,0,dt*38f);}else yaw+=input.Look.x*.18f;pitch=Mathf.Clamp(pitch-input.Look.y*.15f,-18,58);
            if(input.Pressed(0))ToggleVehicle();
            if(input.Pressed(3))first=!first;
            if(input.Pressed(5)){night=!night;foreach(var l in nightLights)l.enabled=night;sun.intensity=night?.38f:1.6f;sun.color=night?new Color(.35f,.5f,1):new Color(1,.87f,.72f);RenderSettings.ambientLight=night?new Color(.23f,.28f,.44f):new Color(.58f,.62f,.70f);RenderSettings.fogColor=night?new Color(.09f,.14f,.24f):new Color(.54f,.65f,.73f);cam.backgroundColor=RenderSettings.fogColor;}
            if(input.Pressed(6))ResetPreview();
            if(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame&&TrySwitchDistrict())return;
            if(edison!=null&&edison.IsOutside(driving?vehicle.position:player.position))ResetPreview();
            if(!driving){
                var d=Quaternion.Euler(0,yaw,0)*new Vector3(input.Move.x,0,input.Move.y);
                float run=input.IsHeld(2)?5.8f:2.8f;
                if(d.sqrMagnitude>.01f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(d),dt*13);
                if(motor.isGrounded){vertical=-2;if(input.Pressed(1))vertical=5;}
                vertical+=-18*dt;Vector3 oldPosition=player.position;motor.Move((d*run+Vector3.up*vertical)*dt);
                float traveled=new Vector2(player.position.x-oldPosition.x,player.position.z-oldPosition.z).magnitude;
                if(input.Pressed(4)&&Time.time>=hitTime){combo=Time.time-comboClock<.9f?(combo+1)%4:0;comboClock=Time.time;hitTime=Time.time+.42f;RegisterStrike();}
                avatar.Pose(Mathf.Clamp01(traveled/Mathf.Max(.001f,dt*5.8f)),dt,Time.time<hitTime,Time.time<hitTime?combo:-1,Mathf.Clamp01((Time.time-comboClock)/.42f));
            }
            if(driving&&!routeFinished&&Vector3.Distance(new Vector3(vehicle.position.x,0,vehicle.position.z),route[routeIndex])<(edisonMode?9f:6f)){
                routeIndex++;
                if(routeIndex>=route.Length){
                    lastLoop=routeStarted<0?0:Time.time-routeStarted;bestLoop=bestLoop<=0?lastLoop:Mathf.Min(bestLoop,lastLoop);
                    completedLoops++;credits+=edisonMode?250:100;
                    if(edisonMode){routeFinished=true;routeIndex=route.Length-1;message="Survey drive complete!  $250 earned. R to drive again.";}
                    else{routeIndex=0;routeStarted=Time.time;message="Downtown loop complete!  $100 earned.";}
                }else message="Checkpoint reached. Follow the next amber beacon.";
                UpdateRouteMarker();
            }
            foreach(var p in civilians)Walk(p,p.path[p.next],p.walkSpeed,dt);
            if(officer==null)return;
            if(reportedAt>0&&Time.time>=reportedAt){reportedAt=-1;dispatchAt=Time.time+6;message="Dispatch received the fictional incident report.";}
            if(dispatchAt>0&&Time.time>=dispatchAt){
                Walk(officer,reportPosition,2.4f,dt,false);
                if(Vector3.Distance(officer.root.position,reportPosition)<1.4f){dispatchAt=-1;message="Officer reached the reported location; search ended.";}
            }else if(dispatchAt<0)Walk(officer,officer.path[officer.next],1.2f,dt);
        }
        void Walk(Civilian p,Vector3 target,float speed,float dt,bool cycle=true){
            var d=target-p.root.position;d.y=0;
            if(d.magnitude<.5f){if(cycle)p.next=(p.next+1)%p.path.Length;p.stuck=0;p.avatar.Pose(0,dt);return;}
            d.Normalize();p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(d),dt*6);
            Vector3 old=p.root.position;p.motor.Move((d*speed+Vector3.down*2)*dt);
            float moved=new Vector2(old.x-p.root.position.x,old.z-p.root.position.z).magnitude;
            if(cycle&&moved<speed*dt*.15f){p.stuck+=dt;if(p.stuck>3f){p.next=(p.next+1)%p.path.Length;p.stuck=0;}}else p.stuck=0;
            p.avatar.Pose(Mathf.Clamp01(moved/Mathf.Max(.001f,dt*2.8f))*.8f,dt);
        }
        void RegisterStrike(){
            if(officer==null){message="Training strike "+(combo+1)+" / 4";return;}
            if(reportedAt>0||dispatchAt>0)return;
            foreach(var p in civilians){
                var d=p.root.position-player.position;
                if(d.magnitude>2.0f||Vector3.Dot(player.forward,d.normalized)<.3f)continue;
                if(Physics.Linecast(player.position+Vector3.up,p.root.position+Vector3.up,out var h,~(1<<2))&&h.transform!=p.root)continue;
                reportPosition=player.position;reportedAt=Time.time+8;message="Witness report pending — 8 seconds.";return;
            }
            message="Training strike "+(combo+1)+" / 4";
        }
        void ToggleVehicle(){
            if(driving){
                if(vehicle.linearVelocity.magnitude>2.0f){message="Stop the coupe before exiting.";return;}
                var exit=vehicle.position+vehicle.transform.right*1.65f;exit.y=.15f;
                if(Physics.CheckCapsule(exit+Vector3.up*.34f,exit+Vector3.up*1.45f,.30f,~(1<<2))){message="Exit blocked.";return;}
                driving=false;UpdateRouteMarker();yaw=vehicle.rotation.eulerAngles.y;player.position=exit;player.gameObject.SetActive(true);motor.enabled=true;message="On foot";
            }else if(Vector3.Distance(player.position,vehicle.position)<3.4f){
                driving=true;if(routeStarted<0)routeStarted=Time.time;UpdateRouteMarker();motor.enabled=false;player.gameObject.SetActive(false);yaw=vehicle.rotation.eulerAngles.y;carLookOffset=0;vehicle.WakeUp();message="Follow the amber checkpoint. W accelerate / S reverse / SPACE brake";
            }else message="Move closer to the coupe.";
        }
        void FixedUpdate(){
            traffic?.Tick(Time.fixedDeltaTime);
            if(!vehicle || input==null)return;
            var velocity=vehicle.linearVelocity;
            var forward=vehicle.rotation*Vector3.forward;
            var side=vehicle.rotation*Vector3.right;
            float dt=Time.fixedDeltaTime;
            if(!driving){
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
            float target=brake?0:command.y*(command.y<0?7f:19f);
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
            vehicle.linearVelocity=new Vector3(driven.x,velocity.y,driven.z);
            wheelSpin=(wheelSpin+longitudinal*dt*180f/(Mathf.PI*.32f))%360f;
            if(wheelRolling!=null)for(int i=0;i<wheelRolling.Length;i++){
                if(!wheelRolling[i])continue;
                wheelRolling[i].localRotation=Quaternion.Euler(wheelSpin,0,0);
                wheelSteering[i].localRotation=Quaternion.Euler(0,i%2==1?command.x*25f:0,0);
            }
        }
        void LateUpdate(){
            if(!cam)return;
            var target=driving?vehicle.transform.position+Vector3.up*(first?1.20f:.82f)+(first?vehicle.transform.forward*.46f:Vector3.zero):player.position+Vector3.up*1.48f;
            if(driving)yaw=Mathf.LerpAngle(yaw,vehicle.rotation.eulerAngles.y,1-Mathf.Exp(-Time.deltaTime*5f));float angle=yaw+(driving?carLookOffset:0f);
            var rot=Quaternion.Euler(pitch,angle,0);var dir=rot*Vector3.forward;float dist=first?(driving?.48f:0.08f):(driving?6.8f:4.2f);var pos=first?target+dir*.14f:target-dir*dist;
            if(!first&&Physics.SphereCast(target,.22f,-dir,out var hit,dist,~(1<<2),QueryTriggerInteraction.Ignore))pos=target-dir*Mathf.Max(.2f,hit.distance-.12f);
            cam.transform.position=first?pos:Vector3.Lerp(cam.transform.position,pos,1-Mathf.Exp(-Time.deltaTime*15));cam.transform.rotation=rot;cam.fieldOfView=driving?66:60;
            if(!driving){foreach(var rr in playerRenderers)rr.enabled=!first;}
        }
        void ResetPreview(){driving=false;player.gameObject.SetActive(true);motor.enabled=false;player.position=playerSpawn;player.rotation=spawnHeading;vertical=0;motor.enabled=true;vehicle.position=carSpawn;vehicle.rotation=spawnHeading;vehicle.linearVelocity=Vector3.zero;vehicle.angularVelocity=Vector3.zero;reportedAt=dispatchAt=-1;first=false;routeIndex=completedLoops=0;routeStarted=-1;routeFinished=false;lastLoop=0;UpdateRouteMarker();throttleReadout=steeringReadout=carLookOffset=0;yaw=spawnHeading.eulerAngles.y;pitch=14;message="Preview reset.";}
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
            if(edison==null)return new Vector2(r.center.x+p.x*r.width/120f,r.center.y-p.z*r.height/120f);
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
            else {foreach(float x in new[]{-24f,24f}){var h=MapPoint(new Vector3(x,0,0),r);MapRect(new Rect(h.x-5,r.y+3,10,r.height-6),new Color(.29f,.34f,.37f));}
            foreach(float z in new[]{-24f,24f}){var h=MapPoint(new Vector3(0,0,z),r);MapRect(new Rect(r.x+3,h.y-5,r.width-6,10),new Color(.29f,.34f,.37f));}}
            var p=MapPoint(driving?vehicle.position:player.position,r);MapRect(new Rect(p.x-3,p.y-3,6,6),Color.white);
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
        void OnGUI(){
            if(input==null)return;var safe=input.Safe;
            GUI.Box(new Rect(safe.x+12,safe.y+10,Mathf.Min(488,safe.width-24),114),"");
            var title=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=20};
            GUI.Label(new Rect(safe.x+24,safe.y+15,380,26),edisonMode?"TWIN BRIDGE CITY / EDISON":"TWIN BRIDGE CITY / DOWNTOWN",title);
            GUI.Label(new Rect(safe.x+24,safe.y+42,380,24),driving?$"{new Vector2(vehicle.linearVelocity.x,vehicle.linearVelocity.z).magnitude*3.6f:0} km/h  |  THR {throttleReadout:+0.0;-0.0;0}  |  STEER {steeringReadout:+0.0;-0.0;0}":$"ON FOOT  |  {fps:0} FPS  |  Build 003");
            GUI.Label(new Rect(safe.x+24,safe.y+66,460,24),(driving?message:Vector3.Distance(player.position,vehicle.position)<3.4f?"E / ENTER — Crimson Coupe":message));
            float elapsed=routeStarted<0?0:routeFinished?lastLoop:Time.time-routeStarted;
            GUI.Label(new Rect(safe.x+24,safe.y+89,460,24),$"CREDITS ${credits}   •   TIME {elapsed:0.0}s   •   BEST {(bestLoop>0?bestLoop.ToString("0.0")+"s":"—")}");
            DrawMiniMap(safe);input.Draw();
            string next=edisonMode?"Build001":"Build003Edison";
            if(Application.CanStreamedLevelBeLoaded(next)&&safe.width>760){
                if(GUI.Button(new Rect(safe.xMax-158,safe.y+174,146,36),edisonMode?"DOWNTOWN":"EDISON DRIVE"))TrySwitchDistrict();
            }
        }
        void OnDestroy(){edison?.Dispose();art?.Dispose();stage?.Dispose();if(carContact!=null)Destroy(carContact);}
    }
}
