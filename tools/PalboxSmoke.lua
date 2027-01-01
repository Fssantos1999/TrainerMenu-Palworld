-- This test uses no game objects or real request files.
local script=assert(loadfile("ue4ss/TrainerPalbox/Scripts/main.lua"))
local contents,reply,tick,now,serial=nil,nil,nil,100,0
local oldOpen,oldTime=io.open,os.time
os.time=function() return now end
io.open=function(path,mode)
    if path:match("Scripts/main.lua$") then return {close=function() end} end
    if mode=="r" then return {close=function() end,read=function() return contents end} end
    return {close=function() end,write=function(_,s) reply=s end}
end
function ExecuteInGameThread(callback) callback() end
function LoopAsync(_,callback) tick=callback end
local function obj(addr,properties)
    local t=properties or {}
    t.GetAddress=function() return addr end
    t.IsValid=function() return true end
    t.IsA=function() return true end
    return t
end
local function id(n) return {A=0,B=0,C=0,D=n} end
local missing={IsValid=function() return false end}
local pos=0
local w=obj(101,{NetDriver=missing})
local player=obj(202,{GetActorEnableCollision=function() return true end,
    CharacterMovement={IsMovingOnGround=function() return true end},
    K2_GetActorLocation=function() return {X=pos,Y=0,Z=0} end})
local rides,overlay,allow,top=false,false,true,true
local pushes,trips=0,0
local pc=obj(303,{GetWorld=function() return w end,K2_GetPawn=function() return player end,
    GetPlayerUId=function() return id(1) end,IsRiding=function() return rides end,
    RequestFastTravel_ToServer=function(_,v) assert(v.D==5);trips=trips+1 end})
local param=obj(1,{GetCharacterID=function() return {ToString=function() return "SheepBall" end} end,
    SaveParameter={OwnerPlayerUId=id(1),Level=15,Rank=2,Talent_HP=80,Talent_Melee=70,
        Talent_Shot=10,Talent_Defense=20,IsFavoritePal=true}})
local slot=obj(1,{IsEmpty=function() return false end,IsLocked=function() return false end,
    GetHandle=function() return obj(1,{TryGetIndividualParameter=function() return param end}) end})
local storage=obj(1,{OwnerPlayerUId=id(1),SlotNumInPage=2,GetPageNum=function() return 3 end,
    GetSlot=function(_,page,n)
        assert(page==1)
        return n==0 and slot or obj(1,{IsEmpty=function() return true end})
    end})
local ps=obj(1,{PlayerUId=id(1),GuildBelongTo=obj(1,{GetId=function() return id(2) end}),
    GetPalStorage=function() return storage end})
local camp=obj(1,{LocationId=id(5),IsAvailable=function() return true end,
    GetGroupIdBelongTo=function() return id(2) end,GetId=function() return id(3) end,
    GetOwnerMapObjectInstanceId=function() return id(4) end,GetBaseCampName=function() return "Base Sul" end})
local point=obj(1,{ID=id(5),bIsAvailable=true,GetBaseCampId=function() return id(3) end,
    IsSameGuildWithPlayer=function(_,v) return allow and v.D==1 end,IsEnableFastTravel=function() return true end,
    GetLocation=function() return {X=9000,Y=0,Z=0} end})
local farCamp=setmetatable({LocationId=id(15), GetId=function() return id(13) end,
    GetOwnerMapObjectInstanceId=function() return id(14) end,GetBaseCampName=function() return "Base Norte" end},{__index=camp})
local farPoint=setmetatable({ID=id(15),GetBaseCampId=function() return id(13) end,
    GetLocation=function() return {X=30000,Y=0,Z=0} end},{__index=point})
local expectedBase=3
local hud=obj(1,{IsAnyOverlayUIActive=function() return overlay end,IsAnyFadeWidgetActive=function() return false end,
    Push=function(_,menu,params)
        assert(menu.path=="/Game/Pal/Blueprint/UI/PalStorage/WBP_PalStorageMenu.WBP_PalStorageMenu_C")
        assert(params.BaseCampId.D==expectedBase and params.OwnerMapObjectInstanceId.D==expectedBase+1)
        pushes=pushes+1
        return id(10)
    end,
    IsTopLayerUI=function(_,key) return top and key.D==10 end, GetWidget=function() return obj(1) end})
local util=obj(1,{GetLocalPlayerController=function() return pc end,GetLocalPlayerState=function() return ps end,
    GetPlayerCharacter=function() return player end, GetHUDService=function() return hud end,
    GetLocationManager=function() return obj(1,{GetLocationPoint=function(_,v)
        if v.D==15 then return farPoint end
        assert(v.D==5);return point end}) end,
    IsDead=function() return false end})
local loaded,loads=false,0
function LoadAsset(path)
    assert(path:match("WBP_PalStorageMenu_C$"))
    loaded=true
    loads=loads+1
end
function StaticFindObject(path)
    if path:match("WBP_PalStorageMenu_C$") and not loaded then return missing end
    if path=="/Script/Pal.Default__PalUtility" then return util end
    if path=="/Script/Pal.Default__PalHUDService" then
        return obj(1,{CreateDispatchParameterForK2Node=function(_,world,class)
            assert(world==w and class.path=="/Script/Pal.PalHUDDispatchParameter_PalBox")
            return obj(1)
        end})
    end
    return obj(1,{path=path})
end
function FindAllOf(name)
    if name=="PalPlayerController" then return {pc} end
    if name=="PalBaseCampModel" then return {farCamp,camp} end
    error(name)
end
script()
local base=string.rep("0",31).."3"
local function request(op,arg,expiration)
    serial=serial+1
    local token=string.format("%032x",serial)
    contents=string.format("box1 101 202 %s %s %d %s",op,arg or base,expiration or now+4,token)
    reply=nil
    tick()
    if reply then assert(reply:sub(1,32)==token);return reply:sub(34,-5) end
end
local far=string.rep("0",31).."d"
local list=request("bases","-")
assert(list:find("base "..base.." 90 0 Base Sul",1,true) and list:find("base "..far.." 300 0 Base Norte",1,true))
assert(request("page","1")=="page 1 3 2\npal 0 SheepBall 15 2 80 70 10 20 1 0")
assert(request("page","4")=="storage")
storage.OwnerPlayerUId=id(2)
assert(request("page","1")=="storage")
storage.OwnerPlayerUId=id(1)
assert(request("open",base,now-1)==nil and pushes==0)
allow=false
assert(request("open")=="base" and request("travel")=="base")
allow=true
w.NetDriver=obj(1)
assert(request("open")=="session" and request("travel")=="session")
w.NetDriver=missing
rides=true
assert(request("travel")=="ground")
rides=false
overlay=true
assert(request("open")=="busy")
overlay=false
assert(request("open","-")==nil and pushes==0 and loads==1)
tick()
assert(pushes==1)
tick();tick()
assert(reply:find(" opened\nend",1,true) and pushes==1)
top=false
assert(request("travel","-")==nil and trips==0)
assert(request("open")==nil)
tick()
now=now+6
tick()
assert(reply:find(" timeout\nend",1,true) and pushes==2)
assert(request("travel")==nil and trips==1)
tick()
assert(reply==nil)
pos=9000
tick();tick()
assert(reply:find(" arrived\nend",1,true) and trips==1)
assert(request("travel")=="near" and trips==1)
pos=0
assert(request("travel")==nil and trips==2)
w.NetDriver=obj(1)
tick()
assert(reply:find(" session\nend",1,true) and trips==2)
w.NetDriver=missing
top=true
expectedBase=13
assert(request("open",far)==nil)
tick()
assert(reply:find(" opened\nend",1,true) and pushes==3 and trips==2 and pos==0)
io.open,os.time=oldOpen,oldTime
print("Palbox mock OK: pages, ownership, safety, native menu, confirmation, stale requests and travel")
