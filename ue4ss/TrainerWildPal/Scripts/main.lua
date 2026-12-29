-- One request creates at most one wild actor. Never retry after dispatch.
local dir
for _, root in ipairs({"Mods/", "ue4ss/Mods/", "../Mods/"}) do
    local path = root .. "TrainerWildPal/"
    local f = io.open(path .. "species.txt", "r")
    if f then f:close(); dir = path; break end
end
assert(dir, "TrainerWildPal: missing species.txt")
local species = {}
for id in io.lines(dir.."species.txt") do species[id:gsub("\r$", "")] = true end

-- FName may preserve the spelling of the tribe enum instead of the table row.
local function matchesId(name,id)
    return name:ToString():lower()==id:lower()
end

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

local rules={alpha={},passive={},attack={}}
local cfg=io.open(dir.."advanced.tsv","r")
if cfg then
    for line in cfg:lines() do
        local kind,key,value=line:match("^([a-z]+)%s+([%w_]+)%s+([%w_]+)%s*$")
        if rules[kind] then rules[kind][key]=value end
    end
    cfg:close()
end

local function list(text,limit,allowed,id)
    if text=="-" then return {} end
    local result,seen={},{}
    for key in text:gmatch("[^,]+") do
        if #result>=limit or seen[key] or (allowed[key]~="any" and allowed[key]~=id) then return end
        seen[key]=true
        result[#result+1]=key
    end
    if #result>0 and table.concat(result,",")==text then return result end
end

local function parseOptions(id,text)
    local fields={}
    for value in text:gmatch("%S+") do fields[#fields+1]=value end
    if #fields~=11 or not rules.alpha[id] then return end
    for i,limit in ipairs({2,1,1,4,100,100,100,100,2}) do
        local n=tonumber(fields[i])
        if not n or n%1~=0 or n>limit or n<((i>=4 and i<=8) and -1 or 0) then return end
        fields[i]=n
    end
    local traits=list(fields[10],4,rules.passive,id)
    local skills=list(fields[11],3,rules.attack,id)
    if not traits or not skills or (fields[3]==1 and (fields[2]==1 or fields[9]~=0)) then return end
    local opts={traits=traits,skills=skills,side=fields[9],values={}}
    if fields[3]==1 then opts.alpha=rules.alpha[id] end
    if fields[1]>0 then opts.values.Gender=fields[1] end
    if fields[2]==1 then opts.values.IsRarePal=true end
    if fields[4]>=0 then opts.values.Rank=fields[4]+1 end
    for i,field in ipairs({"Talent_HP","Talent_Melee","Talent_Shot","Talent_Defense"}) do
        if fields[i+4]>=0 then opts.values[field]=fields[i+4] end
    end
    return opts
end

local function contents(array,names)
    local items={}
    array:ForEach(function(_,item)
        local value=item:get()
        items[#items+1]=names and value:ToString() or tostring(value)
    end)
    return items
end

local function setList(param,names,items)
    if names then
        local none=FName("None",EFindName.FNAME_Find)
        for _,id in ipairs(contents(param.SaveParameter.PassiveSkillList,true)) do
            param:RemovePassiveSkill(FName(id,EFindName.FNAME_Find))
        end
        for _,id in ipairs(items) do param:AddPassiveSkill(FName(id,EFindName.FNAME_Find),none) end
    else
        param:ClearEquipWaza()
        for _,id in ipairs(items) do param:AddEquipWaza(tonumber(id)) end
    end
end

local function checkOptions(param,opts)
    local save=param.SaveParameter
    for key,value in pairs(opts.values) do if save[key]~=value then return false end end
    if #opts.traits>0 then
        local actual=contents(save.PassiveSkillList,true)
        local wanted={table.unpack(opts.traits)}
        for i,k in ipairs(actual) do actual[i]=k:lower() end
        for i,k in ipairs(wanted) do wanted[i]=k:lower() end
        table.sort(actual)
        table.sort(wanted)
        if table.concat(actual,",")~=table.concat(wanted,",") then return false end
    end
    return #opts.skills==0 or table.concat(contents(save.EquipWaza,false),",")==table.concat(opts.skills,",")
end

-- Work only on the newly verified actor. Restore previous values if the game rejects the set.
local function customize(param,actor,opts)
    local old={}
    local save=param.SaveParameter
    for k in pairs(opts.values) do
        if save[k]==nil then return false end
        old[k]=save[k]
    end
    local traits=#opts.traits>0 and contents(save.PassiveSkillList,true)
    local skills=#opts.skills>0 and contents(save.EquipWaza,false)
    local function refresh()
        if not skills or not valid(actor.Controller) then return end
        local slot=actor.Controller.SkillSlot
        if valid(slot) and slot.IsEndInit and same(slot.SelfActor,actor:GetAddress()) then slot:OnChangeEquipWaza(param) end
    end
    local ok,confirmed=pcall(function()
        for key,value in pairs(opts.values) do save[key]=value end
        if traits then setList(param,true,opts.traits) end
        if skills then setList(param,false,opts.skills) end
        refresh()
        return checkOptions(param,opts)
    end)
    if ok and confirmed then return true end
    for k,v in pairs(old) do pcall(function() save[k]=v end) end
    if traits then pcall(setList,param,true,traits) end
    if skills then pcall(setList,param,false,skills); pcall(refresh) end
    return false
end

local function grounded(u,pc,p)
    return not pc:IsRiding() and not u:IsDead(p) and p:GetActorEnableCollision()
        and p.CharacterMovement:IsMovingOnGround()
end

local function session(j)
    local u = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not valid(u) or not valid(j.spawner) or not valid(j.pc) or not same(j.player,j.pawn) then return end
    local w=j.spawner:GetWorld()
    if same(w,j.world) and not w.NetDriver:IsValid() and same(j.pc:GetWorld(),j.world)
        and same(u:GetLocalPlayerController(w),j.pc:GetAddress()) and same(j.pc:K2_GetPawn(),j.pawn)
        and same(u:GetPlayerCharacter(w),j.pawn) then return u end
end

local function start(j)
    local u = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not valid(u) then return "session" end
    for _, pc in ipairs(FindAllOf("PalPlayerController") or {}) do
        local w = valid(pc) and pc:GetWorld()
        if same(w,j.world) and not w.NetDriver:IsValid()
            and same(u:GetLocalPlayerController(w),pc:GetAddress()) and same(pc:K2_GetPawn(),j.pawn) then
            local p = u:GetPlayerCharacter(w)
            if not same(p,j.pawn) or not grounded(u,pc,p) then return "ground" end
            j.actualId=(j.opts and j.opts.alpha) or j.id
            local id = FName(j.actualId,EFindName.FNAME_Find)
            if not matchesId(id,j.actualId) then return "species" end
            if j.opts then
                for _,key in ipairs(j.opts.traits) do
                    if not matchesId(FName(key,EFindName.FNAME_Find),key) then return "invalid" end
                end
            end
            local cls = StaticFindObject("/Game/Pal/Blueprint/Incident/Random/BP_PalRandomIncidentNPCSpawner.BP_PalRandomIncidentNPCSpawner_C")
            if not valid(cls) then return "session" end
            local origin = p:K2_GetActorLocation()
            local forward = p:GetActorForwardVector()
            local length = math.sqrt(forward.X^2 + forward.Y^2)
            if length < 0.95 then return "ground" end
            j.x,j.y,j.z = origin.X,origin.Y,origin.Z
            j.fx,j.fy = forward.X/length,forward.Y/length
            if j.opts and j.opts.side>0 then
                local a=math.rad(j.opts.side==1 and -36 or 36)
                j.fx,j.fy=j.fx*math.cos(a)-j.fy*math.sin(a),j.fx*math.sin(a)+j.fy*math.cos(a)
            end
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
            j.pc=pc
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
    local u=session(j)
    if not u then return "session" end
    if not grounded(u,j.pc,j.player) then return "ground" end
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
    -- A failure inside SpawnMonster may still leave a live encounter.
    j.dispatched=true
    spawner:SpawnMonster(j.name,data,0,1)
    j.stage="verify"
    return verify(j)
end

verify=function(j)
    local u=session(j)
    if not u then return "session" end
    local found=j.actor or j.spawner:FindCharacterByName(j.name)
    if not valid(found) or not same(found:GetWorld(),j.world) then return end
    j.actor=found
    local param=u:GetIndividualCharacterParameterByActor(found)
    if not valid(param) then return end
    if not matchesId(param:GetCharacterID(),j.actualId) or param:GetLevel() ~= j.level
        or not ownerless(param.SaveParameter.OwnerPlayerUId) or u:IsOtomo(found)
        or u:IsBaseCampPal(found) then return "unknown" end
    local g=groupId(j.spawner)
    if not g or g.A~=j.group.A or g.B~=j.group.B or g.C~=j.group.C or g.D~=j.group.D then return end
    if j.confirmed then
        j.checks=j.checks+1
        if j.opts and j.checks==5 then
            j.stage="custom"
            if not customize(param,found,j.opts) then return "custom" end
            j.stage="verify"
        end
        if j.checks<20 then return end
        if j.opts and not checkOptions(param,j.opts) then return "custom" end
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
        local advanced=line:sub(1,6)=="wild8 "
        if not probe and not advanced and line:sub(1,6)~="wild6 " then return false end
        local world,pawn,id,level,expiry,token,extra = line:sub(7):match("^(%d+) (%d+) ([%w_]+) (%d+) (%d+) (%x+)(.*)$")
        if not advanced and extra~="" then return false end
        local now = os.time()
        if not token or #token ~= 32 or not species[id] or tonumber(level)<1 or tonumber(level)>100
            or tonumber(expiry)<now or tonumber(expiry)>now+10 then return false end
        job = {probe=probe,world=tonumber(world),pawn=tonumber(pawn),id=id,level=tonumber(level),
            expiry=tonumber(expiry),token=token,stage="session"}
        if now<cooldown then
            job.stage="busy"
        elseif advanced then
            job.opts=parseOptions(id,extra)
            if not job.opts then job.stage="invalid" end
        end
    end
    busy=true
    ExecuteInGameThread(function()
        local j=job
        local ok, result=pcall(function()
            if j.stage=="invalid" or j.stage=="busy" then return j.stage end
            if os.time()>j.expiry then return j.stage=="group" and "group" or "timeout" end
            if read()~=last then return "session" end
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
            if not j.dispatched and j.spawner then
                pcall(function()
                    if valid(j.spawner) and same(j.spawner:GetWorld(),j.world)
                        and not j.spawner:GetWorld().NetDriver:IsValid() then j.spawner:K2_DestroyActor() end
                end)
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
print("[TrainerWildPal] v8 ready\n")
