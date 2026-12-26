using System;
using System.Collections.Generic;

namespace IsaacPulse {
// RoomType and BackdropType indices from Repentance+ resources/scripts/enums.lua.
// Values are LED drive levels. Equal channels with different levels give two grays.
class Lighting {
    public const int Basement=0xE98D80, Cellar=0x787878, Shop=0xBE741F, Treasure=0xFFAD09,
        Planet=0x123CFF, Secret=0x262626, Coin=0xFFEF00, Key=0xE4E4E4, Ammo=0x3B3B3B,
        Damage=0xFF0000, Angel=0xBCEAFF, Devil=0x900316, Curse=0x762067, Arena=0xB4411A;

    static readonly int[] rooms={
        0,0,Shop,0xF200B7,Treasure,0x88081D,0xB63530,Secret,0x353535,0xE95395,
        Curse,Arena,0x855427,0x930A35,Devil,Angel,0x474747,0xB11D11,0xE3AF87,0x80675E,
        0xD79943,0xD92638,0x50371E,0x9E7031,Planet,0x6243BF,0x683CC0,0,0x125897,0x820834,0xC44324
    };
    static readonly int[] floors={
        // 0..9: null, Basement, Cellar, Burnt, Caves, Catacombs, Flooded, Depths, Necropolis, Dank
        0x686868,Basement,Cellar,0x794435,0x888684,0x908679,0x337F91,0x54545B,0x6B546E,0x394751,
        // 10..18: Womb through Mega Satan
        0xCF2841,0xA02330,0xC55647,0x2353A8,0x493264,0xBCD9F9,0x251A35,0xD29A46,0x730C1A,
        // 19..30: special backdrops
        0x855427,Shop,0xE3AF87,0x80675E,Secret,0xD92638,0xE95395,0xF200B7,0x125897,Shop,0x474747,0x930A35,
        // 31..39: Downpour, Mines, Mausoleum, Corpse, Planetarium and entrances
        0x297CA9,0xA25C2C,0x7446AE,0x5D7740,Planet,0x297CA9,0xA25C2C,0x7446AE,0x5D7740,
        // 40..48: Mausoleum/Corpse variations, Dross, Ashpit, Gehenna, Mortis
        0x61358A,0x9062BE,0x4F287E,0x677549,0x445C35,0x667033,0x907772,0xB73910,0x758464,
        // 49..62: Home and special arenas
        0xE4A97B,0xB4784D,0xCF8380,0x553836,0x413A44,0xB4C7DC,0x875330,0x7C3331,
        0xD33A0D,0x9D5923,0x826D5E,0x231A21,0xC44324,0x6242C5
    };
    public static int Room(int room,int floor){
        if(room>0 && room<rooms.Length && rooms[room]!=0)return rooms[room];
        return floor>=0 && floor<floors.Length?floors[floor]:floors[0];
    }
    static readonly Dictionary<string,int> overrides=new Dictionary<string,int>{
        {"damage",Damage},{"coin",Coin},{"key",Key},{"ammo",Ammo},{"heal",0xFF496E},
        {"battery",0x8DFF28},{"item",0xFFE18E},{"active",0x06EFC4},{"card",0xAB52FF},
        {"pill",0x16B7FF},{"bomb",0x77584B},{"blast",0xFF5400},{"heart",0xC60D24},
        {"shop",Shop},{"treasure",Treasure},{"planet",Planet},{"secret",Secret},{"devil",Devil},
        {"angel",Angel},{"curse",Curse},{"arena",Arena},{"gold",Coin},{"hush",0x188BFF},
        {"static",0xCCE7FF},{"beast",0xFF4008},{"satan",0xB20C1D},{"intro",0xB00724}
    };
    public static int Tint(string key,int fallback){
        int c;return overrides.TryGetValue(key,out c)?c:fallback;
    }

    public int Ambient=Basement;
    int flash,priority;
    long start=-10000;
    int hold;
    const int Fade=260;
    public void Clear(){start=-10000;priority=0;}
    public void Fire(Pattern p,long time,bool demo){
        if(!demo && (p.Group==3 || p.Group==1 || p.Name=="lt" || p.Name=="rt"))return;
        int order=p.Group==4?7:p.Group==2?4:p.Priority;
        if(p.Name=="damage")order=10;
        if(p.Name=="blast")order=6;
        if(time<start+hold && order<priority)return;
        flash=p.Color;priority=order;start=time;
        hold=p.Name=="damage"?440:p.Group==4?360:p.Group==3?550:Math.Max(170,Math.Min(620,p.Length));
    }
    static int Channel(int front,int back,int t){
        return ((front&255)*(Fade-t)+(back&255)*t+Fade/2)/Fade;
    }
    public int At(long time){
        long dt=time-start-hold;
        if(dt>=Fade || time<start)return Ambient;
        if(dt<=0)return flash;
        int t=(int)dt;
        return Channel(flash>>16,Ambient>>16,t)<<16 | Channel(flash>>8,Ambient>>8,t)<<8 | Channel(flash,Ambient,t);
    }

    public static readonly string[] Names={"Подвал","Погреб","Магазин","Сокровищница","Планетарий","Секретная комната","Монета","Ключ","Бомба","Урон"};
    public static readonly int[] Demo={Basement,Cellar,Shop,Treasure,Planet,Secret,Coin,Key,Ammo,Damage};
}
}
