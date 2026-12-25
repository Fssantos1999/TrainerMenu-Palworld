-- One-shot clock changes for the connected standalone world.
local dir
for _, root in ipairs({"Mods/", "ue4ss/Mods/", "../Mods/"}) do
    local path = root .. "TrainerWorldTime/"
    local f = io.open(path .. "Scripts/main.lua", "rb")
    if f then f:close(); dir = path; break end
end
assert(dir, "TrainerWorldTime: mod directory missing")

local function read()
    local f = io.open(dir .. "request.txt", "r")
    if not f then return end
    local line = f:read("*l")
    f:close()
    return line
end

local function context(address)
    local utility = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not utility:IsValid() then return end
    for _, controller in ipairs(FindAllOf("PalPlayerController") or {}) do
        if controller:IsValid() then
            local world = controller:GetWorld()
            if world:IsValid() and world:GetAddress() == address and not world.NetDriver:IsValid() then
                local player = utility:GetLocalPlayerController(world)
                if player:IsValid() and player:GetAddress() == controller:GetAddress() then
                    local clock = utility:GetTimeManager(world)
                    if clock:IsValid() then return utility, world, clock, player end
                end
            end
        end
    end
end

local hold
local function release()
    if hold and hold.options:IsValid() then
        local settings = hold.options.OptionWorldSettings
        if settings.DayTimeSpeedRate == 0 then settings.DayTimeSpeedRate = hold.day end
        if settings.NightTimeSpeedRate == 0 then settings.NightTimeSpeedRate = hold.night end
    end
    hold = nil
end
local function maintain()
    if not hold then return end
    local world = hold.world
    if not world:IsValid() or world.NetDriver:IsValid() or not hold.player:IsValid()
        or hold.player:GetWorld():GetAddress() ~= world:GetAddress() or os.time() > hold.untilTime then
        release()
    end
end
local function process(job)
    local utility, world, clock, player = context(job.world)
    if not clock then return "error" end
    if job.mode == "keep" then
        if not hold or hold.world:GetAddress() ~= job.world then return "error" end
        local settings = hold.options.OptionWorldSettings
        if settings.DayTimeSpeedRate ~= 0 or settings.NightTimeSpeedRate ~= 0 then
            release()
            return "error"
        end
        hold.untilTime = os.time() + 10
    elseif job.mode == "freeze" or job.mode == "resume" then
        local freeze = job.mode == "freeze"
        if job.checks == 0 then
            release()
            if freeze then
                local options = utility:GetOptionSubsystem(world)
                if not options:IsValid() then return "error" end
                local settings = options.OptionWorldSettings
                if settings.DayTimeSpeedRate <= 0 or settings.NightTimeSpeedRate <= 0 then return "error" end
                hold = {world=world,player=player,options=options,day=settings.DayTimeSpeedRate,night=settings.NightTimeSpeedRate,untilTime=os.time()+10}
                print("[TrainerWorldTime] rates=" .. hold.day .. "/" .. hold.night .. "\n")
                settings.DayTimeSpeedRate = 0
                settings.NightTimeSpeedRate = 0
            end
        end
        job.checks = job.checks + 1
        local stamp = clock:GetCurrentPalWorldTime_Hour() * 3600
            + clock:GetCurrentPalWorldTime_Minute() * 60 + clock:GetCurrentPalWorldTime_Second()
        if job.checks == 2 then job.initial = stamp end
        if job.checks < 8 then return end
        print("[TrainerWorldTime] " .. job.mode .. " seconds=" .. job.initial .. " -> " .. stamp .. "\n")
        if (freeze and not hold) or (job.initial == stamp) ~= freeze then release(); return "error" end
    elseif not job.hour and job.mode ~= "read" then
        local hour = tonumber(job.mode:match("^h(%d+)$")) or tonumber(job.mode)
        if job.mode == "night" or job.mode == "day" then
            local settings = utility:GetGameSetting(world)
            if not settings:IsValid() then return "error" end
            local start, finish = settings.NightStartHour, settings.NightEndHour
            local duration = (finish - start) % 24
            if duration == 0 then return "error" end
            if job.mode == "night" then
                hour = (start + math.floor(duration / 2)) % 24
            else
                hour = (9 - start) % 24 >= duration and 9 or (finish + 1) % 24
            end
            print("[TrainerWorldTime] night=" .. start .. "-" .. finish .. " target=" .. hour .. "\n")
        end
        if not hour or hour < 0 or hour > 23 then return "error" end
        job.hour = hour
        clock:SetGameTime_FixDay(hour)
        return -- verify on a later tick, never write again
    end
    local hour = clock:GetCurrentPalWorldTime_Hour()
    local minute = clock:GetCurrentPalWorldTime_Minute()
    local night = utility:IsNight(world)
    job.checks = job.checks + 1
    if (job.hour and hour ~= job.hour) or (job.mode == "night" and not night)
        or (job.mode == "day" and night) then
        if job.checks < 7 then return end
        return "error"
    end
    if job.legacy then return tostring(hour) end
    return string.format("%d %d %s", hour, minute, night and "night" or "day")
end

local last, pending, busy = read(), nil, false
LoopAsync(250, function()
    if busy then return false end
    local line = read()
    if line and line ~= last then
        last, pending = line, nil
        local world, mode, expiry, token = line:match("^(%d+) (%w+) (%d+) (%x+)$")
        if not token or #token ~= 32 then return false end
        local deadline = tonumber(expiry)
        if deadline < os.time() or deadline > os.time() + 5 then return false end
        local legacy = mode == "9" or mode == "21"
        if not legacy and mode ~= "night" and mode ~= "day" and mode ~= "read" and mode ~= "freeze" and mode ~= "resume" and mode ~= "keep"
            and not mode:match("^h%d%d?$") then return false end
        pending = {world=tonumber(world),mode=mode,expiry=deadline,token=token,checks=0,legacy=legacy}
    end
    if not pending and not hold then return false end
    busy = true
    ExecuteInGameThread(function()
        local okHold, reason = pcall(maintain)
        if not okHold then release(); print("[TrainerWorldTime] " .. tostring(reason) .. "\n") end
        local job = pending
        if not job then busy = false; return end
        if os.time() > job.expiry or read() ~= line then
            pending, busy = nil, false
            return
        end
        local ok, result = pcall(process, job)
        if not ok then
            if job.mode == "freeze" then release() end
            print("[TrainerWorldTime] " .. tostring(result) .. "\n")
            result = "error"
        end
        if result then
            pending = nil
            local f = io.open(dir .. "result.txt", "w")
            if f then f:write(job.token .. " " .. result); f:close() end
        end
        busy = false
    end)
    return false
end)
print("[TrainerWorldTime] v3 ready (clock lease)\n")
