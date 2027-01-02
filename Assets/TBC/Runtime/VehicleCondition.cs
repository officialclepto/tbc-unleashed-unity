using UnityEngine;

namespace TBC.Preview
{
    // Lightweight arcade damage. Only substantial horizontal impact counts, not the ground.
    [DisallowMultipleComponent]
    public sealed class VehicleCondition : MonoBehaviour
    {
        public float Health{get;private set;}=100;
        public float LastImpactTime{get;private set;}=-10;
        public float SpeedFactor=>Mathf.Lerp(.18f,1,Health/100f);
        public float LastDamage{get;private set;}
        public readonly float[] Zones=new float[4]; // front, rear, left, right
        public int LastZone{get;private set;}=-1;
        public string ImpactZone=>LastZone<0?"BODY":new[]{"FRONT","REAR","LEFT","RIGHT"}[LastZone];
        public void Repair(){Health=100;LastImpactTime=-10;LastDamage=0;LastZone=-1;System.Array.Clear(Zones,0,Zones.Length);}
        public void ApplyImpact(float speed,float multiplier=1f){
            if(Time.time-LastImpactTime<.42f||speed<3.2f)return;
            float before=Health;Health=Mathf.Max(0,Health-Mathf.Clamp((speed-3.0f)*3.4f*multiplier,2,34));
            LastDamage=before-Health;
            LastImpactTime=Time.time;
        }
        void OnCollisionEnter(Collision hit){
            if(Time.time-LastImpactTime<.65f)return;
            var v=hit.relativeVelocity;float strongest=0;Vector3 contact=Vector3.zero;
            for(int i=0;i<hit.contactCount;i++){
                var n=hit.GetContact(i).normal;if(Mathf.Abs(n.y)>.65f)continue;
                float force=Mathf.Abs(Vector3.Dot(v,n));if(force>strongest){strongest=force;contact=transform.InverseTransformPoint(hit.GetContact(i).point);}
            }
            float before=Health;ApplyImpact(strongest);
            if(Health<before){
                LastZone=Mathf.Abs(contact.z/2f)>Mathf.Abs(contact.x/.9f)?(contact.z>=0?0:1):(contact.x<0?2:3);
                Zones[LastZone]=Mathf.Clamp(Zones[LastZone]+LastDamage*2.5f,0,100);
            }
        }
    }
}
