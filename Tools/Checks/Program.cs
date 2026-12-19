using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TBC.Preview;
using TBC.Preview.Editor;
class PreviewChecks
{
    static void Check(bool value,string why){
        if(!value)throw new Exception(why);
    }
    static void Syntax(){
        var opt=new CSharpParseOptions(LanguageVersion.CSharp9);
        var trees=Directory.GetFiles("Assets/TBC","*.cs",SearchOption.AllDirectories)
            .Select(f=>CSharpSyntaxTree.ParseText(File.ReadAllText(f),opt,f)).ToArray();
        var syntax=trees.SelectMany(t=>t.GetDiagnostics()).Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
        foreach(var d in syntax)Console.WriteLine(d);
        Check(syntax.Length==0,"Syntax errors");
        // No engine assemblies on this runner. Only report diagnostics independent of missing Unity symbols.
        var references=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
            .Select(p=>MetadataReference.CreateFromFile(p));
        var review=CSharpCompilation.Create("Sources",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        string[] codes={"CS0136","CS0102","CS0111","CS0128","CS0819","CS0101","CS1002","CS1513","CS0841","CS0165"};
        var conflicts=review.GetDiagnostics().Where(d=>codes.Contains(d.Id)).ToArray();
        foreach(var d in conflicts)Console.WriteLine(d);
        Check(conflicts.Length==0,"Local declaration conflicts");
        Console.WriteLine($"Roslyn parsed {trees.Length} C# files and checked declaration conflicts. Unity API binding pending.");
    }
    static void Arsenal(){
        var a=new PortArsenal(false);
        Check(!a.Select(3)&&a.Slot==0&&!a.TryShot(true,true),"locked slot or fists");
        Check(a.Select(1)&&!a.TryShot(true,true),"draw delay");a.Advance(.21f);
        Check(a.TryShot(true,true)&&!a.TryShot(true,true)&&a.Loaded==11,"single or cooldown");
        a.Advance(.5f);Check(!a.TryShot(false,true),"single must require a new press");
        Check(a.Reload(),"reload start");a.Advance(.6f);
        Check(a.ReloadProgress>.4f&&!a.TryShot(true,true)&&a.Loaded==11,"reload timing");
        a.Advance(1);Check(a.Loaded==12&&a.Reserve==35,"ammo conservation");
        a.Select(2);a.Advance(.25f);
        Check(a.TryShot(true,false),"burst start");
        for(int n=0;n<2;n++){a.Advance(.09f);Check(a.TryShot(false,false),"burst sustain");}
        a.Advance(.4f);Check(!a.TryShot(false,true)&&a.Loaded==15,"burst must stop");
        Check(a.TryShot(true,true)&&a.Reload(),"cancel burst by reload");a.Advance(2);
        Check(!a.TryShot(false,false)&&a.Loaded==18&&a.Reserve==50,"no ghost shots");
        a.TryShot(true,true);a.Select(0);a.Select(2);a.Advance(.25f);
        Check(!a.TryShot(false,false)&&a.Loaded==17,"weapon change cancels burst");
        a.Unlock();a.Advance(1);int count=0;
        for(int i=0;i<400;i++){if(a.TryShot(i==0,true))count++;a.Advance(.12f);}
        Check(count==78&&a.Loaded==0&&a.Reserve==0,"auto reload and exhaustion");
        a.Restock();Check(a.Reload(),"restock");a.Advance(.6f);a.Cancel();a.Advance(3);
        Check(a.Loaded==0&&a.Reserve==130,"cancelled reload duplicated ammo");
        foreach(int rate in new[]{30,60,90,120}){
            var cadence=new PortArsenal(true);cadence.Select(3);cadence.Advance(.25f);
            int shots=0;
            for(int frame=0;frame<2*rate;frame++){
                if(cadence.TryShot(frame==0,true))shots++;
                cadence.Advance(1f/rate);
            }
            Check(shots==20&&cadence.Loaded==6,"inconsistent cadence "+rate);
            cadence.TryShot(false,false);cadence.Advance(10);
            Check(cadence.TryShot(true,true),"resume after idle");
            cadence.Advance(.07f);Check(!cadence.TryShot(false,true),"no banked idle shots");
            Console.WriteLine($"Crossfire two-second hold at {rate} FPS: {shots} rounds.");
        }
        var locked=new PortArsenal(false);
        Check(!locked.Select(4)&&!locked.Select(8)&&!locked.Select(-1),"invalid/locked loadout");
        locked.Unlock();
        Check(locked.Slot==3&&locked.Count==8&&locked.FocusFov<45,"optic unlock");
        var rifleKick=locked.Impulse;
        var rifleAim=locked.FocusTime;
        locked.Advance(.25f);
        Check(locked.TryShot(false,true)&&locked.Bloom>0,"sustained fire");
        locked.Advance(.55f);Check(locked.Bloom==0,"spread recovery");
        Check(locked.Select(4)&&locked.FocusTime>rifleAim&&locked.Impulse>rifleKick,"heavy feedback");
        Check(!locked.TryShot(true,true),"switch lockout");
        locked.Advance(.25f);
        Check(locked.TryShot(true,false)&&locked.Loaded==0&&locked.Reloading,"heavy auto reload");
        locked.Advance(1);Check(!locked.TryShot(true,true)&&locked.Reserve==5,"premature reload");
        locked.Advance(2);Check(locked.Loaded==1&&locked.Reserve==4&&!locked.TryShot(false,true),"one shot per press");
        Check(locked.TryShot(true,true)&&locked.Select(1),"holster after heavy shot");
        locked.Advance(3);locked.Select(4);
        Check(locked.Loaded==0&&locked.Reserve==4&&!locked.Reloading,"no ammo created on switch");
        Check(locked.Reload(),"resume heavy reload");
        locked.Advance(3);Check(locked.Loaded==1&&locked.Reserve==3,"heavy reload accounting");
        Check(locked.Select(3)&&locked.Loaded==25,"weapon magazines stay separate");
        Check(locked.Select(6),"marksman unlock");
        Check(locked.DamageAt(0,false)>locked.DamageAt(locked.Current.Range,false),"damage falloff");
        Check(locked.DamageAt(0,true)>locked.DamageAt(0,false),"critical hit multiplier");
        Check(locked.Select(7)&&locked.Current.FireMode==PortArsenal.Trigger.Automatic,"compact auto unlock");
        Check(locked.Select(5)&&locked.Loaded==6,"scatter weapon magazine");
        Console.WriteLine("Expanded arsenal, virtual damage curve, critical hits and seven weapon slots passed.");
        Console.WriteLine("Crossfire optic tuning, launcher input, reserve transfer and spread recovery passed.");
        Console.WriteLine("Arsenal triggers, reloads, cooldowns, cancellation, unlock and ammo tests passed.");
    }
    static void Textures(){
        foreach(var name in new[]{"asphalt","pavers","brick","siding","roof","cedar","grass"}){
            var small=PortSurfaceSource.Bake(name,128);var repeat=PortSurfaceSource.Bake(name,128);
            Check(small.albedo.SequenceEqual(repeat.albedo)&&small.relief.SequenceEqual(repeat.relief),"bake changed "+name);
            int n=name=="asphalt"||name=="brick"?1024:512;
            var map=PortSurfaceSource.Bake(name,n);
            foreach(var data in new[]{map.albedo,map.relief}){
                Check(data.Length==4*n*n,"texture length");
                for(int k=0;k<4;k++){
                    int max=0,min=255;
                    for(int i=k;i<data.Length;i+=4){min=Math.Min(min,data[i]);max=Math.Max(max,data[i]);}
                    Check(max-min>4,name+" constant map channel "+k);
                }
            }
            Console.WriteLine($"{name}: two deterministic passes, full {n}x{n} bake, eight non-flat channels.");
        }
    }
    static void Signal(){
        foreach(int fps in new[]{30,60,90,120}){
            var rules=new LastSignalRules();var radius=rules.Radius;
            for(int frame=0;frame<270*fps;frame++){
                rules.Tick(1f/fps);
                Check(rules.Radius<=radius+.002f&&rules.Radius>=rules.Next,"ring grew");
                if(frame<25*fps)Check(rules.Radius==310,"no grace period");
                if(frame==60*fps)Check(Math.Abs(rules.Radius-225)<.1,"first ring");
                if(frame==240*fps)Check(Math.Abs(rules.Radius-20)<.2,"final hold");
                radius=rules.Radius;
            }
            Check(radius==0&&rules.Exposure(0,2)>100,"no endless final stalemate");
        }
        var game=new LastSignalRules();game.Tick(-2);
        Check(game.Alive==LastSignalRules.Entrants&&game.Elapsed==0&&game.Exposure(310,1)==0&&game.Exposure(311,1)>0,"spawn rules");
        for(int i=0;i<LastSignalRules.Entrants-1;i++)game.Eliminate(false,i<4);
        game.Tick(5);game.Eliminate(true,false);
        Check(game.Finished&&game.Place==1&&game.Alive==1&&game.Kills==4&&game.Elapsed==0,"winner terminal state");
        game=new LastSignalRules();game.Eliminate(false,true);game.Eliminate(false,false);game.Eliminate(true,false);
        Check(game.Place==LastSignalRules.Entrants-2&&game.Kills==1&&game.Alive==LastSignalRules.Entrants-3,"placement");
        var noise=new FastNoiseLite(4389);noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        Check(noise.GetNoise(14,103)!=noise.GetNoise(20,73),"varied vegetation");
        Console.WriteLine("Last Signal ring, damage, rankings and FastNoise Lite sampling passed.");
    }
    // Build 046 motion math: bounded, finite, frame-rate independent.
    static void LookMath(){
        float on=17.35f,full=18.35f,offStart=5.6f,off=6.5f;
        Check(LookMath047.LampLevel(12,on,full,offStart,off)==0&&LookMath047.LampLevel(15,on,full,offStart,off)==0,"lamps off by day");
        Check(LookMath047.LampLevel(19,on,full,offStart,off)==1&&LookMath047.LampLevel(0,on,full,offStart,off)==1&&LookMath047.LampLevel(4,on,full,offStart,off)==1,"lamps on at night");
        float dusk=LookMath047.LampLevel(17.9f,on,full,offStart,off);Check(dusk>.3f&&dusk<.8f,"lamps part way on at the 17:48 dusk preset");
        Check(LookMath047.LampLevel(18.0f,on,full,offStart,off)>.5f,"lamps mostly on at sunset");
        Check(LookMath047.LampLevel(7,on,full,offStart,off)==0&&LookMath047.LampLevel(6.05f,on,full,offStart,off)>0,"lamps fade off after dawn");
        float last=-1;for(int i=0;i<=40;i++){float l=LookMath047.LampLevel(16.5f+i*.06f,on,full,offStart,off);Check(l>=last,"dusk ramp is monotonic");last=l;}
        Check(LookMath047.LampLevel(-1,on,full,offStart,off)==1&&LookMath047.LampLevel(36,on,full,offStart,off)==0&&LookMath047.LampLevel(float.NaN,on,full,offStart,off)==0,"hour wraps and rejects NaN");
        Check(LookMath047.FadeStep(0,2.6f,2.6f,.45f,.016f)>0&&LookMath047.FadeStep(2.6f,0,2.6f,.45f,.016f)<2.6f,"fade moves both ways");
        float x=0;int frames=0;while(x<2.6f&&frames<1000){x=LookMath047.FadeStep(x,2.6f,2.6f,.45f,1f/60f);frames++;}
        Check(frames>=26&&frames<=29,"fade takes about 0.45 s at 60 FPS");
        Check(LookMath047.FadeStep(1,2,2,.45f,5f)<=2&&LookMath047.FadeStep(1,2,2,.45f,0)==1&&LookMath047.FadeStep(float.NaN,1,2,.45f,.1f)>=0,"fade never overshoots or breaks");
        var noon=LookMath047.Grade(1,0,0,0,0,1,.3f);var night=LookMath047.Grade(0,0,0,0,0,1,.3f);var gold=LookMath047.Grade(.6f,.9f,0,0,0,1,.3f);
        Check(night.exposure<.55f&&night.exposure>=.2f,"night is darker than 045.1 but readable");
        Check(night.temperature<0&&gold.temperature>noon.temperature&&gold.highlightR>1&&night.shadowB>1,"cool night, warm golden hour");
        var neutral=LookMath047.Grade(.6f,.9f,.2f,0,0,0,.3f);
        Check(neutral.temperature==0&&neutral.tint==0&&neutral.shadowR==1&&neutral.highlightB==1&&neutral.saturation==0,"strength 0 is neutral");
        Check(LookMath047.Grade(1,0,0,0,1,1,.3f).exposure<noon.exposure,"snow at noon is not a white sheet");
        var bad=LookMath047.Grade(float.NaN,float.PositiveInfinity,-3,9,float.NaN,99,-1);
        Check(LookMath047.Finite(bad.exposure)&&LookMath047.Finite(bad.temperature)&&Math.Abs(bad.temperature)<=30&&bad.contrast>=0&&bad.contrast<=20,"grade rejects bad input");
    }
    static void PerformanceMath(){
        Check(PerformanceMath046.TurnLean(90,.3f,7)==0,"no lean while walking slowly");
        float right=PerformanceMath046.TurnLean(180,5.8f,7),left=PerformanceMath046.TurnLean(-180,5.8f,7);
        Check(right>0&&Math.Abs(right+left)<1e-5f&&right<=7,"symmetric, clamped turn lean");
        Check(PerformanceMath046.TurnLean(float.NaN,5,7)==0&&PerformanceMath046.TurnLean(9999,99,7)<=7,"lean rejects bad input");
        Check(Math.Abs(PerformanceMath046.DeltaAngle(350,10)-20)<1e-4f&&Math.Abs(PerformanceMath046.DeltaAngle(10,350)+20)<1e-4f,"heading wrap");
        Check(PerformanceMath046.CarryWeight(0,.16f)==1&&PerformanceMath046.CarryWeight(.16f,.16f)==0&&PerformanceMath046.CarryWeight(1,0)==0,"blend ends exactly");
        float previous=1;
        for(int i=1;i<=20;i++){float w=PerformanceMath046.CarryWeight(i*.008f,.16f);Check(w<=previous,"blend is monotonic");previous=w;}
        Check(PerformanceMath046.BlendSeconds(.16f,true,false)<=.05f&&PerformanceMath046.BlendSeconds(.16f,false,false)==.16f,"strikes keep their snap");
        Check(PerformanceMath046.PitchTarget(-30,4.5f,0)>=-4.5f&&PerformanceMath046.PitchTarget(30,4.5f,1)<=4.5f,"pitch clamp");
        foreach(int fps in new[]{30,60,120}){
            float x=0,v=0,peak=0;
            for(int f=0;f<fps*3;f++){PerformanceMath046.Spring(ref x,ref v,4,2.2f,.73f,1f/fps);peak=Math.Max(peak,x);}
            Check(Math.Abs(x-4)<.05f&&peak<4*1.25f,"spring settles at "+fps+" FPS");
            float d=0;for(int f=0;f<fps;f++)d=PerformanceMath046.Damp(d,1,10,1f/fps);
            Check(Math.Abs(d-1)<1e-3f,"damp converges at "+fps+" FPS");
        }
        float sx=0,sv=0;PerformanceMath046.Spring(ref sx,ref sv,4,12,.2f,.1f);
        Check(PerformanceMath046.Finite(sx)&&Math.Abs(sx)<20,"slow frame stays stable");
        Check(!PerformanceMath046.IsPop(10,1f/60)&&PerformanceMath046.IsPop(60,1f/60)&&!PerformanceMath046.IsPop(float.NaN,1f/60),"pop detector");
        Console.WriteLine("Build 046 performance math: lean, blend, settle spring and pop detector checks passed.");
    }
    static void Main(){Syntax();Arsenal();RoadRuntime.Check();Signal();Textures();PerformanceMath();LookMath();}
}


