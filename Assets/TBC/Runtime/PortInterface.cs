using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        Texture2D optic;
        void DisposeScope(){if(optic)Destroy(optic);}
        void Scope(Rect safe,Rect actual,float scale){
            if(!optic){
                const int n=256;optic=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                var pixels=new Color32[n*n];
                for(int py=0;py<n;py++)for(int px=0;px<n;px++){
                    float x=(px+.5f)/n-.5f,y=(py+.5f)/n-.5f,d=Mathf.Sqrt(x*x+y*y)*2;
                    byte alpha=(byte)(d>.97f?242:d>.936f?255:Mathf.SmoothStep(0,115,Mathf.InverseLerp(.67f,.94f,d)));
                    pixels[py*n+px]=new Color32(3,8,12,alpha);
                }
                optic.SetPixels32(pixels);optic.Apply(false,true);
            }
            var c=new Vector2((Screen.width*.5f-actual.x)/scale,(Screen.height*.5f-actual.y)/scale);
            float size=Mathf.Min(safe.height*.91f,safe.width*.60f),radius=size*.5f;
            var lens=new Rect(c.x-radius,c.y-radius,size,size);var shade=new Color(.01f,.03f,.05f,.95f);
            GUI.DrawTexture(lens,optic);
            // Cover the complete camera view, including the margins outside the touch safe area.
            float x0=-actual.x/scale,y0=-actual.y/scale,x1=x0+Screen.width/scale,y1=y0+Screen.height/scale;
            Fill(new Rect(x0,y0,lens.x-x0,y1-y0),shade);
            Fill(new Rect(lens.xMax,y0,x1-lens.xMax,y1-y0),shade);
            Fill(new Rect(lens.x,y0,size,lens.y-y0),shade);
            Fill(new Rect(lens.x,lens.yMax,size,y1-lens.yMax),shade);
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var cross=new Vector2(-d.y,d.x);
                Line(c+d*6,c+d*radius*.92f,1.25f,shade);
                Line(c+d*radius*.66f,c+d*radius*.94f,4,shade);
                for(int tick=1;tick<=5;tick++){
                    var at=c+d*(tick*radius*.11f);float w=tick==3?5:2.7f;
                    Line(at-cross*w,at+cross*w,1.6f,shade);
                }
            }
            Marker(c,4,front.Gold);
        }
        string lastToast;float toastUntil;
        void Meter(Rect r,float fraction,Color color){
            front.Paint(r,new Color(.23f,.28f,.34f,.85f),r.height*.45f);
            r.width*=Mathf.Clamp01(fraction);front.Paint(r,color,r.height*.45f);
        }
        void Center(Rect r,string label,int size,Color color)=>front.Text(r,label,size,color,TextAnchor.MiddleCenter);
        void DrawLoadout(Rect safe){
            front.Paint(safe,new Color(.01f,.02f,.04f,.82f));
            float x=safe.center.x-352,y=safe.center.y-184;
            front.Text(new Rect(x,y-36,400,26),"LOADOUT",20,Color.white);
            front.Text(new Rect(x+420,y-36,284,26),Competitive?"EVENT AMMO":$"${progress.Credits:N0}",15,front.Mint,TextAnchor.MiddleRight);
            for(int i=0;i<PortArsenal.Catalog.Length;i++){
                var item=PortArsenal.Catalog[i];var card=new Rect(x+(i%4)*178,y+(i/4)*172,168,166);float cardY=card.y;
                bool available=i<gear.Available&&(signalActive?SignalHasKit(i):!Competitive||i>0);
                bool chosen=gear.Selected==i;
                bool pressed=front.Hit(card);
                front.Paint(card,chosen?front.Slate:front.Ink,9);
                var accent=chosen?front.Gold:available?front.Mint:front.Fog;
                front.Paint(new Rect(card.x+14,cardY+11,25,2),accent);
                front.Text(new Rect(card.x+14,cardY+14,136,20),"0"+(i+1)+"    "+item.Mode.ToUpperInvariant(),12,accent);
                front.Text(new Rect(card.x+14,cardY+33,143,26),item.Name,20,Color.white);
                var badge=gear.Badge(i);
                if(badge){
                    var old=GUI.color;GUI.color=available?Color.white:front.Fog;
                    GUI.DrawTexture(new Rect(card.x+17,cardY+60,134,48),badge,ScaleMode.ScaleToFit);GUI.color=old;
                }else if(i==0){
                    for(int k=0;k<4;k++)front.Paint(new Rect(card.x+57+k*13,cardY+70-Mathf.Sin(k)*4,11,17),accent,4);
                    front.Paint(new Rect(card.x+58,cardY+88,48,13),accent,5);
                    front.Paint(new Rect(card.x+47,cardY+82,10,14),accent,5);
                }else{
                    front.Paint(new Rect(card.x+31,cardY+72,88,14),accent,3);
                    front.Paint(new Rect(card.x+65,cardY+66,26,6),accent,2);
                    front.Paint(new Rect(card.x+118,cardY+75,19,6),accent,2);
                    front.Paint(new Rect(card.x+62,cardY+85,10,15),accent,2);
                    front.Paint(new Rect(card.x+81,cardY+85,12,17),accent,2);
                }
                front.Text(new Rect(card.x+14,cardY+106,142,22),i==0?"Guard and counter":item.Capacity+(item.Capacity==1?" round   /   ":" rounds   /   ")+item.Reload.ToString("0.0")+" s",13,front.Fog,TextAnchor.MiddleLeft,false);
                front.Paint(new Rect(card.x+10,cardY+131,148,1),new Color(1,1,1,.17f));
                Center(new Rect(card.x,cardY+133,168,27),chosen?"EQUIPPED":available?"EQUIP":signalActive?"FIND LOOT":i==0?"CITY ONLY":"VOLT   $220",13,accent);
                if(pressed&&available){Equip(i);loadout=false;}
            }
            if(front.Button(new Rect(x+264,y+349,176,36),"BACK"))loadout=false;
        }
        void RangeResults(Rect safe){
            front.Paint(safe,new Color(.01f,.03f,.05f,.83f));float x=safe.center.x-214,y=safe.center.y-125;
            front.Paint(new Rect(x,y,428,250),front.Ink,12);
            Center(new Rect(x,y+18,428,26),"DEADSHOT     /     TIME UP",15,front.Mint);
            Center(new Rect(x,y+45,428,62),rangePoints.ToString("N0")+" PTS",38,Color.white);
            Center(new Rect(x,y+114,428,28),$"{targets} HITS     /     {totalShots} SHOTS     /     BEST {rangeBest:N0}",14,front.Gold);
            if(front.Button(new Rect(x+20,y+174,188,47),"RETRY",true))StartSession(7);
            if(front.Button(new Rect(x+220,y+174,188,47),"DOWNTOWN"))StartSession(0);
        }
        void DrawPortHUD(Rect safe,Rect actual,float scale){
            float mid=safe.center.x,right=safe.xMax-12;
            var mint=front.Mint;var amber=front.Gold;var ink=front.Ink;var white=Color.white;
            var red=new Color(1,.31f,.23f);
            if(ArmedOutside&&gear.Scoped)Scope(safe,actual,scale);
            if(damageFlash>0){
                for(int k=0;k<8;k++){
                    var edge=new Color(.79f,.034f,.015f,damageFlash*(8-k)*.055f);
                    Fill(new Rect(0,k*4,safe.width,4),edge);Fill(new Rect(0,safe.yMax-4-k*4,safe.width,4),edge);
                }
            }
            if(!rangeActive){
                var radar=new Rect(19,16,116,116);
                front.Paint(new Rect(10,9,134,134),new Color(.015f,.04f,.07f,.88f),67);
                OverdriveArt041.Draw(new Rect(4,3,146,146),"UI/maprim");
                DrawMap(radar,false);
                if(!signalActive&&front.Hit(new Rect(9,9,134,134))){menu=true;SyncPause(true);}
                var card=new Rect(12,149,198,52);
                front.Paint(card,ink,8);
                front.Text(new Rect(22,151,178,23),signalActive?"TBC ROYAL":"FREE ROAM",17,mint);
                front.Text(new Rect(22,175,178,21),streetName,streetName.Length>20?10:12,white);
                if(!signalActive)front.Text(new Rect(19,204,194,20),climate.Clock+"  /  "+climate.Label,11,front.Fog);
            }
            DrawUtility041(safe);
            if(!rangeActive){
                var status=new Rect(mid-172,5,344,48);
                if(!OverdriveArt041.Draw(status,"UI/status",ScaleMode.StretchToFill))front.Paint(status,ink,9);
                float healthValue=mode==Mode.Car?car.Condition.Health:health;
                OverdriveArt041.Icon(new Rect(status.x+13,11,31,31),"cash");
                front.Text(new Rect(status.x+47,9,95,21),signalActive?signal.Kills+" OUT":$"$"+progress.Credits.ToString("N0"),17,white);
                front.Text(new Rect(status.x+47,30,95,16),signalActive?"ELIMINATIONS":"CASH",9,front.Fog);
                OverdriveArt041.Icon(new Rect(status.x+142,11,28,28),"health");
                front.Text(new Rect(status.x+172,9,77,23),$"{healthValue:0} "+(mode==Mode.Car?"%":"HP"),14,white);
                Meter(new Rect(status.x+171,34,66,6),healthValue/100,red);
                OverdriveArt041.Icon(new Rect(status.x+247,10,28,30),signalActive?"armor":"sprint");
                front.Text(new Rect(status.x+277,9,66,21),signalActive?$"{signalArmor:0} AP":mode==Mode.Car?$"{car.Fuel:0}%":$"{stamina:0}%",13,white);
                Meter(new Rect(status.x+276,34,57,6),signalActive?signalArmor/100:mode==Mode.Car?car.Fuel/100:stamina/100,mint);
                var profile=new Rect(right-227,8,181,75);front.Paint(profile,ink,8);
                OverdriveArt041.Icon(new Rect(profile.x+8,profile.y+10,50,50),"profile");
                front.Text(new Rect(profile.x+62,profile.y+8,113,24),"CLEPTO",17,white);
                front.Text(new Rect(profile.x+62,profile.y+34,113,20),"PORT HURON",11,front.Fog);
                if(people.Wanted>0)front.Text(new Rect(profile.x+62,profile.y+53,113,18),people.Status,10,red);
            }else if(front.Button(new Rect(12,12,83,34),"RETRY"))StartSession(7);
            if(mode==Mode.Foot){
                var panel=new Rect(right-228,rangeActive?12:90,182,61);
                front.Paint(panel,ink,8);
                front.Text(new Rect(panel.x+13,panel.y+4,124,24),gear.Label.ToUpperInvariant(),15,white);
                front.Text(new Rect(panel.xMax-76,panel.y+5,64,22),gear.Mode.ToUpperInvariant(),11,amber,TextAnchor.MiddleRight);
                string info=people.SparringActive?"SPARRING":inside>=0?"INDOORS":gear.Reloading?"RELOADING":gear.Armed?gear.Ammo:"SELECT GEAR";
                front.Text(new Rect(panel.x+13,panel.y+26,160,27),info,gear.Armed?16:12,mint);
                if(gear.Reloading)Meter(new Rect(panel.x+10,panel.yMax-7,175,3),gear.ReloadPhase,amber);
                if(front.Hit(panel)&&!people.SparringActive&&!batting&&inside<0){loadout=true;SyncPause(true);}
            }else if(InVehicle){
                front.Paint(new Rect(right-228,90,182,64),ink,8);
                float mph=(mode==Mode.Car?car.Speed:heli.Speed)*2.23694f;
                front.Text(new Rect(right-215,90,70,43),mph.ToString("000"),30,white);
                front.Text(new Rect(right-146,94,102,32),mode==Mode.Car?(car.ForwardSpeed<-.8f?"R   /   MPH":"D   /   MPH"):$"{heli.Altitude:0} m ALT",13,mint,TextAnchor.MiddleRight);
                front.Text(new Rect(right-215,127,172,21),mode==Mode.Flight?"FLIGHT    /    MPH":car.Fuel<.01f?"EMPTY TANK":$"FUEL  {car.Fuel:0}%",11,amber);
            }
            if(Competitive||hasWaypoint||job>=0||inside>=0){
                var task=new Rect(mid-160,57,320,53);front.Paint(task,ink,8);
                string title,goal;
                if(signalActive){
                    bool outside=ZoneDistance>signal.Radius;
                    title=$"TBC ROYAL    /    {signal.Alive} ALIVE";
                    goal=outside?$"MOVE IN    /    {ZoneDistance-signal.Radius:0} m TO SAFETY":$"{(signal.Closing?"CLOSING":"NEXT RING")}   {signal.Seconds:0} s     /     RADIUS  {signal.Radius:0} m";
                    if(Dropping)goal=dropPhase==DropPhase.Aircraft?"JUMP / USE TO EXIT AIRCRAFT":$"{dropClearance042:0} m AGL  •  {(dropPhase==DropPhase.Freefall?"JUMP TO OPEN CHUTE":"STEER • PULL BACK TO FLARE")}";else goal+="  /  ARMOR "+signalArmor.ToString("0");
                    Meter(new Rect(mid-146,105,292,3),signal.Radius/LastSignalRules.InitialRadius,outside?red:mint);
                    if(Time.time<signalNoticeUntil)Center(new Rect(mid-174,113,348,26),signalNotice,12,white);
                    if(!Dropping&&(Time.time<warningUntil||outside)){
                        Vector3 toward=Time.time<warningUntil?incoming-Focus:signalCore-Focus;
                        float a=Vector3.SignedAngle(Quaternion.Euler(0,yaw,0)*Vector3.forward,Flat(toward),Vector3.up)*Mathf.Deg2Rad;
                        var d=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));var across=new Vector2(-d.y,d.x);
                        var tip=safe.center+d*83;
                        var warning=Time.time<warningUntil?red:mint;
                        Line(tip,tip-d*10+across*12,4,warning);Line(tip,tip-d*10-across*12,4,warning);
                    }
                }else if(rangeActive){
                    float seconds=drillStart<0?45:Mathf.Max(0,45-Time.time+drillStart);
                    title=$"DEADSHOT      {seconds:0.0} s";goal=$"{rangePoints:N0} PTS    /    {targets} HITS    /    {streak} STREAK";
                    Meter(new Rect(mid-146,105,292,3),seconds/45,mint);
                }else if(Racing){
                    title=$"AFTERGLOW     {Elapsed:0.00} s";
                    goal=$"GATE  {gateIndex+1} / {gates.Count}     {Flat(waypoint-Focus).magnitude:0} m    +{runPenalty:0} s";
                    Meter(new Rect(mid-146,105,292,3),(float)gateIndex/gates.Count,mint);
                    if(OnGrid)Center(new Rect(mid-55,111,110,81),Mathf.CeilToInt(startAt-Time.time).ToString(),60,amber);
                    else{
                        var to=Flat(waypoint-Focus);
                        float turn=Vector3.SignedAngle(Flat(car.Root.forward),to,Vector3.up);
                        var direction=new Vector2(Mathf.Sin(turn*Mathf.Deg2Rad),-Mathf.Cos(turn*Mathf.Deg2Rad));
                        Vector2 c=new Vector2(mid,100),u=new Vector2(-direction.y,direction.x);
                        front.Paint(new Rect(mid-20,80,40,40),ink,20);
                        Line(c+direction*12,c-direction*7+u*8,3,mint);
                        Line(c+direction*12,c-direction*7-u*8,3,mint);
                    }
                }else if(inside>=0){title=locations.Places[inside].Name;goal="USE   /   COUNTER OR EXIT";}
                else{
                    title=(job>=0?jobNames[job]+"   "+(jobStep+1)+" / "+jobStops[job].Length:destination>=0?locations.Places[destination].Name:pinName)+"    "+distanceLabel;
                    goal=turnCue;
                }
                Center(new Rect(task.x,task.y+4,task.width,24),title,16,white);
                Center(new Rect(task.x,task.y+29,task.width,19),goal,12,amber);
            }
            if(outcomeUntil>Time.time){
                front.Paint(new Rect(mid-192,149,384,44),ink,7);
                Center(new Rect(mid-192,149,384,44),outcome,18,amber);
            }
            if(people.Wanted>0){
                var alert=new Rect(mid-101,143,202,28);front.Paint(alert,ink,6);Center(alert,people.Status,12,red);
                if(people.ArrestProgress>0){Meter(new Rect(alert.x,alert.yMax-3,alert.width,4),people.ArrestProgress,red);Meter(new Rect(alert.x,alert.yMax+4,alert.width,5),people.EscapeProgress,mint);}
            }
            if(mode==Mode.Foot&&people.Target){
                float y=people.Wanted>0?178:hasWaypoint?119:75;
                var opponent=new Rect(mid-117,y,234,47);front.Paint(opponent,ink,8);
                bool counter=people.CounterWindow>Time.time,threat=people.Threat>0;
                Center(new Rect(opponent.x,y+2,234,26),counter?"COUNTER NOW":threat?"GUARD":people.TargetState,14,counter?mint:threat?red:white);
                Meter(new Rect(mid-103,y+31,206,6),people.TargetHealth/100,red);
                if(threat)Meter(new Rect(mid-103,y+41,206,3),people.Threat,amber);
                var p=cam.WorldToScreenPoint(people.Target.position+Vector3.up*2.06f);
                Vector2 at=new Vector2((p.x-actual.x)/scale,(Screen.height-p.y-actual.y)/scale);
                if(p.z>0&&safe.Contains(at)){
                    Line(at+new Vector2(-8,-6),at,3,amber);Line(at,at+new Vector2(8,-6),3,amber);
                }
            }
            if(ArmedOutside){
                var c=new Vector2((Screen.width*.5f-actual.x)/scale,(Screen.height*.5f-actual.y)/scale);
                float radius=5+Mathf.Min(27,gear.Spread*Screen.height*.5f*Mathf.Deg2Rad/(scale*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)));
                for(int i=0;i<4;i++){
                    float angle=i*Mathf.PI*.5f;var d=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    if(!gear.Reloading&&!gear.Scoped){Line(c+d*(radius-1),c+d*(radius+8),4,ink);Line(c+d*radius,c+d*(radius+7),1.8f,white);}
                    var diagonal=new Vector2(d.x-d.y,d.x+d.y);
                    if(Time.time<hitUntil)Line(c+diagonal*5,c+diagonal*11,2.8f,downHit?red:headHit?amber:white);
                }
                if(!gear.Scoped)Marker(c,3,white);
                if(Time.time<hitUntil&&headHit)Center(new Rect(c.x-65,c.y+27,130,19),downHit?"ELIMINATED":"CRITICAL",12,downHit?red:amber);
            }
            if(lastToast!=message){lastToast=message;toastUntil=Time.time+3.6f;}
            if(Time.time<toastUntil){
                var toast=new Rect(mid-166,safe.yMax-114,332,46);
                front.Paint(toast,ink,7);front.Text(new Rect(toast.x+8,toast.y+1,316,44),message,13,white,TextAnchor.MiddleCenter,false,true);
            }
            if(mode==Mode.Car)Center(new Rect(safe.center.x-102,safe.yMax-100,204,24),CarViewLabel0411,12,front.Mint);
            if(showTouch){DrawHotbar041(safe);if(mode==Mode.Foot&&!Competitive&&!Dropping&&front.Button(new Rect(30,safe.yMax-210,140,30),input.SprintLock?"SPRINT LOCK ON":"SPRINT LOCK",input.SprintLock))input.SprintLock=!input.SprintLock;}
            if(!showTouch){
                var strip=new Rect(12,safe.yMax-26,safe.width-24,22);front.Paint(strip,ink,5);
                string help=mode==Mode.Car?"WASD drive     Space brake     T handbrake     V view     E exit     R retry":
                    rangeActive||ArmedOutside?"RMB aim     LMB / F fire     I loadout     G cycle     X reload     V view     Alt cursor     Esc pause":
                    mode==Mode.Flight?"Shift climb     Space descend     WASD fly     E exit     V view":
                    "WASD move     E enter     F strike     T lock     Q use / guard     Space jump / evade     G gear     Tab map     Esc pause";
                Center(strip,help,11,front.Fog);
            }
        }
    }
}
