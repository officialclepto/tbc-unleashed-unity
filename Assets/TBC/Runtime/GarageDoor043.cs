using UnityEngine;
namespace TBC.Preview {
    public sealed class GarageDoor043 : MonoBehaviour {
        Transform door;Collider doorCollider;float fraction;bool repaired;
        public void Setup(Transform panel){door=panel;doorCollider=panel.GetComponent<Collider>();}
        public bool Tick(Vector3 car,float speed,bool occupied){
            if(!door)return false;
            var p=transform.InverseTransformPoint(car);bool approach=Mathf.Abs(p.x)<4&&p.z>-12&&p.z<5;
            fraction=Mathf.MoveTowards(fraction,approach?1:0,Time.deltaTime*.85f);
            door.localPosition=new Vector3(0,1.32f+fraction*2.65f,-3.25f);
            if(doorCollider)doorCollider.enabled=fraction<.93f;
            bool parked=occupied&&Mathf.Abs(p.x)<1.45f&&Mathf.Abs(p.z)<1.25f&&speed<.8f;
            if(!approach)repaired=false;
            if(parked&&!repaired){repaired=true;return true;}return false;
        }
    }
}
