using System;
using UnityEngine;

namespace TBC.Preview {
    // The six owner-supplied 041 fighters each include an unskinned 80-triangle Icosphere cage.
    // Only hide that exact helper geometry; never disable a skinned body or its rig.
    public static class FighterMesh042 {
        public static int HideHelpers(GameObject root) {
            int hidden=0;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)) {
                var filter=renderer.GetComponent<MeshFilter>();
                if(!filter||!filter.sharedMesh)continue;
                var mesh=filter.sharedMesh;
                if(!string.Equals(renderer.gameObject.name,"Icosphere",StringComparison.OrdinalIgnoreCase)&&
                   !string.Equals(mesh.name,"Icosphere",StringComparison.OrdinalIgnoreCase))continue;
                long indices=0;
                for(int i=0;i<mesh.subMeshCount;i++)indices+=mesh.GetIndexCount(i);
                if(indices!=240)continue;
                renderer.enabled=false;hidden++;
            }
            return hidden;
        }
    }
}
