using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
namespace TBC.Preview.Editor
{
    public static class SurveyAssetAudit
    {
        [MenuItem("TBC Tools/Legacy Models/7 - Audit reused asset slots")]
        public static void Audit(){
            string[] modelSlots={"Characters/Clepto","Characters/Civilian1","Characters/Civilian2","Characters/Civilian3","Characters/Officer","Vehicles/Coupe","Vehicles/Traffic1","Vehicles/Traffic2","Vehicles/Traffic3","Vehicles/Helicopter","Landmarks/PoplarHouse","Landmarks/DoubleTree","Landmarks/EdisonDepot","Landmarks/BlueWaterBridge","Landmarks/Sperry","Landmarks/McMorran","Landmarks/EdisonStatue","Landmarks/Lighthouse","Gear/Sidearm","Gear/Carbine"};
            var present=new List<string>();var absent=new List<string>();
            foreach(var slot in modelSlots){if(Resources.Load<GameObject>(slot))present.Add(slot);else absent.Add(slot);}
            string msg="Installed model slots ("+present.Count+"):\n"+string.Join("\n",present)+"\n\nUnfilled optional slots ("+absent.Count+"):\n"+string.Join("\n",absent)+"\n\nOriginal branding: "+(Resources.Load<Texture2D>("Branding/Logo")?"installed":"import branding ZIP");
            Debug.Log(msg);EditorUtility.DisplayDialog("Unleashed asset audit",msg,"OK");
        }
    }
}
