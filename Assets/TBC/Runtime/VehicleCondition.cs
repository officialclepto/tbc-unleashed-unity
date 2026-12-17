using UnityEngine;

namespace TBC.Preview
{
    // Lightweight arcade damage. Only substantial horizontal impact counts, not the ground.
    [DisallowMultipleComponent]
    public sealed class VehicleCondition : MonoBehaviour
    {
        public float Health{get;private set;}=100;
        public float LastImpactTime{get;private set;}=-10;
        public float SpeedFactor=>Mathf.Lerp(.52f,1,Health/100f);
        public void Repair(){Health=100;LastImpactTime=-10;}
        public void ApplyImpact(float speed,float multiplier=1f){
            if(Time.time-LastImpactTime<.42f||speed<3.2f)return;
            Health=Mathf.Max(0,Health-Mathf.Clamp((speed-3.0f)*3.4f*multiplier,2,34));
            LastImpactTime=Time.time;
        }
        void OnCollisionEnter(Collision hit){
            if(Time.time-LastImpactTime<.65f)return;
            var v=hit.relativeVelocity;float strongest=0;
            for(int i=0;i<hit.contactCount;i++){
                var n=hit.GetContact(i).normal;if(Mathf.Abs(n.y)>.65f)continue;
                strongest=Mathf.Max(strongest,Mathf.Abs(Vector3.Dot(v,n)));
            }
            ApplyImpact(strongest);
        }
    }
}
