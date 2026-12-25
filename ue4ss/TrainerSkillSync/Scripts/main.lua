-- Only refresh the game's existing equipment. Never accept skill IDs from disk.
local dir
for _, root in ipairs({"Mods/", "ue4ss/Mods/", "../Mods/"}) do
    local path = root .. "TrainerSkillSync/"
    local f = io.open(path .. "Scripts/main.lua", "rb")
    if f then f:close(); dir = path; break end
end
assert(dir, "TrainerSkillSync: mod directory missing")
local function read()
    local f = io.open(dir .. "request.txt", "r")
    if not f then return end
    local line = f:read("*l")
    f:close()
    return line
end
local last = nil
local watched = {}
local pending = false
local ticks = 0
local function identity(param)
    local id = param.IndividualId.InstanceId
    return table.concat({id.A, id.B, id.C, id.D}, ":")
end
local function reconcile(s, param, entry)
    if entry.id ~= identity(param) then return end
    local values = {}
    param.SaveParameter.EquipWaza:ForEach(function(_, value)
        values[#values + 1] = tostring(value:get())
    end)
    if #values < 1 or #values > 3 then return end
    local signature = table.concat(values, ",")
    local address = s:GetAddress()
    if entry.signature ~= signature or entry.slot ~= address then
        s:OnChangeEquipWaza(param)
        entry.ids = values
        entry.fallback = nil
        entry.signature = signature
        entry.slot = address
    end
end
-- Only assist a registered solo Pal after observing its common attack.
local function assist(combat)
    if not combat:IsValid() then return end
    local actor = combat.SelfActor
    if not actor:IsValid() or not actor.CharacterParameterComponent:IsValid() then return end
    local param = actor.CharacterParameterComponent.IndividualParameter
    if not param:IsValid() then return end
    local entry = watched[tostring(param:GetAddress())]
    if not entry or entry.id ~= identity(param) or not entry.slot or not combat:IsActive() or combat:IsPaused() then return end
    local w = actor:GetWorld()
    if not w:IsValid() or w:GetAddress() ~= entry.world or w.NetDriver:IsValid() then return end
    local target = combat.TargetActor
    if not target:IsValid() or not actor.Controller:IsValid() then return end
    local slot = actor.Controller.SkillSlot
    if not slot:IsValid() or slot:GetAddress() ~= entry.slot or not slot.IsEndInit
        or slot.SelfActor:GetAddress() ~= actor:GetAddress() then return end
    if not entry.seen then
        print("[TrainerSkillSync] combat active\n")
        entry.seen = true
    end
    local common = combat.CommonAttackSkill
    if not common:IsValid() or combat.bForcePartnerSkill or combat.bInterruptSkill
        or combat.bInterruptSkillWaiting then return end
    local action = actor.ActionComponent.CurrentAction
    if action:IsValid() then
        if action:IsA("/Script/Pal.PalActionWazaBase") and action.WazaID == common.WazaType then
            if not entry.fallback then print("[TrainerSkillSync] common=" .. tostring(common.WazaType) .. "\n") end
            entry.fallback = target:GetAddress()
        else
            entry.fallback = nil
        end
        return
    end
    if entry.fallback ~= target:GetAddress() then return end
    local count = #entry.ids
    for offset = 0, count - 1 do
        local i = ((entry.nextIndex or 0) + offset) % count
        if slot:IsValidSkill(i) and tostring(slot:GetWazaType(i)) == entry.ids[i+1]
            and slot:IsCoolTimeFinish(i) and slot:CanUse(i, target) and slot:IsConditionSatisfy(i, target) then
            entry.fallback = nil
            entry.nextIndex = (i + 1) % count
            print("[TrainerSkillSync] combat slot=" .. i .. " skill=" .. entry.ids[i+1] .. "\n")
            local utility = StaticFindObject("/Script/Pal.Default__PalUtility")
            if not utility:IsValid() then return end
            local id = slot:GetWazaType(i)
            if utility:PlayActionByWazaID(actor, target, id, true) then
                if slot:IsCoolTimeFinish(i) then slot:RestartCoolTime(i) end
                print("[TrainerSkillSync] started=" .. tostring(id) .. "\n")
            end
            return
        end
    end
end

local function sync(line)
    local world, pal, slot, expires = line:match("^(%d+) (%d+) (%d+) (%d+) ")
    if not expires or tonumber(expires) < os.time() then return end
    for _, s in ipairs(FindAllOf("PalActiveSkillSlot") or {}) do
        if s:IsValid() and s:GetAddress() == tonumber(slot) and s.IsEndInit then
            local actor = s.SelfActor
            if not actor:IsValid() then return end
            local w = actor:GetWorld()
            if not w:IsValid() or w:GetAddress() ~= tonumber(world) or w.NetDriver:IsValid() then return end
            local param = actor.CharacterParameterComponent.IndividualParameter
            if not param:IsValid() or param:GetAddress() ~= tonumber(pal) then return end
            if actor.Controller.SkillSlot:GetAddress() ~= s:GetAddress() then return end
            local entry = {id = identity(param), world = tonumber(world), pal = tonumber(pal)}
            watched[tostring(param:GetAddress())] = entry
            reconcile(s, param, entry)
            print("[TrainerSkillSync] refreshed\n")
            return
        end
    end
end
LoopAsync(150, function()
    if pending then return false end
    ticks = ticks + 1
    if ticks >= 4 then
        ticks = 0
        pending = true
        ExecuteInGameThread(function()
            local ok, err = pcall(function()
                if next(watched) == nil then return end
                for _, combat in ipairs(FindAllOf("PalAIActionCombat_Standard") or {}) do
                    local success, failure = pcall(assist, combat)
                    if not success then print("[TrainerSkillSync] combat error: " .. tostring(failure) .. "\n") end
                end
                for _, s in ipairs(FindAllOf("PalActiveSkillSlot") or {}) do
                    if s:IsValid() and s.IsEndInit then
                        local actor = s.SelfActor
                        if actor:IsValid() and actor.CharacterParameterComponent:IsValid() then
                            local param = actor.CharacterParameterComponent.IndividualParameter
                            local entry = param:IsValid() and watched[tostring(param:GetAddress())]
                            if entry then
                                local w = actor:GetWorld()
                                if w:IsValid() and w:GetAddress() == entry.world and not w.NetDriver:IsValid()
                                    and actor.Controller:IsValid()
                                    and actor.Controller.SkillSlot:GetAddress() == s:GetAddress() then
                                    reconcile(s, param, entry)
                                else watched[tostring(param:GetAddress())] = nil end
                            end
                        end
                    end
                end
            end)
            pending = false
            if not ok then print("[TrainerSkillSync] auto: " .. tostring(err) .. "\n") end
        end)
    end
    local line = read()
    if line and line ~= last then
        last = line
        ExecuteInGameThread(function()
            local ok, err = pcall(sync, line)
            if not ok then print("[TrainerSkillSync] " .. tostring(err) .. "\n") end
        end)
    end
    return false
end)
print("[TrainerSkillSync] ready " .. dir .. "\n")
