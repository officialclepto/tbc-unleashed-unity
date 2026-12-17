using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        const string RangeKey="TBC.Volt.PersonalBest";
        Transform practiceRoom,bullseye;
        int totalShots,targets,rangePoints,rangeBest,streak;
        float drillStart,raisedAt;
        bool rangeActive,rangeDone;
        readonly Vector3[] gallery={
            new Vector3(0,1.48f,9),new Vector3(3,1.8f,13),new Vector3(-4,1.2f,14),
            new Vector3(-1,2.4f,17),new Vector3(4,1.4f,12),new Vector3(-2,1.8f,10)
        };
        void CreateRoom(){
            // Isolated practice interior above the streamed district. The backstop and side walls are solid.
            practiceRoom=stage.Group("VOLT   /   Challenge room",Flat(spawn)+Vector3.up*135);
            var wall=new Color(.15f,.19f,.24f);var gold=new Color(1,.50f,.08f);
            void Box(Vector3 p,Vector3 size,Color c,bool solid=false){
                stage.Box("Range",p,size,c,solid,practiceRoom);
            }
            Box(new Vector3(0,-.2f,6),new Vector3(18,.40f,29),new Color(.32f,.36f,.4f),true);
            Box(new Vector3(0,5.6f,6),new Vector3(18,.35f,29),wall,true);
            Box(new Vector3(0,2.75f,20),new Vector3(18,5.5f,.4f),wall,true);
            Box(new Vector3(0,2.75f,-7),new Vector3(18,5.5f,.4f),wall,true);
            Box(new Vector3(0,.42f,4),new Vector3(18,.84f,.56f),wall,true);
            Box(new Vector3(0,.8f,3.7f),new Vector3(18,.06f,.03f),gold);
            for(int side=-1;side<=1;side+=2){
                Box(new Vector3(side*8.6f,2.7f,6),new Vector3(.48f,5.5f,29),wall,true);
                for(int j=0;j<6;j++){
                    Box(new Vector3(side*8.21f,2.7f,j*4-3),new Vector3(.23f,5.4f,.27f),new Color(.06f,.09f,.14f));
                    Box(new Vector3(side*8.07f,2.7f,j*4-3),new Vector3(.025f,1.8f,.14f),gold);
                }
            }
            for(int i=-4;i<=4;i++){
                Box(new Vector3(i*1.9f,.012f,12),new Vector3(.036f,.015f,15),gold);
                Box(new Vector3(i*1.9f,2.7f,19.77f),new Vector3(.043f,5.4f,.03f),new Color(.05f,.08f,.105f));
            }
            for(int i=0;i<3;i++){
                Box(new Vector3(0,5.3f,1+i*7),new Vector3(12,.08f,.18f),new Color(.78f,.96f,1));
                var lamp=stage.Group("Bay light",new Vector3(0,4.9f,1+i*7),practiceRoom).gameObject.AddComponent<Light>();
                lamp.type=LightType.Point;lamp.range=10;lamp.intensity=4;lamp.color=new Color(.83f,.93f,1);lamp.shadows=LightShadows.None;
            }
            bullseye=stage.Group("Electronic target",Vector3.zero,practiceRoom);
            for(int i=0;i<5;i++){
                float d=1.68f-i*.32f;
                var ring=stage.Part("Scoring ring",PrimitiveType.Cylinder,new Vector3(0,0,-.022f*i),
                    new Vector3(d,.016f,d),i==4?gold:i%2==0?Color.white:wall,i==0,bullseye);
                ring.transform.localRotation=Quaternion.Euler(90,0,0);
            }
        }
        void BeginRange(){
            if(!practiceRoom)CreateRoom();
            practiceRoom.gameObject.SetActive(true);rangeActive=true;rangeDone=false;
            gear.Practice(true);totalShots=targets=rangePoints=streak=0;
            rangeBest=PlayerPrefs.GetInt(RangeKey,0);drillStart=-1;raisedAt=Time.time;
            ExitAt(practiceRoom.position+Vector3.up*.08f,0);Equip(1);pitch=0;first=true;
            bullseye.localPosition=gallery[0];bullseye.gameObject.SetActive(true);
            Physics.SyncTransforms();message="Shoot to start the 45 second clock. Center hits score double.";
        }
        void LeaveRange(){
            rangeActive=rangeDone=false;practiceRoom.gameObject.SetActive(false);gear.Practice(false);lastSafe=spawn;
        }
        void Restart(){
            if(people.Wanted>0){message="Break contact with the patrol first.";return;}
            if(gym041)StartSession(6);else if(race041)StartSession(9);else if(signalActive)StartSession(8);else if(rangeActive)StartSession(7);else if(Racing)StartSession(5);else ResetToHome();}
        void TickRange(){
            if(rangeDone)return;
            if(Time.time-drillStart>=45&&drillStart>=0){
                rangeDone=true;bullseye.gameObject.SetActive(false);gear.Holster();
                if(rangePoints>rangeBest){rangeBest=rangePoints;PlayerPrefs.SetInt(RangeKey,rangeBest);PlayerPrefs.Save();}
                audio.Reward();return;
            }
            var position=gallery[targets%gallery.Length];
            if(targets>=3)position.x+=Mathf.Sin((Time.time-raisedAt)*Mathf.Min(4,1.5f+targets*.07f))*1.65f;
            bullseye.localPosition=position;
        }
        void ScoreRange(RaycastHit hit){
            if(drillStart<0)drillStart=Time.time;
            totalShots++;
            if(!hit.collider||!hit.collider.transform.IsChildOf(bullseye)){streak=0;return;}
            Vector3 local=bullseye.InverseTransformPoint(hit.point);
            bool center=local.x*local.x+local.y*local.y<.28f*.28f;
            streak++;targets++;rangePoints+=(center?200:100)+Mathf.Min(5,streak-1)*10;
            hitUntil=Time.time+.17f;downHit=center;audio.Contact();
            raisedAt=Time.time;bullseye.localPosition=gallery[targets%gallery.Length];
        }
    }
}
