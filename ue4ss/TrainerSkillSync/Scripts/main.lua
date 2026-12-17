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
local function reconcile(s, param, entry)
    local values = {}
    param.SaveParameter.EquipWaza:ForEach(function(_, value)
        values[#values + 1] = tostring(value:get())
    end)
    if #values < 1 or #values > 3 then return end
    local signature = table.concat(values, ",")
    local address = s:GetAddress()
    if entry.signature ~= signature or entry.slot ~= address then
        s:OnChangeEquipWaza(param)
        entry.signature = signature
        entry.slot = address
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
            local entry = {world = tonumber(world), pal = tonumber(pal)}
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