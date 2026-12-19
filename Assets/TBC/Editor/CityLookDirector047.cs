using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Build 047 City Look. Creates and edits one local settings asset and captures matched
    // before/after screenshots. Never edits scenes, URP assets, renderers, materials or models.
    public sealed class CityLookDirector047 : EditorWindow
    {
        static string PathName=>"Assets/TBC/Resources/"+Look047.Slot+".asset";
        static readonly string[] Spots={"Poplar","Huron Ave","Edison plaza","Bridge","Other"};
        static readonly string[] TimeNames={"noon","dusk","night"};
        static readonly float[] TimeHours={12f,18.1f,21.5f};
        Vector2 scroll;int spot;string status="047 is off until you enable it. Off = the city looks exactly like 045.1.";
        [MenuItem("TBC Tools/Assets/047 City Look")]
        public static void Open()=>GetWindow<CityLookDirector047>("047 City Look");
        static Look047 Settings()=>AssetDatabase.LoadAssetAtPath<Look047>(PathName);
        void OnInspectorUpdate(){if(EditorApplication.isPlaying)Repaint();}
        void OnGUI(){
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("047 changes how the city is lit, not what is built. Street, shop and overhead lights fade on before sunset instead of snapping on at 19:00, light pools fade instead of popping as you move, Quality gets 8 street pools instead of 4, and the colour grade follows the time of day (cool night shadows, warm golden hour, no milky night). Phones on Performance keep 0 extra lights.",MessageType.Info);
            var s=Settings();
            if(!s){
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
                    if(GUILayout.Button("Enable 047 city look",GUILayout.Height(28)))Create(true);
                    if(GUILayout.Button("Create 047 settings with the look OFF (for before shots)"))Create(false);
                }
            }else{
                EditorGUI.BeginChangeCheck();
                s.enabledForCity=EditorGUILayout.ToggleLeft("047 city look ON",s.enabledForCity);
                using(new EditorGUI.DisabledScope(!s.enabledForCity)){
                    s.duskLamps=EditorGUILayout.ToggleLeft("Lamps fade on at dusk and off at dawn",s.duskLamps);
                    EditorGUI.indentLevel++;
                    s.lampOnHour=EditorGUILayout.Slider("Start fading on (hour)",s.lampOnHour,15f,19.5f);
                    s.lampFullHour=EditorGUILayout.Slider("Fully on (hour)",s.lampFullHour,15.5f,21f);
                    s.lampOffStartHour=EditorGUILayout.Slider("Start fading off (hour)",s.lampOffStartHour,3f,7.5f);
                    s.lampOffHour=EditorGUILayout.Slider("Fully off (hour)",s.lampOffHour,3.5f,9f);
                    EditorGUI.indentLevel--;
                    s.softLightPools=EditorGUILayout.ToggleLeft("Light pools fade and keep their place (no popping)",s.softLightPools);
                    EditorGUI.indentLevel++;
                    s.poolFadeSeconds=EditorGUILayout.Slider("Fade time (s)",s.poolFadeSeconds,.1f,1.5f);
                    s.qualityStreetPools=EditorGUILayout.IntSlider("Street pools on Quality",s.qualityStreetPools,4,Look047.MaxStreetPools);
                    s.qualityShopPools=EditorGUILayout.IntSlider("Shop/porch pools on Quality",s.qualityShopPools,3,Look047.MaxShopPools);
                    EditorGUI.indentLevel--;
                    s.grading=EditorGUILayout.ToggleLeft("Time-of-day colour grade",s.grading);
                    EditorGUI.indentLevel++;
                    s.gradeStrength=EditorGUILayout.Slider("Grade strength",s.gradeStrength,0,1.5f);
                    s.nightExposure=EditorGUILayout.Slider("Night brightness",s.nightExposure,0,.6f);
                    EditorGUI.indentLevel--;
                }
                if(EditorGUI.EndChangeCheck()){s.Sanitize();Save(s);CityLook047.Reload();}
                if(GUILayout.Button("Reset tuning to 047 defaults")){
                    Undo.RecordObject(s,"047 defaults");bool on=s.enabledForCity;var d=CreateInstance<Look047>();EditorUtility.CopySerialized(d,s);DestroyImmediate(d);s.enabledForCity=on;Save(s);CityLook047.Reload();status="047 defaults restored.";
                }
                if(s.enabledForCity&&GUILayout.Button("Turn 047 off (back to the exact 045.1 look)",GUILayout.Height(24))){
                    Undo.RecordObject(s,"047 off");s.enabledForCity=false;Save(s);CityLook047.Reload();status="047 off. The city renders like 045.1.";
                }
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Matched before/after shots",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Press Play, travel to a spot on foot and frame the camera. Pick the spot below and press Capture. It takes noon, dusk and night, each with 047 off and on (6 shots, about 15 seconds), records frame time and saves PNGs. Do the four spots: Poplar, Huron Ave, Edison plaza and the bridge. Leave the mouse still while it runs.",MessageType.None);
            spot=EditorGUILayout.Popup("Spot",spot,Spots);
            var preview=EditorApplication.isPlaying?Object.FindFirstObjectByType<SurveyCityPreview>():null;
            using(new EditorGUI.DisabledScope(preview==null||capture!=null||!s)){
                if(GUILayout.Button(capture!=null?"Capturing... "+capture.Progress:"Capture this spot (6 shots)",GUILayout.Height(26)))StartCapture(preview);
            }
            if(EditorApplication.isPlaying&&preview==null)EditorGUILayout.HelpBox("Capture works in the Port Huron survey city (TBC Tools > Open Build 047 - City Look).",MessageType.Warning);
            if(!s)EditorGUILayout.HelpBox("Create the 047 settings first (look OFF is fine) so the capture can switch 047 on and off.",MessageType.Warning);
            if(GUILayout.Button("Open shots folder")){Directory.CreateDirectory(Folder);EditorUtility.RevealInFinder(Folder);}
            if(!string.IsNullOrEmpty(lastReport)&&GUILayout.Button("Copy last capture report"))EditorGUIUtility.systemCopyBuffer=lastReport;
            if(EditorApplication.isPlaying)EditorGUILayout.LabelField("Live",CityLook047.Status+" | lamps "+(CityLook047.LampLevel*100).ToString("0")+"% | "+(preview?preview.LitPools047:0)+" pools lit | "+CityLook047.FrameMs.ToString("0.0")+" ms");
            EditorGUILayout.HelpBox(status,MessageType.None);
            EditorGUILayout.EndScrollView();
        }
        static string Folder=>Path.Combine(Application.persistentDataPath,"TBC047");
        static void Save(Look047 s){EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();}
        void Create(bool enabled){
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));AssetDatabase.Refresh();
            var s=CreateInstance<Look047>();s.enabledForCity=enabled;s.Sanitize();
            AssetDatabase.CreateAsset(s,PathName);AssetDatabase.SaveAssets();CityLook047.Reload();
            status=enabled?"047 city look enabled. Press Play.":"047 settings created with the look OFF. Capture before shots, then enable.";
        }

        // Capture runs from the editor update loop: set time and 047 state, wait for the
        // lamps to settle, sample frame time, write a PNG, restore everything at the end.
        sealed class Capture{
            public SurveyCityPreview preview;public string spot,stamp;public int shot;public double next;public float startHour;public bool bypass;
            public List<string> lines=new List<string>();public string Progress=>(shot/2+1)+"/6";
        }
        Capture capture;string lastReport;
        void StartCapture(SurveyCityPreview preview){
            var climate=preview?preview.Climate047:null;if(climate==null){status="City climate not ready yet.";return;}
            Directory.CreateDirectory(Folder);
            capture=new Capture{preview=preview,spot=Spots[spot].Replace(' ','-').ToLowerInvariant(),stamp=System.DateTime.Now.ToString("yyyyMMdd-HHmmss"),startHour=climate.Hour,bypass=CityLook047.Bypass,next=EditorApplication.timeSinceStartup};
            capture.lines.Add("Build 047 capture | spot "+Spots[spot]+" | "+capture.stamp+" | graphics "+preview.GraphicsLabel047+" | weather "+climate.Label);
            EditorApplication.update+=StepCapture;
        }
        void StepCapture(){
            var c=capture;if(c==null){EditorApplication.update-=StepCapture;return;}
            if(!EditorApplication.isPlaying||!c.preview){EndCapture("Capture stopped: Play mode ended.");return;}
            if(EditorApplication.timeSinceStartup<c.next)return;
            var climate=c.preview.Climate047;int index=c.shot/2;bool on=index%2==1;int time=index/2;
            if(index>=6){EndCapture(null);return;}
            if(c.shot%2==0){
                // Set up the shot, then wait for pools to fade and the grade to settle.
                CityLook047.Bypass=!on;climate.SetHour(TimeHours[time]);c.next=EditorApplication.timeSinceStartup+1.6;
            }else{
                string name=c.spot+"-"+TimeNames[time]+"-047"+(on?"on":"off")+"-"+c.stamp+".png";
                ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name));
                c.lines.Add(TimeNames[time]+" 047 "+(on?"ON ":"OFF")+" | "+CityLook047.FrameMs.ToString("0.0")+" ms | lamps "+(CityLook047.LampLevel*100).ToString("0")+"% | pools lit "+c.preview.LitPools047+" | "+name);
                c.next=EditorApplication.timeSinceStartup+.5;
            }
            c.shot++;
        }
        void EndCapture(string error){
            EditorApplication.update-=StepCapture;var c=capture;capture=null;if(c==null)return;
            CityLook047.Bypass=c.bypass;
            if(EditorApplication.isPlaying&&c.preview&&c.preview.Climate047!=null)c.preview.Climate047.SetHour(c.startHour);
            var b=new StringBuilder();foreach(var l in c.lines)b.AppendLine(l);if(error!=null)b.AppendLine(error);
            lastReport=b.ToString();
            File.WriteAllText(Path.Combine(Folder,"capture-"+c.spot+"-"+c.stamp+".txt"),lastReport);
            EditorGUIUtility.systemCopyBuffer=lastReport;
            status=error??("Saved 6 shots for "+c.spot+" to "+Folder+". Report copied to the clipboard.");
            Repaint();
        }
        void OnDisable(){if(capture!=null)EndCapture("Capture stopped: window closed.");}
    }
}
