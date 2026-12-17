using UnityEngine;
namespace TBC.Preview {
    public sealed partial class SurveyCityPreview {
        // High chase is always the first driving view. No opaque imported cabin is
        // mistaken for a usable cockpit: the forward view sits above the hood.
        int carView0411;
        bool carCameraSnap0411;
        string CarViewLabel0411=>carView0411==0?"HIGH CHASE":carView0411==1?"CLOSE CHASE":"HOOD VIEW";
        void ResetCarView0411(){carView0411=0;carCameraSnap0411=true;first=false;pitch=12;orbit=0;lookVelocity=Vector3.zero;}
        void CycleCarView0411(){carView0411=(carView0411+1)%3;carCameraSnap0411=true;first=carView0411==2;pitch=12;orbit=0;lookVelocity=Vector3.zero;message=CarViewLabel0411;}
        void DriveCamera0411(){
            float dt=Time.deltaTime;
            yaw=Mathf.LerpAngle(yaw,car.Root.eulerAngles.y,1-Mathf.Exp(-dt*7));
            float speed=Mathf.Clamp01(car.Speed/28);
            bool hood=carView0411==2,high=carView0411==0;
            Vector3 forward=Quaternion.Euler(0,yaw+orbit,0)*Vector3.forward;
            Vector3 origin=car.Root.position+Vector3.up*.85f;
            Vector3 desired,lookAt;
            if(hood){
                desired=car.Root.TransformPoint(new Vector3(0,.97f,1.31f));
                lookAt=desired+forward*20+Vector3.down*Mathf.Clamp((pitch-12)*.16f,-3,6);
            }else{
                float height=(high?4.0f:2.55f)+Mathf.Clamp((pitch-12)*.044f,-.5f,1.5f);
                float distance=(high?8.4f:5.5f)+speed*(high?1.5f:1);
                desired=origin-forward*distance+Vector3.up*height;
                lookAt=origin+forward*(high?2.0f:1.4f);
                Vector3 offset=desired-origin;float length=offset.magnitude;
                if(Physics.SphereCast(origin,.22f,offset/length,out var obstacle,length,~(1<<2),QueryTriggerInteraction.Ignore))
                    desired=origin+offset/length*Mathf.Max(.35f,obstacle.distance-.20f);
            }
            bool snap=hood||carCameraSnap0411||Vector3.Distance(cam.transform.position,desired)>15;
            if(snap)lookVelocity=Vector3.zero;
            cam.transform.position=snap?desired:Vector3.SmoothDamp(cam.transform.position,desired,ref lookVelocity,.085f);
            carCameraSnap0411=false;
            float roll=hood?0:Mathf.Clamp(-Vector3.Dot(car.Body.linearVelocity,car.Root.right)*.28f,-2.5f,2.5f);
            var orientation=Quaternion.LookRotation(lookAt-cam.transform.position,Vector3.up);
            cam.transform.rotation=orientation*Quaternion.Euler(Mathf.Sin(Time.unscaledTime*29)*impactShake*1.8f,0,roll);
            cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,(hood?76:high?68:64)+speed*8,1-Mathf.Exp(-dt*9));
        }
    }
}
