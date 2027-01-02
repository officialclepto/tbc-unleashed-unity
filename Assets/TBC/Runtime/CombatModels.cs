using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyGear
    {
        readonly Transform[] localMuzzles=new Transform[PortArsenal.Catalog.Length];
        bool InstallLocalModel(PreviewStage stage,Transform rig,int id)
        {
            var prefab=Resources.Load<GameObject>("Combat035/Prefabs/Slot"+id);
            if(!prefab||!prefab.transform.Find("Calibrated036"))return false;
            var obj=Object.Instantiate(prefab,rig,false);
            foreach(var c in obj.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            localMuzzles[id]=obj.transform.Find("Muzzle");
            PackWeapons++;rig.gameObject.SetActive(false);return true;
        }
    }
}
