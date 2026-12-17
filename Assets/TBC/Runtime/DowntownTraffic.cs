using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Small, deterministic traffic loop. Cars stay in one lane and yield to obstructions.
    // This is intentionally not citywide navigation, intersection control, or a traffic simulation.
    public sealed class DowntownTraffic
    {
        readonly List<Vector3> path=new List<Vector3>();
        readonly List<Car> cars=new List<Car>();
        readonly RaycastHit[] hits=new RaycastHit[20];
        readonly Collider[] overlaps=new Collider[24];
        class Car {public Rigidbody body; public int target; public float speed; public float cruise; public Transform[] rolling;public float radius,spin;}
        public DowntownTraffic(){
            var corners=new[]{new Vector3(-21.5f,.55f,21.5f),new Vector3(21.5f,.55f,21.5f),new Vector3(21.5f,.55f,-21.5f),new Vector3(-21.5f,.55f,-21.5f)};
            for(int i=0;i<4;i++){
                Vector3 before=(corners[(i+3)%4]-corners[i]).normalized,after=(corners[(i+1)%4]-corners[i]).normalized;
                var start=corners[i]+before*4.2f;var end=corners[i]+after*4.2f;
                for(int j=0;j<=5;j++){float t=j/5f;path.Add((1-t)*(1-t)*start+2*(1-t)*t*corners[i]+t*t*end);}
            }
        }
        public Vector3 StartingPoint(int i)=>path[i*6+5];
        public Quaternion StartingRotation(int i)=>Quaternion.LookRotation(path[((i*6+5)+1)%path.Count]-StartingPoint(i));
        public void Register(Rigidbody body,int i,Transform[] rolling=null,float radius=.34f){
            cars.Add(new Car{body=body,target=(i*6+6)%path.Count,cruise=4.8f+i*.55f,rolling=rolling,radius=radius});
        }
        public void Tick(float dt){
            foreach(var car in cars){
                if(!car.body)continue;
                Vector3 p=car.body.position,delta=path[car.target]-p;delta.y=0;
                if(delta.magnitude<.32f){car.target=(car.target+1)%path.Count;delta=path[car.target]-p;delta.y=0;}
                if(delta.sqrMagnitude<.001f)continue;
                var direction=delta.normalized;var rotation=Quaternion.RotateTowards(car.body.rotation,Quaternion.LookRotation(direction),dt*145);
                float look=Mathf.Max(1.2f,car.speed*1.0f);
                bool blocked=false;
                int n=Physics.BoxCastNonAlloc(p,new Vector3(.84f,.34f,1.90f),direction,hits,rotation,look,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<n;i++)if(hits[i].collider&&hits[i].collider.attachedRigidbody!=car.body){blocked=true;break;}
                // Detect already-overlapping vehicles/characters as well as approach hits.
                int m=Physics.OverlapBoxNonAlloc(p+direction*.8f,new Vector3(.85f,.34f,1.95f),overlaps,rotation,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<m;i++)if(overlaps[i]&&overlaps[i].attachedRigidbody!=car.body){blocked=true;break;}
                float desired=blocked?0:Mathf.Min(car.cruise,delta.magnitude/dt);
                car.speed=Mathf.MoveTowards(car.speed,desired,dt*(blocked?12:3));
                if(blocked)continue; // No pushing through the player or a parked vehicle.
                car.body.MoveRotation(rotation);
                float travel=Mathf.Min(delta.magnitude,car.speed*dt);
                car.body.MovePosition(p+direction*travel);
                // Imported traffic visuals are reversed relative to their original asset axis.
                car.spin=(car.spin-travel*Mathf.Rad2Deg/Mathf.Max(.1f,car.radius))%360;
                if(car.rolling!=null)foreach(var wheel in car.rolling)if(wheel)wheel.localRotation=Quaternion.Euler(car.spin,0,0);
            }
        }
    }
}
