using UnityEngine;
using System.Collections.Generic;

namespace TBC.Preview {
    public sealed partial class SurveyCityPreview {
        static readonly string[] GymNames041={"Young Warrior","Warrior Stance","The Contender","Stoic Fighter","Ready Fighter","Gloved Titan"};
        static readonly string[] GymKeys041={"YoungWarrior","Warrior","Contender","Stoic","ReadyFighter","GlovedTitan"};
        bool gym041,gymSelect041,gymDone041,gymBag041;Transform gymRoot041,gymBagRoot041,gymOpponent041;
        CharacterController gymMotor041;PreviewAvatar gymAvatar041;int gymPick041,gymRound041,gymWins041,gymLosses041,gymHits041,gymCombo041,gymEnemyCombo041;
        float gymHP041,gymOpponentHP041,gymClock041,gymStrike041,gymEnemyStrike041,gymEnemyNext041,gymBagSwing041,gymRecover041;
        bool gymHit041,gymEnemyHit041,gymGuard041;string gymCall041;
        readonly List<int> gymRoster041=new List<int>();
        void BuildGym041(){
            gymRoot041=stage.Group("DA GYM / training hall",locations.Places[1].Lot+Vector3.up*65);
            var dark=new Color(.075f,.095f,.115f);var wall=new Color(.25f,.28f,.30f);var red=new Color(.63f,.09f,.12f);var cyan=new Color(.13f,.65f,.76f);
            art.Surface("Rubber workout floor",new Vector3(0,-.12f,0),new Vector3(26,.24f,22),dark,"asphalt",true,gymRoot041,new Vector2(13,11));
            foreach(float x in new[]{-13f,13f})stage.Box("Gym side wall",new Vector3(x,3,0),new Vector3(.3f,6,22),wall,true,gymRoot041);
            foreach(float z in new[]{-11f,11f})stage.Box("Gym back wall",new Vector3(0,3,z),new Vector3(26,6,.3f),wall,true,gymRoot041);
            stage.Box("Gym ceiling",new Vector3(0,6.1f,0),new Vector3(26,.24f,22),dark,true,gymRoot041);
            for(int i=0;i<6;i++){var p=new Vector3((i%3-1)*7,5.7f,(i/3-.5f)*10);stage.Box("LED strip light",p,new Vector3(4,.10f,.15f),Color.white,false,gymRoot041);if(i%2==0){var l=stage.Group("Gym area light",p+Vector3.down*.4f,gymRoot041).gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=14;l.intensity=3.5f;l.shadows=LightShadows.None;}}
            // Octagonal floor is a single mesh; walls have colliders, fence detail is visual only.
            var matRoot=stage.Group("Competition octagon",Vector3.zero,gymRoot041);
            var verts=new Vector3[9];var tris=new int[24];verts[0]=Vector3.up*.025f;
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;verts[i+1]=new Vector3(Mathf.Sin(a)*5.7f,.025f,Mathf.Cos(a)*5.7f);tris[i*3]=0;tris[i*3+1]=i+1;tris[i*3+2]=(i+1)%8+1;}
            var mesh=new Mesh{name="Gym canvas",vertices=verts,triangles=tris};mesh.RecalculateNormals();matRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;matRoot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=stage.Paint(new Color(.36f,.41f,.44f));
            var cage=stage.Group("Steel cage",Vector3.zero,gymRoot041);
            for(int i=0;i<8;i++){
                var a=verts[i+1];var b=verts[(i+1)%8+1];var mid=(a+b)*.5f;var dir=b-a;var rot=Quaternion.LookRotation(dir);
                stage.Box("Padded corner",a+Vector3.up*1.28f,new Vector3(.23f,2.55f,.23f),i%2==0?red:cyan,true,cage);
                foreach(float h in new[]{.23f,2.35f}){var rail=stage.Box("Cage rail",mid+Vector3.up*h,new Vector3(.14f,.12f,dir.magnitude),dark,true,cage);rail.transform.localRotation=rot;}
                // Invisible collision wall and modest number of diagonal wire strips.
                var solid=stage.Box("Cage bounds",mid+Vector3.up*1.22f,new Vector3(.07f,2.25f,dir.magnitude),dark,true,cage);solid.transform.localRotation=rot;solid.GetComponent<Renderer>().enabled=false;
                for(int k=1;k<11;k++){var wire=stage.Box("Cage mesh",Vector3.Lerp(a,b,k/11f)+Vector3.up*1.25f,new Vector3(.025f,2.22f,.025f),dark,false,cage);wire.transform.localRotation=Quaternion.Euler(0,0,k%2==0?3:-3);}
            }
            stage.Sign("DA GYM",new Vector3(0,3.9f,10.8f),Vector3.zero,1.65f,cyan,gymRoot041);
            gymBagRoot041=stage.Group("Heavy bag pivot",new Vector3(-9,3.1f,-4),gymRoot041);
            stage.Box("Bag chain",Vector3.down*.32f,new Vector3(.05f,.65f,.05f),dark,false,gymBagRoot041);
            stage.Part("Heavy bag",PrimitiveType.Capsule,Vector3.down*1.44f,new Vector3(.62f,.86f,.62f),red,true,gymBagRoot041);
            for(int i=0;i<4;i++){var p=new Vector3(8.5f,.44f,-7+i*2.4f);stage.Box("Workout bench",p,new Vector3(1.1f,.22f,1.5f),red,true,gymRoot041);stage.Box("Bench supports",p-Vector3.up*.22f,new Vector3(.9f,.42f,.42f),dark,true,gymRoot041);}
            gymRoot041.gameObject.SetActive(false);
        }
        void BeginGym041(){
            if(!gymRoot041)BuildGym041();
            gym041=gymSelect041=true;gymDone041=false;gymBag041=false;
            gymRoster041.Clear();for(int i=0;i<GymKeys041.Length;i++)if(Resources.Load<GameObject>("Overdrive041/Fighters/"+GymKeys041[i]))gymRoster041.Add(i);
            gymPick041=gymRoster041.Count>0?gymRoster041[0]:-1;
            people.Suspend();traffic.Suspend();car.Root.gameObject.SetActive(false);heli.Root.gameObject.SetActive(false);
            gymRoot041.gameObject.SetActive(true);ExitAt(gymRoot041.position+new Vector3(0,.16f,-3),0);Stow();gear.Select(0);input.Armed=false;input.Locked=true;avatar.GymMotion041(true);
            gymCall041="Select training or choose a sparring partner.";SyncPause(true);
        }
        void SpawnGymOpponent041(){
            if(gymOpponent041){gymAvatar041?.ReleaseCombat();Destroy(gymOpponent041.gameObject);}
            gymOpponent041=stage.Group("Gym sparring opponent",new Vector3(0,.15f,2.6f),gymRoot041);
            gymMotor041=gymOpponent041.gameObject.AddComponent<CharacterController>();gymMotor041.height=1.8f;gymMotor041.radius=.31f;gymMotor041.center=Vector3.up*.9f;
            var key=gymPick041>=0?"Overdrive041/Fighters/"+GymKeys041[gymPick041]:"Characters/Civilian1";
            gymAvatar041=new PreviewAvatar(stage,gymOpponent041,new Color(.65f,.16f,.13f),key,true);gymAvatar041.GymMotion041(true);gymOpponent041.rotation=Quaternion.Euler(0,180,0);
        }
        void StartGymRound041(bool resetMatch){
            gymSelect041=gymDone041=gymBag041=false;if(resetMatch){gymRound041=1;gymWins041=gymLosses041=0;SpawnGymOpponent041();}
            gymHP041=gymOpponentHP041=stamina=100;gymClock041=75;gymStrike041=gymEnemyStrike041=-10;gymRecover041=0;gymEnemyNext041=Time.time+1.4f;gymCombo041=gymEnemyCombo041=-1;
            ExitAt(gymRoot041.position+new Vector3(0,.16f,-2.6f),0);
            gymMotor041.enabled=false;gymOpponent041.position=gymRoot041.position+new Vector3(0,.16f,2.6f);gymMotor041.enabled=true;gymAvatar041.Pose(0,1,true);
            gymCall041="ROUND "+gymRound041+"  /  FIGHT";SyncPause(false);
        }
        void StartBag041(){
            gymSelect041=gymDone041=false;gymBag041=true;gymHits041=0;gymClock041=40;gymStrike041=-10;gymCombo041=-1;gymHP041=gymOpponentHP041=stamina=100;
            if(gymOpponent041)gymOpponent041.gameObject.SetActive(false);
            ExitAt(gymRoot041.position+new Vector3(-9,.15f,-5.5f),0);gymCall041="Hit the bag • alternate strikes • recover stamina";SyncPause(false);
        }
        void LeaveGym041(){
            if(!gym041)return;gym041=gymSelect041=gymDone041=false;avatar.GymMotion041(false);gymAvatar041?.ReleaseCombat();
            if(gymOpponent041)Destroy(gymOpponent041.gameObject);gymOpponent041=null;gymAvatar041=null;
            if(gymRoot041)gymRoot041.gameObject.SetActive(false);
            car.Root.gameObject.SetActive(true);heli.Root.gameObject.SetActive(true);input.Locked=false;
        }
        void TickGym041(float dt){
            if(gymSelect041||gymDone041)return;
            if(gymRecover041>0){gymRecover041-=dt;if(gymRecover041<=0){if(gymWins041>=2||gymLosses041>=2){gymDone041=true;SyncPause(true);}else{gymRound041++;StartGymRound041(false);}}return;}
            var target=gymBag041?gymBagRoot041.position+Vector3.down*3:gymOpponent041.position;
            Vector3 delta=Flat(target-player.position);float dist=delta.magnitude;var forward=dist>.01f?delta.normalized:Vector3.forward;var right=Vector3.Cross(Vector3.up,forward);
            yaw=Mathf.LerpAngle(yaw,Quaternion.LookRotation(forward).eulerAngles.y,dt*7);pitch=9;player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(forward),dt*14);
            gymClock041-=dt;gymGuard041=input.IsHeld(7);bool strike=Time.time-gymStrike041<.60f;
            if(!strike&&input.Pressed(4)&&stamina>=8){gymCombo041=(gymCombo041+1)%4;gymStrike041=Time.time;gymHit041=false;stamina-=gymCombo041==3?14:8;audio.Strike();}
            float phase=Mathf.Clamp01((Time.time-gymStrike041)/.60f);strike=phase<1;
            if(strike&&!gymHit041&&phase>=.43f){gymHit041=true;if(dist<2.0f){
                audio.Contact();if(gymBag041){gymHits041++;gymBagSwing041=18;}else{gymOpponentHP041=Mathf.Max(0,gymOpponentHP041-(gymCombo041==3?22:13));gymAvatar041.React();gymEnemyNext041=Mathf.Max(gymEnemyNext041,Time.time+.3f);}
            }}
            Vector3 dir=right*input.Move.x+forward*input.Move.y;
            motor.Move((dir*(strike?1.2f:gymGuard041?1.6f:3.0f)+Vector3.down*3)*dt);
            avatar.Pose(input.Move.magnitude,dt,gymGuard041,strike?gymCombo041:-1,phase);stamina=Mathf.Min(100,stamina+dt*(strike?2:12));
            if(gymBag041){gymBagSwing041=Mathf.MoveTowards(gymBagSwing041,0,dt*11);gymBagRoot041.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*8)*gymBagSwing041,0,0);
                if(gymClock041<=0){gymDone041=true;SyncPause(true);}return;}
            delta=Flat(player.position-gymOpponent041.position);dist=delta.magnitude;
            if(dist>.05f)gymOpponent041.rotation=Quaternion.Slerp(gymOpponent041.rotation,Quaternion.LookRotation(delta),dt*10);
            bool attack=Time.time-gymEnemyStrike041<.72f;
            if(!attack&&Time.time>=gymEnemyNext041&&dist<1.85f){gymEnemyCombo041=(gymEnemyCombo041+1)%4;gymEnemyStrike041=Time.time;gymEnemyHit041=false;gymEnemyNext041=Time.time+1.05f+Dice()*.65f;}
            float enemyPhase=Mathf.Clamp01((Time.time-gymEnemyStrike041)/.72f);attack=enemyPhase<1;
            if(attack&&enemyPhase>=.55f&&!gymEnemyHit041){gymEnemyHit041=true;if(dist<2.1f){gymHP041=Mathf.Max(0,gymHP041-(gymGuard041?3:12));avatar.React();audio.Contact();}}
            var chase=dist>1.55f?delta.normalized:Vector3.zero;
            gymMotor041.Move((chase*(attack?.8f:2.6f)+Vector3.down*3)*dt);
            gymAvatar041.Pose(chase.magnitude*.72f,dt,!attack,attack?gymEnemyCombo041:-1,enemyPhase,gymOpponentHP041<=0);
            if(gymHP041<=0||gymOpponentHP041<=0||gymClock041<=0){
                bool win=gymHP041>gymOpponentHP041;if(win)gymWins041++;else gymLosses041++;
                gymCall041=win?"ROUND WON":"ROUND LOST";audio.Reward();
                gymRecover041=2.0f;
            }
        }
        void DrawGymMenu041(Rect safe){
            front.Paint(safe,new Color(.018f,.03f,.046f,.95f));float x=safe.center.x-260,y=safe.center.y-184;
            Center(new Rect(x,y,520,44),gymDone041?"SESSION COMPLETE":"DA GYM",30,front.Mint);
            if(gymDone041){
                Center(new Rect(x,y+64,520,65),gymBag041?$"{gymHits041} BAG CONTACTS":$"{gymWins041}  –  {gymLosses041}",32,Color.white);
                if(front.Button(new Rect(x+85,y+167,350,48),"TRAIN AGAIN",true)){gymDone041=false;gymSelect041=true;}
            }else{
                Center(new Rect(x,y+47,520,25),"SELECT SPARRING PARTNER",14,front.Fog);
                for(int i=0;i<gymRoster041.Count;i++){int pick=gymRoster041[i];if(front.Button(new Rect(x+(i%2)*264,y+83+(i/2)*42,254,36),GymNames041[pick],gymPick041==pick))gymPick041=pick;}
                if(gymRoster041.Count==0)Center(new Rect(x,y+85,520,40),"Install the art pack for the six-fighter roster.",15,front.Fog);
                if(front.Button(new Rect(x,y+222,254,42),"CAGE FIGHT",true))StartGymRound041(true);
                if(front.Button(new Rect(x+264,y+222,254,42),"HEAVY BAG"))StartBag041();
            }
            if(front.Button(new Rect(x+85,y+303,350,41),"RETURN TO FREE ROAM")){StartSession(1);SyncPause(false);}
        }
        void DrawGymHUD041(Rect safe){
            float x=safe.center.x-228;
            front.Paint(new Rect(x,10,456,66),front.Ink,9);
            Center(new Rect(x,12,456,25),gymBag041?"HEAVY BAG":$"DA GYM  •  ROUND {gymRound041}",17,front.Mint);
            Center(new Rect(x,40,456,27),gymBag041?$"{gymHits041} HITS   •   {Mathf.Max(0,gymClock041):0}s":$"CLEPTO  {gymHP041:0} HP      {Mathf.Max(0,gymClock041):0}s      {gymOpponentHP041:0} HP  RIVAL",14,Color.white);
            Meter(new Rect(x+10,69,190,6),gymHP041/100,front.Mint);Meter(new Rect(x+256,69,190,6),gymOpponentHP041/100,front.Gold);
            Center(new Rect(x,82,456,26),gymRecover041>0?gymCall041:gymGuard041?"GUARD UP":gymBag041?"STRIKE • MOVE TOWARD BAG":"STRIKE • HOLD GUARD • MOVE",12,front.Fog);
            if(front.Button(new Rect(12,12,90,36),"PAUSE")){frontOpen=true;SyncPause(true);}
            if(front.Button(new Rect(12,54,90,36),"GYM MENU")){gymSelect041=true;SyncPause(true);}
        }
    }
}
