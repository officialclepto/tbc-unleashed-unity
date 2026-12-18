using UnityEngine;

namespace TBC.Preview
{
    // Only the isolated, coordinate-verified owner statue can replace the recovered visual.
    public static class EdisonDetail043
    {
        public const string Slot="Harbor043/Approved/EdisonDetail/Statue";
        public static bool ValidBounds(Bounds b){
            var dim=b.size;
            return dim.y>3.06f&&dim.y<3.26f&&dim.x>1.1f&&dim.x<1.8f&&dim.z>1.1f&&dim.z<1.8f
                &&Mathf.Abs(b.min.y)<.035f&&Mathf.Abs(b.center.x)<.035f&&Mathf.Abs(b.center.z)<.035f;
        }
        public static bool Valid(GameObject prefab){
            if(!prefab)return false;
            var near=prefab.transform.Find("Near");var mid=prefab.transform.Find("Distance");
            if(!near||!mid||!prefab.GetComponent<LODGroup>())return false;
            foreach(var child in new[]{near,mid}){
                var f=child.GetComponent<MeshFilter>();var r=child.GetComponent<MeshRenderer>();
                if(!f||!f.sharedMesh||!ValidBounds(f.sharedMesh.bounds)||!r||!r.sharedMaterial
                    ||!r.sharedMaterial.mainTexture||child.localPosition.sqrMagnitude>.0001f
                    ||Quaternion.Angle(child.localRotation,Quaternion.identity)>.1f
                    ||(child.localScale-Vector3.one).sqrMagnitude>.0001f)return false;
            }
            return true;
        }
        public static bool TryPlace(PreviewStage stage,Transform site){
            var prefab=Resources.Load<GameObject>(Slot);
            if(!Valid(prefab))return false;
            var model=Object.Instantiate(prefab,site,false);
            model.transform.localPosition=Vector3.up*.04f;
            // Front faces the plaza's local -Z, including the original textured pedestal.
            var col=model.AddComponent<BoxCollider>();
            col.center=new Vector3(0,.55f,0);col.size=new Vector3(1.45f,1.1f,1.43f);
            return true;
        }
    }
}
