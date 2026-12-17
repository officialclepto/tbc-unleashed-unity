using UnityEngine;
namespace TBC.Preview {
    // Friendly, optional cast members: no combat targeting or real-person enemy roles.
    public sealed class CityContacts040 {
        sealed class Contact {public string name;public Transform root;public PreviewAvatar avatar;public Vector3 anchor;public float phase;public int job;}
        readonly Contact[] actors=new Contact[3];
        readonly SurveyRoadNetwork roads;
        public CityContacts040(PreviewStage stage,SurveyRoadNetwork roads,SurveyLocations locations){
            this.roads=roads;string[] keys={"TP","BigBudBilly","MrNobodyPerfect"},names={"T.P.","Big Bud Billy","Mr. Nobody Perfect"};
            int[] sites={0,12,4};int[] jobs={5,6,7};
            for(int i=0;i<actors.Length;i++){
                string path="Cast040/"+keys[i];if(!Resources.Load<GameObject>(path))continue;
                var place=locations.Places[sites[i]];if(!place.HasLot)continue;
                var p=place.Marker;bool found=false;
                for(int j=0;j<12;j++){
                    float angle=j*Mathf.PI/6;var test=p+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*3.6f;
                    if(roads.InWater(test)||roads.Clearance(test)<.6f||Physics.CheckCapsule(test+Vector3.up*.40f,test+Vector3.up*1.5f,.32f,~0,QueryTriggerInteraction.Ignore))continue;
                    p=test;found=true;break;
                }
                if(!found)continue;
                var root=stage.Group(names[i]+" — friendly contact",p+Vector3.up*.10f);root.gameObject.layer=2;
                var avatar=new PreviewAvatar(stage,root,Color.gray,path);foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
                var label=stage.Sign(names[i],Vector3.up*2.05f,new Vector3(0,0,0),.6f,new Color(.33f,.93f,.78f),root);label.transform.localScale=Vector3.one*2;
                actors[i]=new Contact{name=names[i],root=root,avatar=avatar,anchor=p,job=jobs[i],phase=i*1.35f};root.gameObject.SetActive(false);
            }
        }
        public void Tick(Vector3 focus,Transform player,float dt,bool available){
            foreach(var a in actors){
                if(a==null)continue;
                bool near=available&&(a.anchor-focus).sqrMagnitude<90*90;
                if(a.root.gameObject.activeSelf!=near)a.root.gameObject.SetActive(near);if(!near)continue;
                var d=player.position-a.root.position;d.y=0;
                if(d.sqrMagnitude<12*12&&d.sqrMagnitude>.03f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(d),dt*7);
                // Safe idle and look-at. Imported walk/run clips are installed for subsequent missions.
                a.avatar.Pose(0,dt);
            }
        }
        public int Interact(Vector3 player,out string person){
            foreach(var a in actors)if(a!=null&&a.root.gameObject.activeSelf&&Vector3.Distance(player,a.root.position)<3.2f){person=a.name;return a.job;}
            person=null;return -1;
        }
        public void LatePose(){foreach(var a in actors)if(a!=null&&a.root.gameObject.activeSelf)a.avatar.LatePose();}
    }
}
