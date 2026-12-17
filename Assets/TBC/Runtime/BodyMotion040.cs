using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview {
    // Lightweight, deterministic rig overlay. It restores its own previous joint offsets
    // before the next frame's locomotion pose. No physics bodies per pedestrian.
    public sealed class BodyMotion040 {
        readonly Transform root, leftThigh,rightThigh,leftShin,rightShin,leftArm,rightArm,leftFore,rightFore,spine,head;
        readonly Dictionary<Transform,Quaternion> previous=new Dictionary<Transform,Quaternion>(), applied=new Dictionary<Transform,Quaternion>();
        public BodyMotion040(Transform visual,Transform root) {
            this.root=root;var bones=visual.GetComponentsInChildren<Transform>(true);
            leftThigh=RigWalkFallback.Find(bones,"leftupleg","leftthigh");rightThigh=RigWalkFallback.Find(bones,"rightupleg","rightthigh");
            leftShin=RigWalkFallback.Find(bones,"leftleg","leftshin");rightShin=RigWalkFallback.Find(bones,"rightleg","rightshin");
            leftArm=RigWalkFallback.Find(bones,"leftarm","leftupperarm");rightArm=RigWalkFallback.Find(bones,"rightarm","rightupperarm");
            leftFore=RigWalkFallback.Find(bones,"leftforearm","leftlowerarm");rightFore=RigWalkFallback.Find(bones,"rightforearm","rightlowerarm");
            spine=RigWalkFallback.Find(bones,"spine2","chest","spine");head=RigWalkFallback.Find(bones,"head");
        }
        public void Restore(){
            foreach(var pair in applied)if(pair.Key&&Quaternion.Angle(pair.Key.localRotation,pair.Value)<.05f)pair.Key.localRotation=previous[pair.Key];
            previous.Clear();applied.Clear();
        }
        void Bend(Transform t,Vector3 axis,float angle){
            if(!t)return;if(!previous.ContainsKey(t))previous[t]=t.localRotation;
            t.rotation=Quaternion.AngleAxis(angle,axis)*t.rotation;applied[t]=t.localRotation;
        }
        public void Apply(float down,float hurt,float kick,float restraint,bool officer){
            if(down>0){
                float settle=Mathf.SmoothStep(0,1,down);
                Bend(leftThigh,root.right,-21*settle);Bend(rightThigh,root.right,-43*settle);
                Bend(leftShin,root.right,35*settle);Bend(rightShin,root.right,71*settle);
                Bend(leftArm,root.forward,-32*settle);Bend(rightArm,root.forward,51*settle);
                Bend(leftFore,root.right,-46*settle);Bend(rightFore,root.right,-32*settle);
                Bend(spine,root.right,12*settle);Bend(head,root.up,18*settle);return;
            }
            if(restraint>0){
                float w=Mathf.SmoothStep(0,1,restraint);
                Bend(leftThigh,root.right,-(officer?33:65)*w);Bend(rightThigh,root.right,-(officer?22:77)*w);
                Bend(leftShin,root.right,65*w);Bend(rightShin,root.right,78*w);
                Bend(spine,root.right,(officer?32:47)*w);
                Bend(leftArm,root.right,(officer?-49:31)*w);Bend(rightArm,root.right,(officer?-51:42)*w);
                Bend(leftFore,root.right,-57*w);Bend(rightFore,root.right,-68*w);return;
            }
            if(kick>0){
                Bend(rightThigh,root.right,-85*kick);Bend(rightShin,root.right,34*kick);
                Bend(spine,root.right,-13*kick);Bend(leftArm,root.right,-17*kick);
            }
            if(hurt>0){Bend(spine,root.right,-17*hurt);Bend(head,root.right,-10*hurt);}
        }
    }
}
