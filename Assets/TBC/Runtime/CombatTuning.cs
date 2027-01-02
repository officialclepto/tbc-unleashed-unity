using System;
using UnityEngine;

namespace TBC.Preview
{
    // A JSON-backed game balance table. Units are game-world metres and seconds;
    // no real-world weapon performance values are intended.
    [Serializable] public sealed class CombatTuning
    {
        [Serializable] public sealed class Entry
        {
            public int slot, magazine, reserve, damage, rpm;
            public float reload, spread, range, farDamage, headMultiplier, aimTime, aimFov, recoil, movePenalty, sprintDelay;
        }
        public Entry[] weapons;
        static bool loaded;
        public static void Load()
        {
            if(loaded)return;
            loaded=true;
            TextAsset source=Resources.Load<TextAsset>("Combat035/WeaponBalance");
            if(!source)return;
            try
            {
                var table=JsonUtility.FromJson<CombatTuning>(source.text);
                if(table?.weapons==null)return;
                foreach(var e in table.weapons)
                {
                    if(e.slot<1||e.slot>=PortArsenal.Catalog.Length||e.magazine<1||e.rpm<1||e.damage<1||e.range<5)continue;
                    var old=PortArsenal.Catalog[e.slot];
                    PortArsenal.Catalog[e.slot]=new PortArsenal.Spec(old.Name,old.Mode,old.FireMode,
                        Mathf.Clamp(e.magazine,1,100),Mathf.Clamp(e.reserve,0,500),Mathf.Clamp(e.damage,1,150),
                        60f/Mathf.Clamp(e.rpm,60,1000),Mathf.Clamp(e.reload,.3f,5),Mathf.Clamp(e.spread,.1f,8),
                        Mathf.Clamp(e.range,10,180),Mathf.Clamp(e.farDamage,.1f,1),Mathf.Clamp(e.headMultiplier,1,2.5f),
                        Mathf.Clamp(e.aimTime,.06f,.6f),Mathf.Clamp(e.aimFov,25,60),Mathf.Clamp(e.recoil,.1f,4),
                        Mathf.Clamp(e.movePenalty,0,3),Mathf.Clamp(e.sprintDelay,.05f,.5f));
                }
            }catch(Exception ex){Debug.LogWarning("Combat035 tuning fallback: "+ex.Message);}
        }
    }
}
