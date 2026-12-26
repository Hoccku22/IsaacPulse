using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Web.Script.Serialization;

namespace IsaacPulse {
class Pad {
    public int Index {get;set;}
    public int DeviceType {get;set;}
    public int ConnectionType {get;set;}
    public bool IsSupportAT {get;set;}
    public bool IsSupportHaptics {get;set;}
    public bool IsSupportLightBar {get;set;}
    public bool IsSupportRumble {get;set;}
    public string MacAddress {get;set;}
}
class Issue {
    public string Code {get;set;}
    public string Message {get;set;}
    public int Instruction {get;set;}
}
class Reply {
    public Pad[] Devices {get;set;}
    public Issue[] Diagnostics {get;set;}
}
class Dsx:IDisposable {
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    UdpClient udp=new UdpClient();
    public Pad Pad;
    public string Notice="";
    public bool Changed;
    public bool Hd,Led,Triggers,Vibration;
    bool wantRumble,useLight;
    string left="",right="";
    int color=-1;
    long nextSound,nextLed,nextTrigger,refresh;
    public int Count,Errors;
    static int Port(){
        int n;
        try {
            var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DSX","DSX_UDP_PortNumber.txt");
            if(int.TryParse(File.ReadAllText(f),out n)&&n>0&&n<=65535)return n;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return 6969;
    }
    public Dsx(){udp.Client.ReceiveTimeout=155;udp.Connect(IPAddress.Loopback,Port());}
    static string Command(string type,string data){
        return "{\"Type\":\""+type+"\",\"Parameters\":["+data+"]}";
    }
    Reply Request(List<string> list){
        string msg="{\"Diagnostics\":true,\"ModId\":\"isaac-pulse\",\"AppId\":250900,\"Instructions\":["+string.Join(",",list)+"]}";
        byte[] bytes=Encoding.UTF8.GetBytes(msg);
        udp.Send(bytes,bytes.Length);
        IPEndPoint source=null;
        var reply=json.Deserialize<Reply>(Encoding.UTF8.GetString(udp.Receive(ref source)));
        if(reply==null || reply.Devices==null)throw new IOException("Обновите DSX до версии с Mod System");
        Count++;
        return reply;
    }
    static Pad Check(Reply r){
        if(r.Devices.Length!=1 || (r.Devices[0].DeviceType!=0 && r.Devices[0].DeviceType!=1))
            throw new IOException("В DSX нужен один подключённый DualSense");
        return r.Devices[0];
    }
    public void Connect(Settings s){
        Pad=Check(Request(new List<string>{Command("GetDSXStatus","")}));
        wantRumble=s.Rumble; useLight=s.Light;
        Hd=Pad.IsSupportHaptics && !wantRumble;
        Led=Pad.IsSupportLightBar && useLight;
        Triggers=Pad.IsSupportAT;
        Vibration=Hd||Pad.IsSupportRumble;
    }
    public void Verify(){
        var other=Check(Request(new List<string>{Command("GetDSXStatus","")}));
        if(other.Index!=Pad.Index||other.MacAddress!=Pad.MacAddress||other.ConnectionType!=Pad.ConnectionType||other.IsSupportHaptics!=Pad.IsSupportHaptics)
            throw new IOException("Геймпад изменился");
    }
    public string Description {
        get{return (Pad.DeviceType==1?"DualSense Edge":"DualSense")+"   /   "+(Pad.ConnectionType==0?"USB":"Bluetooth")+"   /   "+(Vibration?(Hd?"Haptics":"Rumble"):"без вибрации")+(Triggers?"   /   L2 + R2":"");}
    }
    public void Reset(){
        if(!Changed||Pad==null)return;
        var reply=Request(new List<string>{Command("ResetToUserSettings",Pad.Index.ToString())});
        if(reply.Diagnostics!=null && reply.Diagnostics.Length!=0)throw new IOException("Сброс DSX: "+reply.Diagnostics[0].Code);
        Changed=false;left=right="";color=-1;nextLed=nextTrigger=0;
    }
    public void Update(Frame f,Settings s,long t){
        if(s.Rumble!=wantRumble || s.Light!=useLight){
            Reset();Connect(s);
        }
        var batch=new List<string>();
        var id=Pad.Index+",";
        if(t>=refresh){color=-1;left=right="";refresh=t+8000;}
        if(!f.LightOnly && Triggers && t>=nextTrigger){
            int force=s.Force;
            string l=force==0?"0":f.L>0?"23,1,"+f.L+","+f.HzL:"22,2,6,"+force;
            string r=force==0?"0":f.R>0?"23,1,"+f.R+","+f.HzR:"21,3,"+Math.Max(1,force-2);
            if(l!=left){batch.Add(Command("TriggerUpdate",id+"1,"+l));left=l;}
            if(r!=right){batch.Add(Command("TriggerUpdate",id+"2,"+r));right=r;}
            nextTrigger=t+22;
        }
        if(Led && color!=f.Color && t>=nextLed){
            color=f.Color;nextLed=t+40;
            batch.Add(Command("RGBUpdate",id+(color>>16)+","+((color>>8)&255)+","+(color&255)+",255"));
        }
        // Short leases leave gaps silent. Keep one carrier to avoid restarting USB audio.
        if(Vibration && f.Peak>0 && t>=nextSound){
            if(Hd)batch.Add(Command("Haptics",id+"1,0,145,"+f.Peak+",34"));
            else batch.Add(Command("Rumble",id+f.A+","+f.B+",34"));
            nextSound=t+23;
        }
        if(batch.Count==0)return;
        Changed=true;
        var reply=Request(batch);
        if(reply.Diagnostics!=null)foreach(var e in reply.Diagnostics){
            string cmd=e.Instruction>=0&&e.Instruction<batch.Count?batch[e.Instruction]:"";
            if(e.Code=="RateLimited"){
                if(cmd.Contains("RGBUpdate")){color=-1;nextLed=t+90;}
                else nextSound=t+32;
                continue;
            }
            Errors++;
            Notice="DSX: "+e.Code;
            if(cmd.Contains("Haptics") && (e.Code=="Unsupported"||e.Code=="NotActivated") && Pad.IsSupportRumble){
                Hd=false;Notice+=" · включён Rumble";
            }else if(cmd.Contains("Haptics")||cmd.Contains("Rumble")){Vibration=false;Notice+=" · вибрация";}
            else if(cmd.Contains("TriggerUpdate")){Triggers=false;Notice+=" · курки";}
            else if(cmd.Contains("RGBUpdate")){Led=false;Notice+=" · подсветка";}
            else throw new IOException(Notice);
        }
        var other=Check(reply);
        if(other.Index!=Pad.Index||other.MacAddress!=Pad.MacAddress)throw new IOException("Сменился контроллер");
    }
    public void Dispose(){
        try{Reset();}catch(Exception){Notice="DSX не подтвердил сброс";}finally{udp.Close();}
    }
}
}
