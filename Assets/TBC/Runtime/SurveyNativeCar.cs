using UnityEngine;

namespace TBC.Preview
{
    // Unity PhysX suspension and tire contact. No direct planar velocity assignment in normal driving.
    public sealed class SurveyNativeCar
    {
        public readonly Transform Root;public readonly Rigidbody Body;public readonly BoxCollider Chassis;public readonly VehicleCondition Condition;
        readonly WheelCollider[] wheels=new WheelCollider[4];readonly Transform[] pivots=new Transform[4],rolling=new Transform[4];
        readonly PreviewStage stage;
        readonly VehicleDamageVisual damage;
        readonly CityVehicleLights lights;readonly VehicleGlass040[] windows;
        public float Fuel{get;private set;}=100;
        public void Refuel(){Fuel=100;}
        public void SetFuel(float amount){Fuel=Mathf.Clamp(amount,0,100);}
        public void Repair(){Condition.Repair();foreach(var pane in windows)pane.Restore();}
        public readonly int Variant;public readonly string Name;
        float steer;public float Slip{get;private set;}public float Throttle{get;private set;}public bool Braking{get;private set;}
        public float Speed=>new Vector2(Body.linearVelocity.x,Body.linearVelocity.z).magnitude;
        public float ForwardSpeed=>Vector3.Dot(Body.linearVelocity,Root.forward);
        public SurveyNativeCar(PreviewStage stage,Vector3 p,Quaternion rot,int variant){
            this.stage=stage;Variant=Mathf.Clamp(variant,0,3);
            Name=new[]{"CRIMSON COUPE","URBAN SUV","PICKUP","SEDAN"}[Variant];
            Root=stage.Group(Name,p+Vector3.up*.72f);Root.rotation=rot;Root.gameObject.layer=2;
            Chassis=Root.gameObject.AddComponent<BoxCollider>();Chassis.center=new Vector3(0,.20f,0);Chassis.size=new Vector3(1.79f,.88f,4.02f);
            Body=Root.gameObject.AddComponent<Rigidbody>();Body.mass=new[]{1250f,1760f,1920f,1450f}[Variant];Body.centerOfMass=new Vector3(0,-.33f,.02f);
            Body.linearDamping=.035f;Body.angularDamping=1.2f;Body.interpolation=RigidbodyInterpolation.Interpolate;Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            Condition=Root.gameObject.AddComponent<VehicleCondition>();
            var visual=stage.Group("Native car body",Vector3.zero,Root);
            var source=Resources.Load<GameObject>(Variant==0?"Vehicles/Coupe":"Vehicles/Traffic"+Variant);
            float radius=.34f;Transform[] steering=null,roll=null;
            if(source&&LegacyVehicleVisual.TryBuild(source,visual,Variant,stage,out steering,out roll,out radius,out _)){
                // Traffic variants in Build009 need a 180-degree visual correction; apply to body and axle layout,
                // but calculate physical axle locations from canonical positions below.
                if(Variant!=0)visual.localRotation=Quaternion.Euler(0,180,0);
                for(int i=0;i<4;i++){
                    if(!steering[i]||!roll[i])continue;
                    var local=Root.InverseTransformPoint(steering[i].position);
                    int slot=(local.x<0?0:2)+(local.z>0?1:0);
                    pivots[slot]=steering[i];rolling[slot]=roll[i];
                }
            }else if(source){
                var instance=Object.Instantiate(source,visual,false);
                if(Variant!=0)visual.localRotation=Quaternion.Euler(0,180,0);
                foreach(var c in instance.GetComponentsInChildren<Collider>(true))c.enabled=false;
            }else{
                var color=new[]{new Color(.58f,.045f,.075f),new Color(.16f,.27f,.38f),new Color(.34f,.36f,.38f),new Color(.19f,.20f,.23f)}[Variant];
                stage.Box("Sills",new Vector3(0,.03f,0),new Vector3(1.82f,.49f,4.04f),color,false,visual);
                stage.Part("Sculpted body",PrimitiveType.Sphere,new Vector3(0,.28f,0),new Vector3(1.84f,.72f,4.05f),color,false,visual);
                stage.Part("Cabin glazing",PrimitiveType.Sphere,new Vector3(0,.72f,-.24f),new Vector3(1.44f,.73f,2.20f),new Color(.10f,.20f,.27f),false,visual);
                for(int i=0;i<4;i++){
                    float x=i<2?-.8f:.8f,z=i%2==1?1.28f:-1.28f;
                    pivots[i]=stage.Group("Steer pivot",new Vector3(x,-.17f,z),visual);rolling[i]=stage.Group("Wheel visual",Vector3.zero,pivots[i]);
                    stage.Part("Tire",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.68f,.14f,.68f),new Color(.04f,.045f,.05f),false,rolling[i]).transform.localRotation=Quaternion.Euler(0,0,90);
                    stage.Part("Alloy",PrimitiveType.Cylinder,Vector3.right*Mathf.Sign(x)*.15f,new Vector3(.43f,.035f,.43f),new Color(.66f,.68f,.70f),false,rolling[i]).transform.localRotation=Quaternion.Euler(0,0,90);
                }
            }
            for(int i=0;i<4;i++){
                float x=i<2?-.79f:.79f,z=i%2==1?1.30f:-1.30f;
                var pWheel=stage.Group("PhysX wheel "+i,new Vector3(x,-.02f,z),Root);
                pWheel.gameObject.layer=2;var w=pWheel.gameObject.AddComponent<WheelCollider>();w.radius=radius;w.mass=30;w.suspensionDistance=.26f;w.wheelDampingRate=1.2f;w.forceAppPointDistance=.15f;
                var spring=w.suspensionSpring;spring.spring=Body.mass*24;spring.damper=Body.mass*3.2f;spring.targetPosition=.5f;w.suspensionSpring=spring;
                var ff=w.forwardFriction;ff.stiffness=1.25f;w.forwardFriction=ff;
                var sf=w.sidewaysFriction;sf.stiffness=1.55f;w.sidewaysFriction=sf;
                wheels[i]=w;
            }
            wheels[0].ConfigureVehicleSubsteps(5,9,5);
            damage=new VehicleDamageVisual(stage,Root);lights=new CityVehicleLights(stage,Root);windows=VehicleGlass040.Build(stage,Root,visual);
        }
        float slide;
        public void Tick(Vector2 input,bool occupied,bool brake,bool wet,float dt,bool handbrake=false){
            float speed=Speed;float forward=ForwardSpeed;
            slide=Mathf.MoveTowards(slide,occupied&&handbrake&&speed>4?1:0,dt*(handbrake?7:3));
            if(occupied&&Mathf.Abs(input.y)>.05f)Fuel=Mathf.Max(0,Fuel-dt*(.10f+.018f*speed)*Mathf.Abs(input.y));
            Throttle=occupied&&Fuel>.01f?input.y:0;
            Braking=!occupied||brake||(Mathf.Abs(forward)>1.0f&&Throttle*forward<-.1f);
            float maxSpeed=new[]{29f,24f,23f,26f}[Variant]*Condition.SpeedFactor;
            float targetSteer=occupied?input.x*Mathf.Lerp(33,11,Mathf.InverseLerp(4,28,speed)):0;
            steer=Mathf.MoveTowards(steer,targetSteer,dt*120);
            float motor=Braking||speed>maxSpeed&&Mathf.Sign(Throttle)==Mathf.Sign(forward)?0:Throttle*new[]{850f,1100f,1150f,930f}[Variant]*Condition.SpeedFactor;
            if(Throttle<0)motor*=.55f;
            if(forward< -9f&&Throttle<0)motor=0;
            float slip=0;for(int i=0;i<4;i++){
                var w=wheels[i];w.steerAngle=i%2==1?steer:0;
                bool powered=Variant==1||Variant==2||i%2==0;
                w.motorTorque=powered?motor/(Variant==1||Variant==2?4:2):0;
                bool rear=i%2==0;
                if(rear)w.motorTorque*=1-slide;
                w.brakeTorque=Braking?2100:rear&&slide>.01f?1450*slide:Mathf.Abs(Throttle)<.05f?60:0;
                var friction=w.sidewaysFriction;friction.stiffness=(wet?1.05f:1.55f)*(rear?1-slide*.66f:1);w.sidewaysFriction=friction;
                var forwardFriction=w.forwardFriction;forwardFriction.stiffness=wet?.92f:1.25f;w.forwardFriction=forwardFriction;
                if(w.GetGroundHit(out var ground))slip=Mathf.Max(slip,Mathf.Abs(ground.sidewaysSlip));
            }
            Slip=Mathf.MoveTowards(Slip,Mathf.Clamp01(slip),dt*4);
            if(speed>2)Body.AddForce(-Root.up*speed*speed*.9f,ForceMode.Force);
        }
        public void VisualTick(bool night,bool quality){
            for(int i=0;i<4;i++){
                if(!pivots[i]||!rolling[i])continue;
                wheels[i].GetWorldPose(out var p,out var r);pivots[i].position=p;rolling[i].rotation=r;
            }
            damage.Tick(Condition.Health,Time.time,Condition);lights.Tick(night,true,Braking||slide>.1f,quality);
        }
        public void Reset(Vector3 p,Quaternion rot){
            Body.position=p+Vector3.up*.75f;Body.rotation=rot;Body.linearVelocity=Vector3.zero;Body.angularVelocity=Vector3.zero;Condition.Repair();steer=slide=0;Refuel();foreach(var pane in windows)pane.Restore();
            foreach(var w in wheels){w.motorTorque=0;w.brakeTorque=2000;}
        }
        public void Dispose(){lights.Dispose();}
    }
}

