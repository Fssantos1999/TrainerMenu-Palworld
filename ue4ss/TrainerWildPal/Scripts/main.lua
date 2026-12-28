-- One request creates at most one wild actor. Never retry after dispatch.
local dir
for _, root in ipairs({"Mods/", "ue4ss/Mods/", "../Mods/"}) do
    local path = root .. "TrainerWildPal/"
    local f = io.open(path .. "species.txt", "r")
    if f then f:close(); dir = path; break end
end
assert(dir, "TrainerWildPal: missing species.txt")
local species = {}
for id in io.lines(dir.."species.txt") do species[id] = true end

local function read()
    local f = io.open(dir.."request.txt","r")
    if not f then return end
    local line = f:read("*l")
    f:close()
    return line
end

local function valid(o) return o and o:IsValid() end
local function same(o, id) return valid(o) and o:GetAddress() == id end
local function ownerless(g)
    return g and g.A == 0 and g.B == 0 and g.C == 0 and g.D == 0
end

local function groupId(spawner)
    local map=spawner.GroupMap
    local found
    local ok=pcall(function()
        map:ForEach(function(k,v)
            if k:get()==1 then
                local g=v:get()
                if g and not ownerless(g) then found={A=g.A,B=g.B,C=g.C,D=g.D} end
            end
        end)
    end)
    if not ok then
        local g=map[1]
        if g and g.A ~= nil and not ownerless(g) then found={A=g.A,B=g.B,C=g.C,D=g.D} end
    end
    if found and type(found.A)=="number" and type(found.B)=="number"
        and type(found.C)=="number" and type(found.D)=="number" then return found end
end

local function start(j)
    local u = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not valid(u) then return "session" end
    for _, pc in ipairs(FindAllOf("PalPlayerController") or {}) do
        local w = valid(pc) and pc:GetWorld()
        if same(w,j.world) and not w.NetDriver:IsValid()
            and same(u:GetLocalPlayerController(w),pc:GetAddress()) and same(pc:K2_GetPawn(),j.pawn) then
            local p = u:GetPlayerCharacter(w)
            if not same(p,j.pawn) or pc:IsRiding() or u:IsDead(p) or not p:GetActorEnableCollision()
                or not p.CharacterMovement:IsMovingOnGround() then return "ground" end
            local id = FName(j.id,EFindName.FNAME_Find)
            if id:ToString() ~= j.id then return "species" end
            local cls = StaticFindObject("/Game/Pal/Blueprint/Incident/Random/BP_PalRandomIncidentNPCSpawner.BP_PalRandomIncidentNPCSpawner_C")
            if not valid(cls) then return "session" end
            local origin = p:K2_GetActorLocation()
            local forward = p:GetActorForwardVector()
            local length = math.sqrt(forward.X^2 + forward.Y^2)
            if length < 0.95 then return "ground" end
            j.x,j.y,j.z = origin.X,origin.Y,origin.Z
            j.fx,j.fy = forward.X/length,forward.Y/length
            j.target={X=j.x+500*j.fx,Y=j.y+500*j.fy,Z=j.z}
            j.stage = "spawner"
            print("[TrainerWildPal] blueprint "..j.id.." level="..j.level.."\n")
            local spawner=w:SpawnActor(cls,j.target,{Pitch=0,Yaw=0,Roll=0})
            if not valid(spawner) or not same(spawner:GetWorld(),j.world) then return "spawner" end
            j.spawner=spawner
            if not valid(spawner:K2_GetRootComponent()) then return "spawner" end
            local at=spawner:K2_GetActorLocation()
            if (at.X-j.target.X)^2+(at.Y-j.target.Y)^2+(at.Z-j.target.Z)^2 > 4 then return "spawner" end
            print("[TrainerWildPal] scene root confirmed at 500 cm\n")
            j.name=id
            j.player=p
            j.yaw=p:K2_GetActorRotation().Yaw+180
            j.stage="group"
            spawner:RequestCreateGroups({{CharacterID=id,Group=1}})
            print("[TrainerWildPal] group requested\n")
            return
        end
    end
    return "session"
end

local verify
local function dispatch(j)
    local spawner=j.spawner
    if not valid(spawner) or not same(spawner:GetWorld(),j.world) or spawner:GetWorld().NetDriver:IsValid()
        or not same(j.player,j.pawn) then return "session" end
    local group=groupId(spawner)
    if not group then return end
    local pos=j.player:K2_GetActorLocation()
    if (pos.X-j.x)^2+(pos.Y-j.y)^2+(pos.Z-j.z)^2>25^2 then return "ground" end
    j.group=group
    print("[TrainerWildPal] group 1 ready\n")
    if j.probe then return "groupready" end
    local data={CharacterID={Key=j.name}, Level=j.level, Group=1, IsSquad=false,
        SpawnLocation={X=0,Y=0}, SpawnRadius=0, RotZ_Degree=j.yaw}
    j.stage="dispatch"
    print("[TrainerWildPal] dispatch with group 1\n")
    spawner:SpawnMonster(j.name,data,0,1)
    j.stage="verify"
    return verify(j)
end

verify=function(j)
    local u = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not valid(j.spawner) or not same(j.spawner:GetWorld(),j.world)
        or j.spawner:GetWorld().NetDriver:IsValid() then return "session" end
    local found=j.actor or j.spawner:FindCharacterByName(j.name)
    if not valid(found) or not same(found:GetWorld(),j.world) then return end
    j.actor=found
    local param=u:GetIndividualCharacterParameterByActor(found)
    if not valid(param) then return end
    if param:GetCharacterID():ToString() ~= j.id or param:GetLevel() ~= j.level
        or not ownerless(param.SaveParameter.OwnerPlayerUId) or u:IsOtomo(found)
        or u:IsBaseCampPal(found) then return "unknown" end
    local g=groupId(j.spawner)
    if not g or g.A~=j.group.A or g.B~=j.group.B or g.C~=j.group.C or g.D~=j.group.D then return end
    if j.confirmed then
        j.checks=j.checks+1
        if j.checks<20 then return end
        return j.confirmed
    end
    local loc=found:K2_GetActorLocation()
    local target=j.target
    if (loc.X-target.X)^2+(loc.Y-target.Y)^2 > 25^2 then
        if not found:K2_TeleportTo(target,found:K2_GetActorRotation()) then return "position" end
        loc=found:K2_GetActorLocation()
    end
    local dx,dy = loc.X-j.x,loc.Y-j.y
    local cm = math.floor(math.sqrt(dx*dx+dy*dy)+0.5)
    if dx*j.fx+dy*j.fy < 475 or math.abs(cm-500)>25 or math.abs(loc.Z-j.z)>250 then return "position" end
    j.checks=0
    j.confirmed="ok "..j.id.." "..j.level.." "..cm
end

local last, job, busy, cooldown = read(), nil, false, 0
LoopAsync(100,function()
    if busy then return false end
    if not job then
        local line = read()
        if not line or line == last then return false end
        last = line
        local probe=line:sub(1,6)=="probe "
        if not probe and line:sub(1,6)~="wild6 " then return false end
        local world,pawn,id,level,expiry,token = line:sub(7):match("^(%d+) (%d+) ([%w_]+) (%d+) (%d+) (%x+)$")
        local now = os.time()
        if not token or #token ~= 32 or not species[id] or tonumber(level)<1 or tonumber(level)>100
            or tonumber(expiry)<now or tonumber(expiry)>now+10 or now<cooldown then return false end
        job = {probe=probe,world=tonumber(world),pawn=tonumber(pawn),id=id,level=tonumber(level),
            expiry=tonumber(expiry),token=token,stage="session"}
    end
    busy=true
    ExecuteInGameThread(function()
        local j=job
        local ok, result=pcall(function()
            if os.time()>j.expiry then return j.stage=="group" and "group" or "timeout" end
            if read()~=last and j.stage~="verify" then return "session" end
            if j.stage == "group" then return dispatch(j) end
            if j.stage == "verify" then return verify(j) end
            cooldown=os.time()+2
            return start(j)
        end)
        if not ok then
            print("[TrainerWildPal] "..j.stage.." "..tostring(result).."\n")
            result=j.stage
        end
        if result then
            if (result=="groupready" or result=="group" or result=="spawner" or (result=="timeout" and j.stage=="group")) and valid(j.spawner) then
                pcall(function() j.spawner:K2_DestroyActor() end)
            end
            job=nil
            print("[TrainerWildPal] "..j.id.." "..j.level.." "..result.."\n")
            local f=io.open(dir.."result.txt","w")
            if f then f:write(j.token.." "..result); f:close() end
        end
        busy=false
    end)
    return false
end)
print("[TrainerWildPal] v6 ready\n")
