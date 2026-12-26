-- Isaac Pulse / Repentance+ 2.1. No gameplay writes, RNG, file I/O or native modules.
local mod = RegisterMod("Isaac Pulse | DualSense", 1)
local game, sfx = Game(), SFXManager()
local E, S, R, W = EntityType, SoundEffect, RoomType, WeaponType
local running, paused, prev, last, playing, phases = false,false,nil,{},{},{}
local boss, hand, handAt, roomAt, lastLive, lastLaugh = false,false,nil,0,-100,-100
local function on(name, fn, filter)
    if filter then mod:AddCallback(ModCallbacks[name],fn,filter)
    else mod:AddCallback(ModCallbacks[name],fn) end
end
local function now() return game:GetFrameCount() end
local function emit(kind, gap, strength, pan)
    local f=now()
    if last[kind] and f>=last[kind] and f-last[kind]<(gap or 1) then return end
    last[kind]=f
    Isaac.DebugString(("[IP2] %s %d %d"):format(kind,math.floor(strength or 100),math.floor(pan or 0)))
end
local function player()
    if running and game:GetNumPlayers()>0 then return Isaac.GetPlayer(0) end
end
local function mine(entity)
    local p=player()
    return p and entity and entity:ToPlayer() and GetPtrHash(entity)==GetPtrHash(p)
end
local function owned(e) return mine(e.SpawnerEntity) or mine(e.Parent) end
local function spatial(name,e,range,gap)
    local p=player()
    if not p then return end
    local d=p.Position:Distance(e.Position)
    if d>range then return end
    emit(name,gap,110-82*d/range,math.max(-90,math.min(90,(e.Position.X-p.Position.X)*0.46)))
end

-- Poll only sound onsets. Never reset a playing voice just because the room changed.
local voices, heavy = {},{}
local function sounds(list,key,gap,names)
    for name in names:gmatch("%S+") do
        local id=S["SOUND_"..name]
        if id then list[#list+1]={id,key,gap} end
    end
end
sounds(voices,"laugh",25,"MOM_VOX_EVILLAUGH")
sounds(voices,"echo",25,"MOM_VOX_FILTERED_EVILLAUGH")
sounds(voices,"call",8,"MOM_VOX_ISAAC")
sounds(voices,"muffle",8,"MOM_VOX_FILTERED_ISAAC")
sounds(voices,"mother",22,"MOTHER_LAUGH")
sounds(voices,"forsaken",15,"THE_FORSAKEN_LAUGH")
sounds(voices,"brownie",12,"BROWNIE_LAUGH")
sounds(voices,"steps",7,"MOM_FOOTSTEPS")
sounds(voices,"shadow",12,"MOTHERSHADOW_APPEAR MOTHERSHADOW_INTRO MOTHERSHADOW_CHARGE_UP")
sounds(voices,"dash",6,"MOTHERSHADOW_DASH")
sounds(voices,"hand",10,"BIGHORN_HAND_APPEAR")
sounds(voices,"pound",10,"HELLBOSS_GROUNDPOUND")
sounds(voices,"slam",7,"FORESTBOSS_STOMPS MOTHER_FISTPOUND1 MOTHER_FISTPOUND2 MOTHER_FISTPOUND3 MOTHER_LAND_SMASH BUMBINO_PUNCH")
sounds(voices,"satan",32,"SATAN_APPEAR SATAN_RISE_UP")
sounds(voices,"stomp",10,"SATAN_STOMP")
sounds(voices,"charge",10,"SATAN_CHARGE_UP HUSH_CHARGE DOGMA_BRIMSTONE_CHARGE DOGMA_BLACKHOLE_CHARGE BEAST_SUCTION_START MOTHER_SUCTION")
sounds(voices,"beam",10,"SATAN_BLAST DOGMA_BRIMSTONE_SHOOT DOGMA_LIGHT_RAY_FIRE DOGMA_BLACKHOLE_SHOOT BEAST_LASER MEGA_BLAST_START")
sounds(voices,"hush",16,"HUSH_ROAR HUSH_GROWL HUSH_LOW_ROAR")
sounds(voices,"static",14,"DOGMA_APPEAR_SCREAM DOGMA_SCREAM DOGMA_TV_BREAK DOGMA_JACOBS_ZAP")
sounds(voices,"beast",18,"BEAST_GHOST_ROAR BEAST_GROWL BEAST_GRUMBLE BEAST_INTRO_SCREAM BEAST_FIRE_BARF BEAST_SURFACE_GROWL")
sounds(voices,"scream",12,"SIREN_SCREAM SIREN_SCREAM_ATTACK THE_FORSAKEN_SCREAM ULTRA_GREED_DEATH_SCREAM ISAAC_ROAR")
sounds(voices,"gold",12,"ULTRA_GREED_COINS_FALLING ULTRA_GREED_SLOT_STOP ULTRA_GREED_TURN_GOLD_1")
sounds(voices,"swing",4,"SWORD_SPIN KNIFE_PULL")
sounds(voices,"trapdoor",12,"TRAP_DOOR_LEVEL HEAVENS_DOOR_ENTER PORTAL_ENTITY_ENTER")
sounds(heavy,"gurgle",18,"BOSS_GURGLE_ROAR")
sounds(heavy,"roar",12,"BOSS_LITE_ROAR BOSS_LITE_SLOPPY_ROAR MONSTER_ROAR_0 MONSTER_ROAR_1 MONSTER_ROAR_2 MONSTER_ROAR_3 GHOST_ROAR ULTRA_GREED_ROAR_1 ULTRA_GREED_ROAR_2 HAUNT_ROAR LARRY_JR_ROAR HOLLOW_ROAR CARRION_QUEEN_ROAR")
sounds(heavy,"dash",8,"HAUNT_CHARGE WAR_CHARGE FRAIL_CHARGE MOTHER_CHARGE1 MOTHER_CHARGE2")
local function poll(list)
    for i=1,#list do
        local a=list[i]
        local active=sfx:IsPlaying(a[1])
        if active and not playing[a[1]] then
            local k=a[2]
            if k=="laugh" or k=="echo" then
                handAt=nil
                if now()-lastLaugh>18 then emit(k,a[3]); lastLaugh=now() end
            else emit(k,a[3]) end
        end
        playing[a[1]]=active
    end
end
local special={
    [R.ROOM_TREASURE]="treasure",[R.ROOM_SHOP]="shop",[R.ROOM_DEVIL]="devil",
    [R.ROOM_ANGEL]="angel",[R.ROOM_SECRET]="secret",[R.ROOM_SUPERSECRET]="secret",
    [R.ROOM_ULTRASECRET]="secret",[R.ROOM_PLANETARIUM]="planet",
    [R.ROOM_CURSE]="curse",[R.ROOM_BOSSRUSH]="arena",[R.ROOM_CHALLENGE]="arena"
}
-- On live packets the two fields are room type and backdrop, not gain and pan.
-- Repeat for the companion when it reconnects, starts mid-room or regains focus.
local function live()
    local room=game:GetRoom()
    emit("live",0,room:GetType(),room:GetBackdropType())
    lastLive=now()
end
local function enter(first)
    roomAt=now()
    prev,phases,hand,handAt=nil,{},false,nil
    local room=game:GetRoom()
    live()
    boss=room:GetType()==R.ROOM_BOSS and not room:IsClear()
    if not first then
        local kind=boss and "intro" or (room:IsFirstVisit() and special[room:GetType()]) or "room"
        emit(kind,3,room:IsFirstVisit() and 100 or 64)
    end
end
on("MC_POST_GAME_STARTED",function()
    running,paused,last,playing=true,false,{},{}
    lastLive,lastLaugh=-100,-100
    enter(true); emit("start")
end)
on("MC_PRE_GAME_EXIT",function()
    if running then emit("exit") end
    running=false
end)
on("MC_PRE_MOD_UNLOAD",function(_,m)
    if m==mod and running then emit("exit"); running=false end
end)
on("MC_POST_GAME_END",function(_,lost)
    if running then emit(lost and "death" or "win") end
    running=false
end)
on("MC_POST_NEW_ROOM",function() if running then enter(false) end end)
on("MC_POST_NEW_LEVEL",function() if running then emit("floor") end end)
on("MC_POST_RENDER",function()
    if running and game:IsPaused()~=paused then
        paused=game:IsPaused()
        if paused then emit("pause",0) else live() end
    end
end)
on("MC_POST_FIRE_TEAR",function(_,t)
    if not owned(t) then return end
    local dmg=math.max(1,t.CollisionDamage or 1)
    local amount=math.min(145,65+9*dmg)
    if last.shot and now()-last.shot<5 then amount=amount*0.68 end
    emit("shot",2,amount,math.max(-75,math.min(75,t.Velocity.X*6)))
end)
on("MC_POST_LASER_INIT",function(_,l)
    if not owned(l) then return end
    local p=player()
    if p:HasWeaponType(W.WEAPON_BRIMSTONE) then emit("brim",8)
    elseif p:HasWeaponType(W.WEAPON_TECH_X) then emit("ring",4)
    else emit("laser",3) end
end)
on("MC_POST_KNIFE_UPDATE",function(_,k)
    if owned(k) and k:IsFlying() and k:GetKnifeDistance()>0 then
        if not last.blade or now()-last.blade>4 then emit("knife",6) end
        last.blade=now()
    end
end)
on("MC_POST_BOMB_INIT",function(_,b)
    if owned(b) then emit("bomb",4) end
end)
on("MC_POST_EFFECT_INIT",function(_,e) spatial("blast",e,460,3) end,EffectVariant.BOMB_EXPLOSION)
on("MC_POST_EFFECT_INIT",function(_,e) spatial("slam",e,500,7) end,EffectVariant.MOM_FOOT_STOMP)
on("MC_ENTITY_TAKE_DMG",function(_,e,n,flags,src)
    if n<=0 or not mine(e) or (flags & DamageFlag.DAMAGE_FAKE)~=0 then return end
    local x=src and src.Entity and src.Entity.Position.X or e.Position.X
    emit("damage",7,n>=2 and 115 or 92,math.max(-80,math.min(80,(x-e.Position.X)*2)))
end,E.ENTITY_PLAYER)
on("MC_USE_ITEM",function(_,_,_,p) if mine(p) then emit("active",6) end end)
on("MC_USE_CARD",function(_,_,p) if mine(p) then emit("card",5) end end)
on("MC_USE_PILL",function(_,_,p) if mine(p) then emit("pill",5) end end)
on("MC_PRE_SPAWN_CLEAN_AWARD",function()
    if running then emit(boss and "boss" or "clear",15) end
end)
on("MC_NPC_UPDATE",function(_,n)
    if not running then return end
    if n.Type==E.ENTITY_MOMS_HAND or n.Type==E.ENTITY_MOMS_DEAD_HAND then
        if not hand and not n:HasEntityFlags(EntityFlag.FLAG_FRIENDLY) then
            hand=true
            if now()-lastLaugh>25 then handAt=now()+5 end
        end
        if n:GetSprite():IsEventTriggered("Land") or n:GetSprite():IsEventTriggered("Grab") then
            spatial("grab",n,350,9)
        end
    end
    if not n:IsBoss() or n:HasEntityFlags(EntityFlag.FLAG_FRIENDLY) or n.MaxHitPoints<=0 then return end
    if not boss then boss=true; emit("intro",24) end
    local id=n.InitSeed
    local fraction=n.HitPoints/n.MaxHitPoints
    local tier=fraction>0.5 and 2 or (fraction>0.20 and 1 or 0)
    if phases[id] and tier<phases[id] and fraction>0 then emit("phase",35) end
    phases[id]=tier
end)
on("MC_POST_UPDATE",function()
    local p=player()
    if not p then return end
    local f=now()
    if f<lastLive or f-lastLive>=24 then live() end
    poll(voices)
    if boss then poll(heavy) end
    if handAt and f>=handAt then
        handAt=nil
        if f-lastLaugh>25 then emit("laugh",25,82); lastLaugh=f end
    end
    if Input.IsActionTriggered(ButtonAction.ACTION_MENULT,p.ControllerIndex) then emit("lt",4) end
    if Input.IsActionTriggered(ButtonAction.ACTION_MENURT,p.ControllerIndex) then emit("rt",4) end
    local cur={coins=p:GetNumCoins(),keys=p:GetNumKeys(),bombs=p:GetNumBombs(),
        items=p:GetCollectibleCount(),hp=p:GetHearts()+p:GetSoulHearts()+p:GetBoneHearts()*2,
        charge=p:GetActiveCharge()}
    if prev then
        if cur.items>prev.items then emit("item",7) end
        if cur.coins>prev.coins then emit("coin",2) end
        if cur.keys>prev.keys then emit("key",3) end
        if cur.bombs>prev.bombs then emit("ammo",3) end
        if cur.hp>prev.hp then emit("heal",6) end
        if cur.charge>prev.charge and cur.items==prev.items then emit("battery",7) end
    end
    if cur.hp>0 and cur.hp<=1 and not game:GetRoom():IsClear() and f-roomAt>30 then emit("heart",63,68) end
    prev=cur
end)
Isaac.DebugString("[IP2] ready 100 0")
