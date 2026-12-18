using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview {
    // Lightweight, deterministic rig overlay. It restores its own previous joint offsets
    // before the next frame's locomotion pose. No physics bodies per pedestrian.
    public sealed class BodyMotion040 {
        readonly Transform root, leftThigh,rightThigh,leftShin,rightShin,leftArm,rightArm,leftFore,rightFore,leftHand,rightHand,spine,head;
        readonly Dictionary<Transform,Quaternion> previous=new Dictionary<Transform,Quaternion>(), applied=new Dictionary<Transform,Quaternion>();
        public BodyMotion040(Transform visual,Transform root) {
            this.root=root;var bones=visual.GetComponentsInChildren<Transform>(true);
            var animator=visual.GetComponentInChildren<Animator>();
            Transform Bone(HumanBodyBones id,params string[] names){
                if(animator&&animator.isHuman&&animator.avatar&&animator.avatar.isValid){
                    var joint=animator.GetBoneTransform(id);if(joint)return joint;
                }
                return RigWalkFallback.Find(bones,names);
            }
            leftThigh=Bone(HumanBodyBones.LeftUpperLeg,"leftupleg","leftthigh");rightThigh=Bone(HumanBodyBones.RightUpperLeg,"rightupleg","rightthigh");
            leftShin=Bone(HumanBodyBones.LeftLowerLeg,"leftleg","leftshin");rightShin=Bone(HumanBodyBones.RightLowerLeg,"rightleg","rightshin");
            leftArm=Bone(HumanBodyBones.LeftUpperArm,"leftarm","leftupperarm");rightArm=Bone(HumanBodyBones.RightUpperArm,"rightarm","rightupperarm");
            leftFore=Bone(HumanBodyBones.LeftLowerArm,"leftforearm","leftlowerarm");rightFore=Bone(HumanBodyBones.RightLowerArm,"rightforearm","rightlowerarm");
            leftHand=Bone(HumanBodyBones.LeftHand,"lefthand","handl");rightHand=Bone(HumanBodyBones.RightHand,"righthand","handr");
            spine=Bone(HumanBodyBones.Chest,"spine2","chest","spine");head=Bone(HumanBodyBones.Head,"head");
        }
        public void Restore(){
            foreach(var pair in applied)if(pair.Key&&Quaternion.Angle(pair.Key.localRotation,pair.Value)<.05f)pair.Key.localRotation=previous[pair.Key];
            previous.Clear();applied.Clear();
        }
        void Bend(Transform t,Vector3 axis,float angle){
            if(!t)return;if(!previous.ContainsKey(t))previous[t]=t.localRotation;
            t.rotation=Quaternion.AngleAxis(angle,axis)*t.rotation;applied[t]=t.localRotation;
        }
        // Aim each actual bone segment, independently of the FBX's local bone axes.
        void Point(Transform joint,Transform end,Transform frame,Vector3 direction){
            if(!joint||!end)return;
            Vector3 current=end.position-joint.position;
            if(current.sqrMagnitude<.00001f)return;
            if(!previous.ContainsKey(joint))previous[joint]=joint.localRotation;
            joint.rotation=Quaternion.FromToRotation(current,frame.TransformDirection(direction))*joint.rotation;
            applied[joint]=joint.localRotation;
        }
        public void Air(Transform frame,bool free,float steer,float flutter){
            // Spread-eagle freefall; raised arms grab the risers under canopy.
            Point(leftArm,leftFore,frame,free?new Vector3(-.92f,-.21f,.08f+flutter):new Vector3(-.62f,.78f,.08f));
            Point(rightArm,rightFore,frame,free?new Vector3(.92f,-.21f,.08f-flutter):new Vector3(.62f,.78f,.08f));
            if(leftHand)Point(leftFore,leftHand,frame,free?new Vector3(-.44f,.18f,.88f):new Vector3(-.12f,.94f,.28f));else Bend(leftFore,frame.right,free?-35-8*steer:-36);
            if(rightHand)Point(rightFore,rightHand,frame,free?new Vector3(.44f,.18f,.88f):new Vector3(.12f,.94f,.28f));else Bend(rightFore,frame.right,free?-35+8*steer:-36);
            Point(leftThigh,leftShin,frame,new Vector3(free?-.24f:-.13f,-1,free?-.14f:.30f+flutter));
            Point(rightThigh,rightShin,frame,new Vector3(free?.24f:.13f,-1,free?-.14f:.30f-flutter));
            Bend(leftShin,frame.right,free?34+steer*10:34);Bend(rightShin,frame.right,free?34-steer*10:34);
            Bend(spine,frame.right,free?-9:4);Bend(head,frame.right,free?-24:-5);
        }
        public void Landing042(float w){
            Bend(leftThigh,root.right,-27*w);Bend(rightThigh,root.right,-27*w);
            Bend(leftShin,root.right,54*w);Bend(rightShin,root.right,54*w);
            Bend(leftArm,root.forward,-24*w);Bend(rightArm,root.forward,24*w);
            Bend(spine,root.right,14*w);
        }
        public void Crouch045(float w){
            Bend(leftThigh,root.right,-22*w);Bend(rightThigh,root.right,-22*w);
            Bend(leftShin,root.right,40*w);Bend(rightShin,root.right,40*w);
            Bend(spine,root.right,20*w);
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
