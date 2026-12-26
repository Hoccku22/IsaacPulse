using System;
using System.Collections.Generic;
using System.IO;

namespace IsaacPulse {
class Settings {
    public volatile int Master=82, Shots=70, Bosses=100, Rooms=82, Items=80, Force=4;
    public volatile bool Light=true, Rumble=false, Enabled=true;
    public static string FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.ini");
    public void Read(){
        if(!File.Exists(FileName))return;
        foreach(var line in File.ReadAllLines(FileName)){
            var a=line.Split('='); int x;
            if(a.Length!=2||!int.TryParse(a[1],out x))continue;
            x=Math.Min(100,Math.Max(0,x));
            switch(a[0]){
                case "Master": Master=x; break; case "Shots":Shots=x;break;
                case "Bosses":Bosses=x;break;case "Rooms":Rooms=x;break;case "Items":Items=x;break;
                case "Force":Force=Math.Min(7,x);break;
                case "Light":Light=x!=0;break;case "Rumble":Rumble=x!=0;break;
            }
        }
    }
    public void Save(){
        File.WriteAllLines(FileName,new[]{"Master="+Master,"Shots="+Shots,"Bosses="+Bosses,"Rooms="+Rooms,
            "Items="+Items,"Force="+Force,"Light="+(Light?1:0),"Rumble="+(Rumble?1:0)});
    }
}
class Pattern {
    public override string ToString(){return Title;}
    public string Name,Title,Shape;
    public int Group,Priority,Power,Weight,Color;
    public int Length {get{return Shape.Length*25;}}
    public static Dictionary<string,Pattern> All=new Dictionary<string,Pattern>();
    static void Add(string name,string title,int power,int weight,string shape){
        if(shape==null)shape=Contours.Data[name];
        All.Add(name,new Pattern{Name=name,Title=title,Shape=shape,Power=power,Weight=weight,Group=g,Priority=p,Color=Lighting.Tint(name,c)});
    }
    static int g,p,c;
    static Pattern(){
        // Each hexadecimal digit is one 25 ms step. Weight controls the large motor balance.
        g=1;p=1;c=0x65D9FF;
        Add("shot","Слеза",62,10,"f6");
        Add("laser","Лазер",78,22,"fb769");
        Add("ring","Tech X",98,36,"4bf827c4");
        Add("brim","Brimstone",137,64,"6cfaac99b9796854");
        Add("knife","Нож",112,35,"38ff51");
        Add("swing","Удар меча",93,56,"24cf82");
        g=0;p=3;c=0x68D8D5;
        Add("lt","Нажатие L2",72,83,"f53");
        Add("rt","Нажатие R2",65,13,"d6");
        Add("bomb","Установка бомбы",116,72,"fe501004000300030003");
        p=8;c=0xFF7428;
        Add("blast","Взрыв",224,84,"fffec9976408521");
        p=9;c=0xFF193A;
        Add("damage","Получение урона",212,71,"fffa5100b9532");
        p=2;
        Add("heart","Полсердца",95,90,"fa510008621");
        g=2;p=7;c=0xFF376A;
        Add("laugh","Смех Мамы",172,43,null);
        Add("echo","Приглушённый смех",174,62,null);
        Add("call","Мама зовёт Айзека",166,48,null);
        Add("muffle","Голос издалека",139,71,null);
        Add("mother","Mother · смех",165,74,"58dd951007ed932008fd741005bb8310005cb876542");
        Add("forsaken","The Forsaken · смех",147,28,"4ce921006d831007fb5210004afa6531");
        Add("brownie","Brownie · смех",134,47,"5fb207d815fb306b7421");
        p=6;c=0xBC53F0;
        Add("steps","Шаги Мамы",120,80,"fb6200000000c9431");
        Add("hand","Появление руки",129,77,"35bfa641");
        Add("grab","Захват",170,75,"ffbce842");
        Add("shadow","Тень Мамы",149,76,"12233344466667889bbcdfb52");
        Add("dash","Рывок",147,43,"148cffc752");
        Add("charge","Заряд атаки",132,45,"11222334456789abcdeff7");
        Add("beam","Луч босса",175,60,"efeddcbc9acaca97431");
        Add("hush","Hush · рёв",163,86,"234689aabdfedccba988778969745321");
        Add("static","Dogma · помехи",160,32,"c05609f5437ae0b930b6d84f2");
        Add("beast","The Beast · рёв",189,85,"4aeeffddaababbbacefedb98543321");
        Add("scream","Крик",147,26,"48beffedbbac8531");
        Add("gold","Ultra Greed · дождь монет",129,33,"f305b1d083f40a473b025");
        Add("roar","Рёв босса",145,69,"37adfdecc98665321");
        Add("gurgle","Булькающий рёв",162,56,null);
        Add("satan","Появление Сатаны",172,85,null);
        Add("stomp","Топот Сатаны",178,87,null);
        Add("pound","Удар о землю",174,86,null);
        Add("slam","Тяжёлый удар",185,89,"fffca7654321");
        p=5;c=0xEF2548;
        Add("intro","Босс · встреча",141,77,"4cfa7310000038efca7421");
        Add("phase","Босс · 50% и 20% HP",124,64,"fa5100a85006a62");
        p=8;c=0xFFBA46;
        Add("boss","Босс · победа",181,70,"fec75200008dd9400005bffc9632");
        g=3;p=2;c=0x6E98CE;
        Add("leave","Выход",73,74,"e83");
        Add("room","Вход",74,38,"39f6");
        Add("start","Начало забега",88,52,"8d930007fa4");
        Add("clear","Зачистка",98,42,"f840008ec51");
        p=4;c=0xD295FF;
        Add("secret","Секретная комната",105,58,"396004a9006cf84");
        Add("planet","Планетарий",103,47,"124677543200023689b865321");
        Add("shop","Магазин",87,23,"f4008b3");
        Add("curse","Проклятая комната",112,78,"bb410d72");
        Add("arena","Арена",128,70,"f8200f8200ea53");
        Add("trapdoor","Люк",117,75,"fdda8654231");
        Add("floor","Смена этажа",144,82,"368cfdb97432100007fc843");
        c=0xFFA828; Add("treasure","Сокровищница",107,27,"b4107b62005efa5");
        c=0xFFEAC2; Add("angel","Комната Ангела",109,33,"235799631003589cb76421");
        c=0xCA1021; Add("devil","Комната Дьявола",133,88,"bba97431000fdb97431");
        g=4;p=3;c=0xFFD04B;
        Add("coin","Монета",76,12,"f507");
        Add("key","Ключ",91,36,"fa204b3");
        Add("ammo","Подбор бомбы",96,69,"fa50651");
        Add("battery","Заряд активки",72,31,"359c7");
        Add("heal","Лечение",101,60,"d841005cf942");
        p=5;
        Add("item","Артефакт",130,47,"e82006d930005bfda4");
        Add("active","Активный предмет",118,65,"6fd840006a52");
        Add("card","Карта",108,38,"fc40059d6");
        Add("pill","Пилюля",104,45,"37ca753007b53");
        g=0;p=10;c=0xA60D25;
        Add("death","Гибель",174,88,"fffedba9865432100000b9754210000054321");
        c=0xFFF0A3; Add("win","Финал",170,60,"ab940005cd84100069eeffddcba96532");
    }
}
class Voice {
    public Pattern P;
    public long Start;
    public int Gain,Pan;
}
struct Frame {
    public int A,B,Peak,Color,L,R,HzL,HzR;
    public bool LightOnly;
}
class Mixer {
    public readonly Lighting Lights=new Lighting();
    public void Clear(){Voices.Clear();Lights.Clear();}
    public List<Voice> Voices=new List<Voice>();
    public Settings Config;
    public Mixer(Settings config){Config=config;}
    public void Add(string name,long time,int gain,int pan,bool demo=false){
        Pattern p;
        if(!Pattern.All.TryGetValue(name,out p))return;
        // Repentance+ sometimes flushes both door messages in one log write.
        if((p.Group==3 && name!="leave" && name!="floor") || name=="intro"){
            var exit=Voices.Find(v=>v.P.Name=="leave");
            if(exit!=null && Config.Rooms>0)time=Math.Max(time,exit.Start+100);
        }
        if(name=="leave"||name=="floor"||name=="death"||name=="win"||name=="start")Clear();
        Lights.Fire(p,time,demo);
        if(name=="room"||name=="intro") Voices.RemoveAll(v=>v.P.Group==2 && v.P.Name!="intro" && v.Start<time-150);
        Voices.RemoveAll(v=>v.P==p || (v.P.Group==1 && p.Group==1));
        if(Voices.Count>=14)Voices.RemoveAt(0);
        Voices.Add(new Voice{P=p,Start=time,Gain=gain,Pan=pan});
    }
    static int Cap(double d){return (int)Math.Min(235,Math.Max(0,Math.Round(d)));}
    public Frame Mix(long time){
        var result=new Frame{Color=Lights.At(time)};
        int top=-1,force=Config.Force;
        double a=0,b=0,peak=0;
        for(int i=Voices.Count-1;i>=0;i--){
            var v=Voices[i]; var p=v.P;
            int ms=(int)(time-v.Start);
            if(ms<0)continue;
            if(ms>=p.Length){Voices.RemoveAt(i);continue;}
            int gain=p.Group==1?Config.Shots:p.Group==2?Config.Bosses:p.Group==3?Config.Rooms:p.Group==4?Config.Items:100;
            if(gain==0)continue;
            int nibble="0123456789abcdef".IndexOf(p.Shape[ms/25]);
            double value=p.Power*(nibble/15.0)*(gain/100.0)*(v.Gain/100.0);
            if(value<1)continue;
            if(p.Priority>top){
                if(p.Priority-top>=2){a*=.28;b*=.28;peak*=.28;}
                top=p.Priority;
            }
            if(top-p.Priority>=2)value*=.28;
            double left=value*(.26+.0074*p.Weight)*(1-Math.Max(0,v.Pan)*.007);
            double right=value*(1-.0074*p.Weight)*(1+Math.Min(0,v.Pan)*.007);
            a=Math.Max(a,left)+.14*Math.Min(a,left); b=Math.Max(b,right)+.14*Math.Min(b,right);
            peak=Math.Max(peak,value)+.10*Math.Min(peak,value);
            if(force==0)continue;
            if((p.Name=="laugh"||p.Name=="echo"||p.Name=="mother"||p.Name=="forsaken"||p.Name=="brownie") && nibble>=7){
                result.L=Math.Max(result.L,Math.Min(6,1+force*nibble/17));result.HzL=29;
            }else if(p.Name=="bomb"||p.Name=="blast"||p.Name=="damage"||p.Name=="slam"||p.Name=="grab"){
                if(ms<150){result.L=force;result.HzL=20;}
            }
            if(p.Group==1 || p.Name=="beam" || p.Name=="charge"){
                result.R=p.Name=="shot"?Math.Max(1,force/2):force;
                result.HzR=p.Name=="brim"?35:p.Name=="shot"?48:27;
            }
        }
        double master=Config.Master/100.0;
        result.A=Cap(a*master);result.B=Cap(b*master);result.Peak=Cap(peak*master);
        return result;
    }
}
}
