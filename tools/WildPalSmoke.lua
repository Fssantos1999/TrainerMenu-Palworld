-- Run from the repository root with Lua 5.4. No game, requests or result files are opened.
local path = "ue4ss/TrainerWildPal/"
local allowed, blocked = {}, {}
for row in io.lines("src/TrainerMenu/Data/Catalogs/WildPalCatalog.tsv") do
    local id, kind = row:match("^([^\t]+)\t[^\t]*\t[^\t]*\t[^\t]*\t([^\t]+)\t")
    if id and id ~= "id" then
        local list = (kind == "Pal" or kind == "Evento") and allowed or blocked
        list[#list+1] = id
    end
end

local input, answer, current, tick
local now, calls, dispatched = 100, 0, 0
local function yes() return true end
local function no() return false end
local function value(x) return function() return x end end
local world = {IsValid=yes, GetAddress=value(1), NetDriver={IsValid=no}}
local player = {IsValid=yes, GetAddress=value(2), GetActorEnableCollision=yes,
    CharacterMovement={IsMovingOnGround=yes}, K2_GetActorLocation=value({X=0,Y=0,Z=0}),
    GetActorForwardVector=value({X=1,Y=0}), K2_GetActorRotation=value({Yaw=0})}
local pc = {IsValid=yes, GetWorld=value(world), GetAddress=value(3), K2_GetPawn=value(player), IsRiding=no}
local group = {A=7,B=2,C=1,D=3}
local actor = {IsValid=yes, GetAddress=value(4), GetWorld=value(world), K2_GetActorLocation=value({X=500,Y=0,Z=0})}
local function name(id)
    return {ToString=value(id=="BluePlatypus" and "Blueplatypus" or id)}
end
local param = {IsValid=yes, GetCharacterID=function() return name(current) end, GetLevel=value(10),
    SaveParameter={OwnerPlayerUId={A=0,B=0,C=0,D=0}}}
local utility = {IsValid=yes, GetLocalPlayerController=value(pc), GetPlayerCharacter=value(player),
    IsDead=no, GetIndividualCharacterParameterByActor=value(param), IsOtomo=no, IsBaseCampPal=no}
local spawner = {IsValid=yes, GetWorld=value(world),
    K2_GetRootComponent=value(player), K2_GetActorLocation=actor.K2_GetActorLocation,
    GroupMap={[1]=group}, RequestCreateGroups=yes, FindCharacterByName=value(actor),
    SpawnMonster=function(_,_,data)
        assert(data.Level==10 and data.Group==1)
        dispatched=dispatched+1
    end}
world.SpawnActor=value(spawner)
local env = setmetatable({
    StaticFindObject=value(utility), FindAllOf=value({pc}), EFindName={}, FName=name,
    LoopAsync=function(_,fn) tick=fn end,
    ExecuteInGameThread=function(fn) calls=calls+1; fn() end,
    os={time=function() return now end}, print=function() end,
    io={
        lines=function() return io.lines(path.."species.txt") end,
        open=function(file,mode)
            if file:match("advanced.tsv$") then return io.open(path.."advanced.tsv","r") end
            if mode=="w" then return {close=yes,write=function(_,text) answer=text end} end
            return {close=yes,read=function() return input end}
        end
    }
},{__index=_G})
assert(loadfile(path.."Scripts/main.lua","t",env))()
local token=string.rep("a",32)
local function request(id)
    now=now+12
    current,answer=id,nil
    input=("wild6 1 2 %s 10 %d %s"):format(id,now+9,token)
    for i=1,35 do tick() end
end
for _,id in ipairs(blocked) do request(id); assert(calls==0, id) end
for index,id in ipairs(allowed) do
    request(id)
    assert(dispatched==index and answer==token.." ok "..id.." 10 500",id)
end
assert(#allowed==297 and #blocked==332)
spawner.GroupMap[1]={A=0,B=0,C=0,D=0}
request("SheepBall")
now=now+11
tick()
assert(answer==token.." group" and dispatched==#allowed)
print("Lua offline: 297 allowed, 332 blocked, Fuack case, single dispatch and zero group OK")

spawner.GroupMap[1]=group
local save=param.SaveParameter
save.Gender,save.IsRarePal,save.Rank=1,false,1
save.Talent_HP,save.Talent_Melee,save.Talent_Shot,save.Talent_Defense=1,2,3,4
local function array()
    return {ForEach=function(self,fn) for i,v in ipairs(self) do fn(i,{get=value(v)}) end end}
end
save.PassiveSkillList,save.EquipWaza=array(),array()
function param:RemovePassiveSkill(skill)
    for i,v in ipairs(save.PassiveSkillList) do
        if v:ToString()==skill:ToString() then table.remove(save.PassiveSkillList,i); return end
    end
end
function param:AddPassiveSkill(skill) table.insert(save.PassiveSkillList,skill) end
function param:ClearEquipWaza() save.EquipWaza=array() end
function param:AddEquipWaza(id) table.insert(save.EquipWaza,id) end
local function advanced(options,expected)
    now=now+12
    current,answer="SheepBall",nil
    input=("wild8 1 2 SheepBall 10 %d %s %s"):format(now+9,token,options)
    for _=1,35 do tick() end
    assert(answer==token.." "..expected,tostring(answer))
end
advanced("2 1 0 4 100 99 98 97 0 Rare,CraftSpeed_up2 10,11,12","ok SheepBall 10 500")
assert(save.Gender==2 and save.Rank==5 and save.IsRarePal and save.Talent_HP==100 and save.Talent_Defense==97)
assert(#save.PassiveSkillList==2 and #save.EquipWaza==3)
local before=dispatched
advanced("0 1 1 4 100 99 98 97 0 - -","invalid")
advanced("0 0 0 4 101 99 98 97 0 - -","invalid")
advanced("0 0 0 4 100 99 98 97 0 Rare,Rare -","invalid")
advanced("0 0 0 4 100 99 98 97 0 - 6","invalid")
advanced("0 0 0 4 100 99 98 97 0 - 3","invalid")
assert(before==dispatched)
local add=param.AddEquipWaza
function param:AddEquipWaza(id) if id~=18 then add(self,id) end end
advanced("1 0 0 1 25 25 25 25 0 CraftSpeed_up2 18","custom")
assert(save.Talent_HP==100 and save.Gender==2 and #save.PassiveSkillList==2 and #save.EquipWaza==3)
param.AddEquipWaza=add
function world:SpawnActor(_,target)
    spawner.K2_GetActorLocation=value(target)
    actor.K2_GetActorLocation=value(target)
    return spawner
end
for side=1,2 do
    advanced("0 0 0 -1 -1 -1 -1 -1 "..side.." - -","ok SheepBall 10 500")
    assert(actor:K2_GetActorLocation().Y*(side==1 and -1 or 1)>200)
end
function spawner:SpawnMonster(key,data)
    current=key:ToString()
    dispatched=dispatched+1
end
advanced("0 0 1 -1 -1 -1 -1 -1 0 - -","ok SheepBall 10 500")
assert(current=="BOSS_SheepBall")
print("Advanced profile, Alpha, passives, attacks, invalid skills and limits OK")

local destroyed=0
function spawner:K2_DestroyActor() destroyed=destroyed+1 end
local function begin()
    now=now+12
    current,answer="SheepBall",nil
    input=("wild8 1 2 SheepBall 10 %d %s 0 0 0 -1 75 -1 -1 -1 0 - -"):format(now+9,token)
    tick()
    assert(answer==nil)
end
local previous=dispatched
begin()
pc.IsRiding=yes
tick()
assert(dispatched==previous and answer==token.." ground" and destroyed==1,"mounted before dispatch")
pc.IsRiding=no
begin()
player.GetActorEnableCollision=no
tick()
assert(dispatched==previous and answer==token.." ground" and destroyed==2,"collision disabled")
player.GetActorEnableCollision=yes
begin()
pc.K2_GetPawn=value(actor)
tick()
assert(dispatched==previous and answer==token.." session" and destroyed==3,"pawn changed")
pc.K2_GetPawn=value(player)
begin()
input=nil
tick()
assert(dispatched==previous and answer==token.." session" and destroyed==4,"request cancelled")
begin()
tick()
local hp=save.Talent_HP
input=nil
for _=1,25 do tick() end
assert(dispatched==previous+1 and answer==token.." session" and destroyed==4 and save.Talent_HP==hp,
    "cancelled after dispatch, before applying profile")
begin()
tick()
save.OwnerPlayerUId.A=1
for _=1,25 do tick() end
assert(answer==token.." unknown" and save.Talent_HP==hp and destroyed==4,"claimed before customization")
save.OwnerPlayerUId.A=0
begin()
tick()
world.NetDriver.IsValid=yes
tick()
assert(answer==token.." session" and save.Talent_HP==hp and destroyed==4,"left solo session")
world.NetDriver.IsValid=no
print("Session changes, cancellation, ownership and spawner cleanup OK")

previous=dispatched
local other=string.rep("b",32)
input=("wild6 1 2 SheepBall 10 %d %s"):format(now+9,other)
tick()
assert(answer==other.." busy" and dispatched==previous,"cooldown silently dropped a request")
now=now+3
tick()
assert(dispatched==previous,"busy request replayed")
begin()
player.K2_GetActorLocation=value({X=30,Y=0,Z=0})
tick()
assert(answer==token.." ground" and dispatched==previous,"moved before dispatch")
player.K2_GetActorLocation=value({X=0,Y=0,Z=0})
begin()
now=now+10
tick()
assert(answer==token.." group" and dispatched==previous,"expired request dispatched")
print("Cooldown, movement and expiration OK")
