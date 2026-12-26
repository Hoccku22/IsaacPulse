using System;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;

namespace IsaacPulse {
class Program {
    static void Assert(bool ok,string m){if(!ok)throw new Exception(m);}
    static void CheckColors(){
        var mix=new Mixer(new Settings{Items=0,Master=0});
        for(int i=1;i<=62;i++)Assert(Lighting.Room(1,i)>0,"Backdrop "+i);
        for(int i=2;i<=30;i++)Assert(Lighting.Room(i,4)>0,"Room "+i);
        Assert(Lighting.Room(1,1)==0xE98D80 && Lighting.Room(1,2)==0x787878,"Cellars");
        Assert(Lighting.Room(2,1)==Lighting.Shop && Lighting.Room(4,2)==Lighting.Treasure,"Shop/treasure");
        Assert(Lighting.Room(24,7)==Lighting.Planet && Lighting.Room(7,24)==Lighting.Secret,"Special rooms");
        mix.Lights.Ambient=Lighting.Shop;
        mix.Add("coin",0,100,0);
        Assert(mix.Mix(310).Color==0xFFEF00,"Coin hold independent of rumble");
        mix.Add("key",325,100,0);Assert(mix.Mix(340).Color==0xE4E4E4,"Key");
        mix.Add("ammo",350,100,0);Assert(mix.Mix(370).Color==0x3B3B3B,"Bomb pickup");
        mix.Add("damage",400,100,0);mix.Add("shot",405,100,0);mix.Add("coin",410,100,0);
        Assert(mix.Mix(600).Color==0xFF0000,"Damage priority");
        mix.Lights.Ambient=Lighting.Planet;
        int fade=mix.Mix(970).Color;
        Assert(fade!=Lighting.Damage && fade!=Lighting.Planet,"Fade");
        Assert(mix.Mix(1100).Color==Lighting.Planet,"Return to new room");
        mix.Add("shot",1200,100,0);Assert(mix.Mix(1205).Color==Lighting.Planet,"Steady during fire");
        mix.Add("coin",1220,100,0);mix.Clear();Assert(mix.Mix(1221).Color==Lighting.Planet,"Clear");
        Console.WriteLine("OK: 62 backdrops, room overrides, pickups, fade, damage priority and reset.");
    }
    static void SelfTest(){
        CheckColors();
        var s=new Settings();
        var mix=new Mixer(s);
        foreach(var p in Pattern.All.Values){
            mix.Voices.Clear();mix.Add(p.Name,0,150,-100);
            int peak=0;
            for(int t=0;t<p.Length;t+=5){
                Frame f=mix.Mix(t);
                peak=Math.Max(peak,f.Peak);
                Assert(f.Peak<=235 && f.A<=235 && f.B<=235 && f.L<=7 && f.R<=7,"Out of bounds: "+p.Name);
            }
            Assert(peak>0 && mix.Mix(p.Length).Peak==0,"Invalid envelope: "+p.Name);
            foreach(char c in p.Shape)Assert("0123456789abcdef".Contains(c.ToString()),"Invalid value");
        }
        mix.Add("laugh",0,100,0);
        int a=mix.Mix(300).Peak;
        mix.Add("shot",300,100,0);Assert(mix.Mix(300).Peak>=a,"Duck");
        mix.Add("damage",350,100,0);Assert(mix.Mix(350).Peak>140,"Damage");
        Assert(mix.Mix(1200).Peak>0,"Laugh lost");
        mix.Add("leave",1210,100,0);Assert(mix.Voices.Count==1,"Room reset");
        mix.Add("blast",1500,100,0);s.Master=0;s.Force=0;
        var silent=mix.Mix(1501);Assert(silent.Peak==0&&silent.L==0,"Mute");
        string old=Tail.Log;
        Tail.Log=Path.GetTempFileName();
        try{
            var results=new List<string>();
            Action<string,int,int,bool> recv=(k,g,pan,legacy)=>results.Add(k);
            var tail=new Tail();
            File.WriteAllText(Tail.Log,"[INFO] - Lua Debug: [IHX] shot\n");
            tail.Read(recv);Assert(results.Count==0,"Replayed");
            File.AppendAllText(Tail.Log,"[INFO] - Lua Debug: [IP2] laugh 100");
            tail.Read(recv);Assert(results.Count==0,"Partial");
            File.AppendAllText(Tail.Log," -8\r\n[INFO] - [Frame 15] Starting room transition (type 0) \r\n[INFO] - Lua Debug: [IP2] blast 151 0\n");
            tail.Read(recv);tail.Read(recv);
            File.WriteAllText(Tail.Log,"[INFO] - Lua Debug: [IHX] room\n");tail.Read(recv);
            Assert(string.Join(",",results)=="laugh,leave,room","Tail: "+string.Join(",",results));
        }finally{File.Delete(Tail.Log);Tail.Log=old;}
        Console.WriteLine("OK: "+Pattern.All.Count+" envelopes, gain, triggers, priorities, release, split lines, rotation, legacy.");
    }
    static void Check(bool output){
        var s=new Settings();s.Master=24;s.Force=2;
        using(var d=new Dsx()){
            d.Connect(s);d.Verify();
            Console.WriteLine(d.Description+" LED="+d.Led+" log="+File.Exists(Tail.Log));
            if(!output)return;
            if(Engine.Focus()){Console.WriteLine("Game focused, preview skipped.");return;}
            var mix=new Mixer(s);mix.Add("laugh",0,100,0);mix.Add("laser",0,100,0);
            Stopwatch watch=Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<475){
                if(Engine.Focus())break;
                long t=watch.ElapsedMilliseconds;d.Update(mix.Mix(t),s,t);Thread.Sleep(5);
            }
            d.Reset();Console.WriteLine("Replies="+d.Count+" errors="+d.Errors+" reset="+!d.Changed+" "+d.Notice);
            Assert(d.Errors==0,"DSX diagnostic");
        }
    }
    [STAThread] static int Main(string[] args){
        bool first;
        using(var mutex=new Mutex(true,@"Local\IsaacPulseBridge2",out first)){
            try{
                if(args.Length>0 && args[0]=="--selftest"){SelfTest();return 0;}
                if(!first){MessageBox.Show("Isaac Pulse уже запущен.","Isaac Pulse");return 1;}
                if(args.Length>0){Check(args[0]=="--testpad");return 0;}
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                var s=new Settings();s.Read();
                Application.Run(new Panel(s));return 0;
            }catch(Exception e){
                if(args.Length>0)Console.WriteLine(e.ToString());else MessageBox.Show(e.Message,"Isaac Pulse");
                return 1;
            }
        }
    }
}
}
