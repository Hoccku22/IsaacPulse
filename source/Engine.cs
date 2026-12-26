using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace IsaacPulse {
class Tail {
    public static string Log=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "My Games","Binding of Isaac Repentance+","log.txt");
    long pos=-1;
    string fragment="";
    static readonly Regex line=new Regex(@"\[(IP2|IHX)\] ([a-z]+)(?: (\d{1,3}) (-?\d{1,3}))?\s*$",RegexOptions.CultureInvariant);
    public bool Found;
    public void Read(Action<string,int,int,bool> send){
        try {
            using(var f=new FileStream(Log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                Found=true;
                long end=f.Length;
                if(pos<0 || end-pos>262144){pos=end;fragment="";return;}
                if(end<pos){pos=0;fragment="";}
                if(end==pos)return;
                f.Position=pos;byte[] data=new byte[end-pos];
                int n=f.Read(data,0,data.Length);pos+=n;
                string[] lines=(fragment+Encoding.ASCII.GetString(data,0,n)).Split('\n');
                fragment=lines[lines.Length-1];
                if(fragment.Length>2048)fragment="";
                for(int i=0;i<lines.Length-1;i++){
                    var row=lines[i];
                    if(row.Contains("] Starting room transition (type ")){send("leave",100,0,false);continue;}
                    var m=line.Match(row);
                    if(!m.Success || !row.Contains("Lua Debug: ["))continue;
                    bool old=m.Groups[1].Value=="IHX";
                    if(!old&&!m.Groups[3].Success)continue;
                    int gain=old?100:int.Parse(m.Groups[3].Value);
                    int pan=old?0:int.Parse(m.Groups[4].Value);
                    if(gain<=150 && Math.Abs(pan)<=100)send(m.Groups[2].Value,gain,pan,old);
                }
            }
        }catch(IOException){Found=false;pos=-1;fragment="";}
        catch(UnauthorizedAccessException){Found=false;pos=-1;fragment="";}
    }
}
class Engine {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int x);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int x);
    static int cachedPid;
    static bool isIsaac;
    public static bool Focus(){
        int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
        if(cachedPid!=pid){
            cachedPid=pid;isIsaac=false;
            try{using(var p=Process.GetProcessById(pid))isIsaac=p.ProcessName.Equals("isaac-ng",StringComparison.OrdinalIgnoreCase);}
            catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
        return isIsaac;
    }
    public volatile bool Stop,Connected,InRun;
    public volatile int Peak,CurrentColor=-1;
    public volatile string State="Подключение к DSX…",Event="Нет событий",Info="Ожидание игры",Warning="";
    public string Demo;
    public readonly Settings S;
    readonly Mixer mixer;
    public Engine(Settings s){S=s;mixer=new Mixer(S);}
    readonly Tail tail=new Tail();
    long now,alive=-1,preview=-1,palette=-1;
    bool focused,legacy,roomData;
    void Receive(string key,int gain,int pan,bool old){
        if(key=="ready"||key=="pause"||key=="exit"){
            alive=-1;if(preview<=now)mixer.Clear();
            if(key!="pause"){roomData=false;mixer.Lights.Ambient=Lighting.Basement;}
            return;
        }
        bool leave=key=="leave";
        if(!leave && key!="live" && !Pattern.All.ContainsKey(key))return;
        if(!leave){
            legacy=old;alive=now+(old?5500:2450);
        }
        if(key=="live"){
            roomData=gain>=0 && gain<=30 && pan>=0;
            if(roomData)mixer.Lights.Ambient=Lighting.Room(gain,pan);
            return;
        }
        if(!roomData){
            // Older Lua builds only report special rooms on first visit.
            switch(key){
                case "shop":case "treasure":case "planet":case "secret":case "angel":
                case "devil":case "curse":case "arena":mixer.Lights.Ambient=Pattern.All[key].Color;break;
                case "start":case "room":case "floor":mixer.Lights.Ambient=Lighting.Basement;break;
            }
        }
        if(!focused||!S.Enabled||!Connected||key=="live"||(leave&&now>=alive))return;
        if(key=="death"||key=="win")alive=now+1200;
        Event=Pattern.All[key].Title;
        mixer.Add(key,now,gain,pan);
    }
    public void Run(){
        var clock=Stopwatch.StartNew();
        Dsx client=null;
        long retry=0,health=0,readAt=0,focusAt=0;
        bool active=false,hires=false;
        try {
            while(!Stop){
                now=clock.ElapsedMilliseconds;
                try {
                    if(now>=focusAt){
                        bool foreground=Focus();
                        if(foreground!=focused){
                            mixer.Clear();preview=palette=-1;
                            if(!foreground && client!=null && client.Changed)client.Reset();
                            if(foreground){tail.Read((k,g,p,o)=>{});alive=-1;}
                        }
                        focused=foreground;focusAt=now+35;
                    }
                    if(now>=readAt){
                        tail.Read(Receive);
                        readAt=now+(focused?9:120);
                    }
                    string demo=Interlocked.Exchange(ref Demo,null);
                    if(demo!=null){
                        if(palette>=0 && client!=null && client.Changed)client.Reset();
                        mixer.Clear();preview=palette=-1;
                        if(demo=="stop"){alive=-1;}
                        else if(demo=="palette" && Connected && S.Enabled && S.Light && !focused){
                            if(client.Changed)client.Reset();
                            palette=now;preview=now+1000*Lighting.Demo.Length;
                        }
                        else if(Connected&&S.Enabled&&!focused && Pattern.All.ContainsKey(demo)){
                            mixer.Add(demo,now,100,0,true);preview=now+Math.Max(950,Pattern.All[demo].Length+150);
                            if(demo=="lt")preview=now+5000;
                            Event=Pattern.All[demo].Title;
                        }
                    }
                    if(client==null && now>=retry && S.Enabled){
                        client=new Dsx();client.Connect(S);health=now+3000;
                        State=client.Description;Connected=true;Warning="";
                    }
                    if(client!=null && now>=health){
                        client.Verify();health=now+3000;
                    }
                    bool live=focused && now<alive;
                    InRun=live;
                    Info=!S.Enabled?"Отклик выключен":now<preview?"Проверка эффекта":!tail.Found?"Жду журнал Repentance+":
                        live?((legacy||!roomData)?"Жду данные комнаты · мод 2.1":"Забег • мод 2.1"):focused?"Ожидание забега или пауза":"Откройте игру и начните забег";
                    bool output=client!=null && S.Enabled && (live||now<preview);
                    if(output){
                        if(!hires)hires=timeBeginPeriod(1)==0;
                        var frame=mixer.Mix(now);
                        if(palette>=0 && now<preview){
                            int i=(int)((now-palette)/1000);
                            frame=new Frame{Color=Lighting.Demo[i],LightOnly=true};
                            Event=Lighting.Names[i]+"   /   "+(i+1)+" из "+Lighting.Demo.Length;
                        }
                        Peak=frame.Peak;
                        client.Update(frame,S,now);
                        CurrentColor=client.Led?frame.Color:-1;
                        State=client.Description;Warning=client.Notice;
                    }else{
                        Peak=0;CurrentColor=-1;palette=-1;
                        if(client!=null && client.Changed)client.Reset();
                        if(active)mixer.Clear();
                        if(hires){timeEndPeriod(1);hires=false;}
                        if(!S.Enabled&&client!=null){client.Dispose();client=null;Connected=false;State="Отключено";}
                    }
                    active=output;
                }catch(Exception e){
                    if(client!=null)client.Dispose();
                    State=e is SocketException?"В DSX включите Incoming UDP":e.Message;
                    client=null;Connected=false;retry=now+2500;
                    mixer.Clear();preview=palette=-1;active=false;CurrentColor=-1;
                }
                Thread.Sleep(active?4:focused?10:35);
            }
        }finally{
            if(hires)timeEndPeriod(1);
            if(client!=null)client.Dispose();
        }
    }
}
}
