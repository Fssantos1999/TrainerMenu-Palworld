-- PalTrainer • Palbox local. Os Pals só podem ser movimentados pelo menu do jogo.
local dir
for _,root in ipairs({"Mods/","ue4ss/Mods/","../Mods/"}) do
    local f=io.open(root.."TrainerPalbox/Scripts/main.lua","rb")
    if f then f:close(); dir=root.."TrainerPalbox/"; break end
end
assert(dir,"TrainerPalbox: missing directory")
local function read()
    local f=io.open(dir.."request.txt","r")
    if not f then return end
    local line=f:read("*l")
    f:close()
    return line
end
local function valid(o) return o and o:IsValid() end
local function same(o,address) return valid(o) and o:GetAddress()==address end
local function guid(g)
    if not g then return end
    local s=string.format("%08x%08x%08x%08x",g.A & 0xffffffff,g.B & 0xffffffff,g.C & 0xffffffff,g.D & 0xffffffff)
    if s~=string.rep("0",32) then return s end
end
local function matches(a,b)
    local id=guid(a)
    return id and id==guid(b)
end
local function copy(g) return {A=g.A,B=g.B,C=g.C,D=g.D} end
local function caption(s)
    if type(s)~="string" then s=s:ToString() end
    return (s:gsub("%c"," "):sub(1,180))
end
local function context(j)
    local u=StaticFindObject("/Script/Pal.Default__PalUtility")
    if not valid(u) then return end
    for _,pc in ipairs(FindAllOf("PalPlayerController") or {}) do
        local w=valid(pc) and pc:GetWorld()
        if same(w,j.world) and not w.NetDriver:IsValid() and same(u:GetLocalPlayerController(w),pc:GetAddress())
            and same(pc:K2_GetPawn(),j.pawn) then
            local pawn,ps=u:GetPlayerCharacter(w),u:GetLocalPlayerState(w)
            if same(pawn,j.pawn) and valid(ps) and matches(ps.PlayerUId,pc:GetPlayerUId()) then
                return u,w,pc,pawn,ps
            end
        end
    end
end

local function bases(u,w,ps)
    local guild=ps.GuildBelongTo
    local lm=u:GetLocationManager(w)
    local list={}
    if not valid(guild) or not valid(lm) then return list end
    local group=guild:GetId()
    local pointClass=StaticFindObject("/Script/Pal.PalLocationPointBaseCamp")
    if not valid(pointClass) then return list end
    for _,camp in ipairs(FindAllOf("PalBaseCampModel") or {}) do
        if valid(camp) and not camp.bTemporary and camp:IsAvailable() and matches(camp:GetGroupIdBelongTo(),group)
            and guid(camp.LocationId) then
            local point=lm:GetLocationPoint(copy(camp.LocationId))
            if valid(point) and point:IsA(pointClass) and point.bIsAvailable and
                matches(point:GetBaseCampId(),camp:GetId()) and matches(point.ID,camp.LocationId)
                and point:IsSameGuildWithPlayer(ps.PlayerUId) then
                local id=guid(camp:GetId())
                if list[id] then error("duplicate base") end
                list[id]={camp=camp,point=point}
            end
        end
    end
    return list
end

local function page(ps,index)
    local storage=ps:GetPalStorage()
    if not valid(storage) or not matches(storage.OwnerPlayerUId,ps.PlayerUId) then return "storage" end
    local pages,size=storage:GetPageNum(),storage.SlotNumInPage
    if pages<1 or pages>512 or size<1 or size>256 or index>=pages then return "storage" end
    local rows={string.format("page %d %d %d",index,pages,size)}
    for i=0,size-1 do
        local slot=storage:GetSlot(index,i)
        if not valid(slot) then return "storage" end
        if not slot:IsEmpty() then
            local h=slot:GetHandle()
            local p=valid(h) and h:TryGetIndividualParameter()
            if not valid(p) then
                rows[#rows+1]="pending "..i
            else
                local s=p.SaveParameter
                if s.IsPlayer or not matches(s.OwnerPlayerUId,ps.PlayerUId) then
                    rows[#rows+1]="pending "..i
                else
                    local id=p:GetCharacterID():ToString()
                    if not id:match("^[%w_%-]+$") then return "storage" end
                    rows[#rows+1]=string.format("pal %d %s %d %d %d %d %d %d %d %d",i,id,s.Level,s.Rank,
                        s.Talent_HP,s.Talent_Melee,s.Talent_Shot,s.Talent_Defense,s.IsFavoritePal and 1 or 0,slot:IsLocked() and 1 or 0)
                end
            end
        end
    end
    return table.concat(rows,"\n")
end

local function near(pawn,loc)
    local p=pawn:K2_GetActorLocation()
    return (p.X-loc.X)^2+(p.Y-loc.Y)^2+(p.Z-loc.Z)^2 <= 2500^2
end
local function process(j)
    local u,w,pc,pawn,ps=context(j)
    if not u then return "session" end
    if j.op=="page" then return page(ps,tonumber(j.arg)) end
    if j.target then
        if near(pawn,j.target) then return "arrived" end
        return
    end
    local hud=u:GetHUDService(w)
    if j.widget then
        if valid(hud) and hud:IsTopLayerUI(j.widget) and valid(hud:GetWidget(j.widget)) then
            return "opened"
        end
        return
    end
    local list=bases(u,w,ps)
    if j.op=="bases" then
        local rows={"bases"}
        for id,b in pairs(list) do
            local loc=b.point:GetLocation()
            rows[#rows+1]=string.format("base %s %.0f %.0f %s",id,loc.X/100,loc.Y/100,caption(b.camp:GetBaseCampName()))
        end
        return table.concat(rows,"\n")
    end
    local b=list[j.arg]
    if j.op=="open" and j.arg=="-" then
        local p=pawn:K2_GetActorLocation()
        local best=math.huge
        for _,candidate in pairs(list) do
            local v=candidate.point:GetLocation()
            local distance=(p.X-v.X)^2+(p.Y-v.Y)^2+(p.Z-v.Z)^2
            if distance<best and guid(candidate.camp:GetOwnerMapObjectInstanceId()) then
                b,best=candidate,distance
            end
        end
    end
    if not b then return "base" end
    if pc:IsRiding() or u:IsDead(pawn) or not pawn:GetActorEnableCollision()
        or not pawn.CharacterMovement:IsMovingOnGround() then return "ground" end
    if not valid(hud) or hud:IsAnyOverlayUIActive() or hud:IsAnyFadeWidgetActive() then return "busy" end
    if j.op=="travel" then
        if not b.point:IsEnableFastTravel() then return "unavailable" end
        local v=b.point:GetLocation()
        if near(pawn,v) then return "near" end
        j.target={X=v.X,Y=v.Y,Z=v.Z}
        pc:RequestFastTravel_ToServer(copy(b.point.ID))
        return
    end
    local path="/Game/Pal/Blueprint/UI/PalStorage/WBP_PalStorageMenu.WBP_PalStorageMenu_C"
    local menu=StaticFindObject(path)
    if not valid(menu) and type(LoadAsset)=="function" then
        if not j.loading then
            j.loading=true
            LoadAsset(path)
        end
        return
    end
    local class=StaticFindObject("/Script/Pal.PalHUDDispatchParameter_PalBox")
    local service=StaticFindObject("/Script/Pal.Default__PalHUDService")
    if not valid(class) or not valid(menu) or not valid(service) then return "menu" end
    local owner=b.camp:GetOwnerMapObjectInstanceId()
    if not guid(owner) then return "base" end
    local param=service:CreateDispatchParameterForK2Node(w,class)
    if not valid(param) or not param:IsA(class) then return "menu" end
    param.BaseCampId=b.camp:GetId()
    param.OwnerMapObjectInstanceId=owner
    if not matches(param.BaseCampId,b.camp:GetId()) or not matches(param.OwnerMapObjectInstanceId,owner) then return "menu" end
    local widget=hud:Push(menu,param)
    if not guid(widget) then return "menu" end
    j.widget=copy(widget)
end

local job,busy,last
LoopAsync(150,function()
    if busy then return false end
    if not job then
        local line=read()
        if not line or line==last then return false end
        last=line
        local world,pawn,op,arg,expires,key=line:match("^box1 (%d+) (%d+) (%a+) ([%x%-]+) (%d+) (%x+)$")
        if not key or #key~=32 or tonumber(expires)<os.time() or tonumber(expires)>os.time()+5 then return false end
        if not ((op=="bases" and arg=="-") or (op=="page" and arg:match("^%d+$") and tonumber(arg)<512)
            or (op=="open" and arg=="-")
            or ((op=="open" or op=="travel") and #arg==32 and arg:match("^%x+$"))) then return false end
        job={world=tonumber(world),pawn=tonumber(pawn),op=op,arg=arg,key=key,expires=tonumber(expires)}
    end
    busy=true
    ExecuteInGameThread(function()
        local j=job
        local ok,result=pcall(function()
            if read()~=last then return "session" end
            if os.time()>(j.target and j.expires+6 or j.expires) then
                return j.loading and not j.widget and "menu" or "timeout"
            end
            return process(j)
        end)
        if not ok then print("[TrainerPalbox] "..j.op.." "..tostring(result).."\n");result="error" end
        if result then
            job=nil
            local f=io.open(dir.."result.txt","w")
            if f then f:write(j.key.." "..result.."\nend"); f:close() end
        end
        busy=false
    end)
    return false
end)
print("[TrainerPalbox] v1 ready\n")
