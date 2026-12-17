using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TBC.Preview
{
    [DisallowMultipleComponent]
    public sealed class DowntownPreview : MonoBehaviour
    {
        PreviewStage stage; PreviewControls input; Camera cam; CharacterController motor;
        PreviewAvatar avatar; Transform player; Rigidbody vehicle; Transform[] wheels;
        Renderer[] playerRenderers; Light sun; PhysicsMaterial carContact; float throttleReadout, steeringReadout, wheelSpin, carLookOffset; Transform[] wheelSteering, wheelRolling; bool driving,night,first; float yaw=0,pitch=14,vertical,fps,hitTime,dispatchAt=-1,reportedAt=-1,comboClock; int combo=-1;
        string message="Walk to the crimson coupe and enter.";
        readonly List<Civilian> civilians=new List<Civilian>();
        Civilian officer; Vector3 reportPosition;
        readonly Color asphalt=new Color(.15f,.17f,.19f), concrete=new Color(.52f,.53f,.52f), cream=new Color(.76f,.69f,.55f), dark=new Color(.10f,.15f,.19f), grass=new Color(.19f,.28f,.20f), brick=new Color(.49f,.25f,.19f);
        class Civilian { public Transform root; public CharacterController motor; public PreviewAvatar avatar; public Vector3[] path; public int next; }
        void Awake(){
            Application.targetFrameRate=60; Screen.orientation=ScreenOrientation.LandscapeLeft;
            stage=new PreviewStage(transform);input=new PreviewControls(
                new PreviewControls.ActionKey("ENTER / EXIT",Key.E),new PreviewControls.ActionKey("JUMP / BRAKE",Key.Space),
                new PreviewControls.ActionKey("SPRINT",Key.LeftShift),new PreviewControls.ActionKey("VIEW",Key.V),
                new PreviewControls.ActionKey("STRIKE",Key.F),new PreviewControls.ActionKey("LIGHT",Key.L),
                new PreviewControls.ActionKey("RESET",Key.R));
            BuildWorld(); SpawnPlayer();SpawnVehicle();SpawnCivilians();SpawnCamera();
        }
        void BuildWorld(){
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.62f,.70f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=65;RenderSettings.fogEndDistance=160;RenderSettings.fogColor=new Color(.54f,.65f,.73f);
            var lightObj=new GameObject("Sun");lightObj.transform.SetParent(transform);sun=lightObj.AddComponent<Light>();
            sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.shadowStrength=.82f;sun.intensity=1.6f;sun.color=new Color(1,.87f,.72f);sun.transform.rotation=Quaternion.Euler(38,-38,0);
            RenderSettings.sun=sun;
            stage.Box("Ground",new Vector3(0,-.3f,0),new Vector3(134,.6f,134),grass);
            // Deliberately provisional city block; actual GIS coordinates are staged separately.
            foreach(float x in new[]{-24f,24f}) {
                stage.Box("North-south road",new Vector3(x,.013f,0),new Vector3(12,.025f,112),asphalt,false);
                for(int i=-5;i<=5;i++)Mark(new Vector3(x,.04f,i*9),new Vector3(.11f,.012f,3.2f),new Color(.92f,.72f,.31f));
                foreach(float shift in new[]{-7.2f,7.2f})stage.Box("Sidewalk",new Vector3(x+shift,.08f,0),new Vector3(2.4f,.16f,112),concrete);
            }
            foreach(float z in new[]{-24f,24f}){
                stage.Box("East-west road",new Vector3(0,.016f,z),new Vector3(112,.025f,12),asphalt,false);
                for(int i=-5;i<=5;i++)Mark(new Vector3(i*9,.044f,z),new Vector3(3.2f,.012f,.11f),new Color(.92f,.72f,.31f));
                foreach(float shift in new[]{-7.2f,7.2f})stage.Box("Sidewalk",new Vector3(0,.07f,z+shift),new Vector3(112,.14f,2.4f),concrete);
            }
            // Break sidewalk collision at intersections (replace the continuous east-west curb mesh with non-blocking visuals for the slice).
            foreach(var c in GetComponentsInChildren<BoxCollider>())if(c.gameObject.name=="Sidewalk")c.enabled=false;
            foreach(float x in new[]{-24f,24f})foreach(float z in new[]{-24f,24f}){
                for(int i=0;i<7;i++){Mark(new Vector3(x-4.5f+i*1.5f,.055f,z-6.8f),new Vector3(.7f,.015f,2.0f),Color.white);Mark(new Vector3(x-6.8f,.055f,z-4.5f+i*1.5f),new Vector3(2,.015f,.7f),Color.white);}
            }
            stage.Box("Central plaza paving",new Vector3(0,.03f,0),new Vector3(32,.06f,32),concrete,false);
            Building("McMORRAN  /  ARENA",new Vector3(-6,0,7),16,9,16,cream,0,true);
            Building("SPERRY'S  /  CINEMA",new Vector3(10,0,-8),12,12,13,brick,180,true);
            for(int i=0;i<4;i++){
                Building(new[]{"RECORDS","COFFEE","MARKET","STUDIO"}[i],new Vector3(-42,0,-39+i*25),15,6+i%2*3,17,i%2==0?brick:cream,90,false);
                Building(new[]{"DINER","BOOKS","LOFT","HOTEL"}[i],new Vector3(42,0,-39+i*25),15,7+i%2*4,17,i%2==0?cream:brick,-90,false);
            }
            foreach(float x in new[]{-14f,14f})for(int j=-2;j<=2;j++){Tree(new Vector3(x,0,j*10));}
            for(int i=0;i<5;i++){Lamp(new Vector3(-16,0,-46+i*22));Lamp(new Vector3(16,0,-46+i*22));}
            for(int i=0;i<4;i++){
                stage.Box("Bench seat",new Vector3(-12,.55f,-12+i*7),new Vector3(2,.16f,.55f),brick);
                stage.Box("Bench back",new Vector3(-12,.86f,-12.23f+i*7),new Vector3(2,.55f,.12f),dark);
            }
            // Boundary colliders are visible low concrete planters, not an invisible map edge.
            foreach(float x in new[]{-59f,59f})stage.Box("District edge",new Vector3(x,.45f,0),new Vector3(.8f,.9f,118),concrete);
            foreach(float z in new[]{-59f,59f})stage.Box("District edge",new Vector3(0,.45f,z),new Vector3(118,.9f,.8f),concrete);
            stage.Sign("DOWNTOWN  •  PROVISIONAL BLOCK",new Vector3(0,3,-28),new Vector3(0,180,0),1.0f,Color.white);
        }
        void Mark(Vector3 p,Vector3 size,Color c)=>stage.Box("Road marking",p,size,c,false);
        void Building(string name,Vector3 p,float width,float height,float depth,Color paint,float rot,bool special){
            var b=stage.Group(name,p);b.localEulerAngles=new Vector3(0,rot,0);
            stage.Box("Shell",new Vector3(0,height/2,0),new Vector3(width,height,depth),paint,true,b);
            stage.Box("Cornice",new Vector3(0,height,0),new Vector3(width+.5f,.45f,depth+.5f),cream,false,b);
            for(float x=-width/2+1.4f;x<width/2-1;x+=2.4f){
                for(float y=2;y<height-1;y+=3){
                    stage.Box("Window",new Vector3(x,y,-depth/2-.026f),new Vector3(1.5f,1.8f,.08f),dark,false,b);
                    stage.Box("Window sill",new Vector3(x,y-.94f,-depth/2-.11f),new Vector3(1.75f,.12f,.24f),cream,false,b);
                }
            }
            for(float x=-width/2+1;x<width/2;x+=3.2f)for(float y=2;y<height-1;y+=3)
                stage.Box("Rear window",new Vector3(x,y,depth/2+.04f),new Vector3(1.6f,1.75f,.09f),dark,false,b);
            stage.Box("Storefront door",new Vector3(0,1.3f,-depth/2-.12f),new Vector3(2.1f,2.6f,.12f),dark,false,b);
            stage.Box("Canopy",new Vector3(0,3.4f,-depth/2-.75f),new Vector3(width*.8f,.28f,1.5f),special?new Color(.26f,.12f,.09f):dark,false,b);
            stage.Sign(name,new Vector3(0,4.1f,-depth/2-.12f),Vector3.zero,.75f,Color.white,b);
            if(special){
                stage.Box("Marquee",new Vector3(0,3.9f,-depth/2-.8f),new Vector3(width*.76f,.72f,.38f),dark,false,b);
                for(int i=0;i<12;i++)stage.Part("Marquee bulbs",PrimitiveType.Sphere,new Vector3(-width*.34f+i*width*.062f,3.58f,-depth/2-1),Vector3.one*.13f,new Color(1,.83f,.4f),false,b);
            }
        }
        void Tree(Vector3 p){stage.Part("Trunk",PrimitiveType.Cylinder,p+Vector3.up*1.45f,new Vector3(.28f,1.45f,.28f),brick,true);stage.Part("Canopy",PrimitiveType.Sphere,p+Vector3.up*3.25f,new Vector3(3.2f,3.4f,3.2f),grass,false);}
        void Lamp(Vector3 p){stage.Part("Lamp pole",PrimitiveType.Cylinder,p+Vector3.up*2.15f,new Vector3(.16f,2.15f,.16f),dark,true);stage.Box("Lamp head",p+new Vector3(.45f,4.3f,0),new Vector3(.95f,.18f,.35f),cream,false);}
        CharacterController Controller(Transform t){var m=t.gameObject.AddComponent<CharacterController>();m.height=1.8f;m.radius=.32f;m.center=Vector3.up*.9f;m.stepOffset=.25f;m.skinWidth=.035f;return m;}
        void SpawnPlayer(){player=stage.Group("Player",new Vector3(-24,.10f,-42));player.gameObject.layer=2;motor=Controller(player);avatar=new PreviewAvatar(stage,player,new Color(.11f,.12f,.15f),"Characters/Clepto");playerRenderers=player.GetComponentsInChildren<Renderer>();}
        void SpawnVehicle(){
            var t=stage.Group("Crimson coupe",new Vector3(-24,.6f,-35));t.gameObject.layer=2;
            var body=t.gameObject.AddComponent<BoxCollider>();body.size=new Vector3(1.85f,1.1f,4.15f);body.center=new Vector3(0,.05f,0);
            vehicle=t.gameObject.AddComponent<Rigidbody>();vehicle.mass=1250;vehicle.linearDamping=.04f;vehicle.angularDamping=5;vehicle.useGravity=true;vehicle.isKinematic=false;vehicle.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;vehicle.interpolation=RigidbodyInterpolation.Interpolate;vehicle.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            // A low-friction body collider plus controlled planar velocity avoids static-friction lockup.
            carContact=new PhysicsMaterial("Arcade vehicle contact"){staticFriction=0f,dynamicFriction=0f,bounciness=0f,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};body.sharedMaterial=carContact;
            var model=Resources.Load<GameObject>("Vehicles/Coupe");
            if(model){var m=Instantiate(model,t);foreach(var c in m.GetComponentsInChildren<Collider>())c.enabled=false;}
            else{
                Color red=new Color(.42f,.045f,.065f);
                stage.Box("Body",new Vector3(0,.09f,0),new Vector3(1.84f,.67f,4.12f),red,false,t);
                stage.Box("Cabin",new Vector3(0,.61f,-.35f),new Vector3(1.52f,.67f,1.85f),dark,false,t);
                stage.Box("Roof",new Vector3(0,.98f,-.35f),new Vector3(1.50f,.10f,1.7f),red,false,t);
                wheels=new Transform[4];int i=0;
                foreach(float x in new[]{-.95f,.95f})foreach(float z in new[]{-1.35f,1.35f}){
                    var w=stage.Part("Wheel",PrimitiveType.Cylinder,new Vector3(x,-.24f,z),new Vector3(.64f,.15f,.64f),Color.black,false,t);
                    w.transform.localEulerAngles=new Vector3(0,0,90);wheels[i++]=w.transform;
                }
                foreach(float x in new[]{-.62f,.62f}){stage.Box("Headlights",new Vector3(x,.14f,2.07f),new Vector3(.46f,.20f,.05f),cream,false,t);stage.Box("Taillights",new Vector3(x,.15f,-2.07f),new Vector3(.48f,.19f,.05f),new Color(.9f,.1f,.13f),false,t);}
            }
        }
        Civilian Person(string name,Vector3[] path,Color c,string res){
            var root=stage.Group(name,path[0]);var p=new Civilian{root=root,motor=Controller(root),path=path,next=1,avatar=new PreviewAvatar(stage,root,c,res)};return p;
        }
        void SpawnCivilians(){
            for(int i=0;i<3;i++){float x=new[]{-32f,-16f,16f}[i];var p=Person("Resident "+i,new[]{new Vector3(x,.1f,-17),new Vector3(x,.1f,17),new Vector3(x,.1f,-17)},new Color(.2f+.16f*i,.35f,.50f-.12f*i),"Characters/Civilian"+(i+1));civilians.Add(p);}
            officer=Person("Patrol officer",new[]{new Vector3(-32,.1f,-50),new Vector3(-32,.1f,50)},new Color(.12f,.19f,.34f),"Characters/Officer");
        }
        void SpawnCamera(){var o=new GameObject("Preview camera");o.transform.SetParent(transform);cam=o.AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.15f;cam.farClipPlane=180;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;o.AddComponent<AudioListener>();}
        void Update(){
            float dt=Time.deltaTime;input.Poll();fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,dt),dt*2);if(driving){carLookOffset=Mathf.Clamp(carLookOffset+input.Look.x*.18f,-120f,120f);if(Mathf.Abs(input.Look.x)<.01f)carLookOffset=Mathf.MoveTowards(carLookOffset,0,dt*38f);}else yaw+=input.Look.x*.18f;pitch=Mathf.Clamp(pitch-input.Look.y*.15f,-18,58);
            if(input.Pressed(0))ToggleVehicle();
            if(input.Pressed(3))first=!first;
            if(input.Pressed(5)){night=!night;sun.intensity=night?.38f:1.6f;sun.color=night?new Color(.35f,.5f,1):new Color(1,.87f,.72f);RenderSettings.ambientLight=night?new Color(.23f,.28f,.44f):new Color(.58f,.62f,.70f);}
            if(input.Pressed(6))ResetPreview();
            if(!driving){
                var d=Quaternion.Euler(0,yaw,0)*new Vector3(input.Move.x,0,input.Move.y);
                float run=input.IsHeld(2)?5.8f:2.8f;
                if(d.sqrMagnitude>.01f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(d),dt*13);
                if(motor.isGrounded){vertical=-2;if(input.Pressed(1))vertical=5;}
                vertical+=-18*dt;motor.Move((d*run+Vector3.up*vertical)*dt);
                if(input.Pressed(4)&&Time.time>=hitTime){combo=Time.time-comboClock<.9f?(combo+1)%4:0;comboClock=Time.time;hitTime=Time.time+.42f;RegisterStrike();}
                avatar.Pose(d.magnitude*(run>3?1:.5f),dt,Time.time<hitTime,Time.time<hitTime?combo:-1,Mathf.Clamp01((Time.time-comboClock)/.42f));
            }
            foreach(var p in civilians)Walk(p,p.path[p.next],1.35f,dt);
            if(reportedAt>0&&Time.time>=reportedAt){reportedAt=-1;dispatchAt=Time.time+6;message="Dispatch received the fictional incident report.";}
            if(dispatchAt>0&&Time.time>=dispatchAt){
                Walk(officer,reportPosition,2.4f,dt,false);
                if(Vector3.Distance(officer.root.position,reportPosition)<1.4f){dispatchAt=-1;message="Officer reached the reported location; search ended.";}
            }else if(dispatchAt<0)Walk(officer,officer.path[officer.next],1.2f,dt);
        }
        void Walk(Civilian p,Vector3 target,float speed,float dt,bool cycle=true){
            var d=target-p.root.position;d.y=0;
            if(d.magnitude<.5f){if(cycle)p.next=(p.next+1)%p.path.Length;p.avatar.Pose(0,dt);return;}
            d.Normalize();p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(d),dt*6);
            Vector3 old=p.root.position;p.motor.Move((d*speed+Vector3.down*2)*dt);
            p.avatar.Pose(Vector3.Distance(old,p.root.position)>.001f?.5f:0,dt);
        }
        void RegisterStrike(){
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
                driving=false;yaw=vehicle.rotation.eulerAngles.y;player.position=exit;player.gameObject.SetActive(true);motor.enabled=true;message="On foot";
            }else if(Vector3.Distance(player.position,vehicle.position)<3.4f){
                driving=true;motor.enabled=false;player.gameObject.SetActive(false);yaw=vehicle.rotation.eulerAngles.y;carLookOffset=0;vehicle.WakeUp();message="W / UP: accelerate  |  S / DOWN: reverse  |  SPACE: brake";
            }else message="Move closer to the coupe.";
        }
        void FixedUpdate(){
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
        void ResetPreview(){driving=false;player.gameObject.SetActive(true);motor.enabled=false;player.position=new Vector3(-24,.1f,-42);motor.enabled=true;vehicle.position=new Vector3(-24,.6f,-35);vehicle.rotation=Quaternion.identity;vehicle.linearVelocity=Vector3.zero;vehicle.angularVelocity=Vector3.zero;reportedAt=dispatchAt=-1;first=false;throttleReadout=steeringReadout=carLookOffset=0;yaw=0;pitch=14;message="Preview reset.";}
        void OnGUI(){
            if(input==null)return;var safe=input.Safe;
            GUI.Box(new Rect(safe.x+12,safe.y+10,Mathf.Min(410,safe.width-24),92),"");
            var title=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=20};
            GUI.Label(new Rect(safe.x+24,safe.y+15,380,26),"TWIN BRIDGE CITY  /  DOWNTOWN",title);
            GUI.Label(new Rect(safe.x+24,safe.y+42,380,24),driving?$"{new Vector2(vehicle.linearVelocity.x,vehicle.linearVelocity.z).magnitude*3.6f:0} km/h  |  THR {throttleReadout:+0.0;-0.0;0}  |  STEER {steeringReadout:+0.0;-0.0;0}":$"ON FOOT  |  {fps:0} FPS  |  Build 001");
            GUI.Label(new Rect(safe.x+24,safe.y+66,400,24),(driving?message:Vector3.Distance(player.position,vehicle.position)<3.4f?"E / ENTER — Crimson Coupe":message));input.Draw();
        }
        void OnDestroy(){stage?.Dispose();if(carContact!=null)Destroy(carContact);}
    }
}
