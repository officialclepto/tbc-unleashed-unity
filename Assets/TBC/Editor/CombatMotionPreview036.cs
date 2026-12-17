using UnityEditor;
using UnityEngine;
namespace TBC.Preview.Editor
{
    internal static class CombatMotionPreview036
    {
        [MenuItem("TBC Tools/Assets/Toggle experimental imported combat animation clips")]
        static void Toggle(){
            bool on=PlayerPrefs.GetInt("TBC.Combat.ClipPreview036",0)==0;
            PlayerPrefs.SetInt("TBC.Combat.ClipPreview036",on?1:0);PlayerPrefs.Save();
            Debug.Log("Imported armed animation preview "+(on?"ON - retargeting still requires QA":"OFF - stable locomotion and grip overlay"));
        }
    }
}
