-- Local standalone pawn only. A renewal can never start a new flight.
local dir
for _, root in ipairs({"Mods/", "ue4ss/Mods/", "../Mods/"}) do
    local path = root .. "TrainerNoClip/"
    local f = io.open(path .. "Scripts/main.lua", "rb")
    if f then f:close(); dir = path; break end
end
assert(dir, "TrainerNoClip: mod directory missing")

local function read()
    local f = io.open(dir .. "request.txt", "r")
    if not f then return end
    local line = f:read("*l")
    f:close()
    return line
end

local function reply(job, status)
    if status == "active" and job.percent then status = status .. ":" .. job.percent end
    local f = io.open(dir .. "result.txt", "w")
    if f then
        f:write(job.token .. " " .. job.sequence .. " " .. status)
        f:close()
    end
end

local function parse(line)
    local world, pawn, mode, expiry, token, sequence, extra =
        line:match("^(%d+) (%d+) (%a+) (%d+) (%x+) (%d+)(.*)$")
    if not token or #token ~= 32 or #sequence > 9 then return end
    if mode ~= "start" and mode ~= "keep" and mode ~= "off" and mode ~= "back" then return end
    -- v2 clients send six fields and expect the original 2x speed and reply.
    local percent
    if extra ~= "" then
        if mode ~= "start" and mode ~= "keep" then return end
        local digits = extra:match("^ (%d%d%d%d?)$")
        if not digits or digits:sub(1,1) == "0" then return end
        percent = tonumber(digits)
        if percent < 100 or percent > 5000 then return end
    end
    local now, deadline = os.time(), tonumber(expiry)
    if deadline < now or deadline > now + 5 then return end
    return {world=tonumber(world), pawn=tonumber(pawn), mode=mode, expiry=deadline,
        token=token, sequence=tonumber(sequence), percent=percent}
end

local function same(obj, address)
    return obj and obj:IsValid() and obj:GetAddress() == address
end

local function localPlayer(job)
    local utility = StaticFindObject("/Script/Pal.Default__PalUtility")
    if not utility:IsValid() then return end
    for _, pc in ipairs(FindAllOf("PalPlayerController") or {}) do
        if pc:IsValid() then
            local world = pc:GetWorld()
            if same(world, job.world) and not world.NetDriver:IsValid()
                and same(utility:GetLocalPlayerController(world), pc:GetAddress())
                and same(pc:K2_GetPawn(), job.pawn) then
                local pawn = utility:GetPlayerCharacter(world)
                if same(pawn, job.pawn) then return utility, pc, pawn end
            end
        end
    end
end

local function position(pawn)
    local v = pawn:K2_GetActorLocation()
    return {X=v.X, Y=v.Y, Z=v.Z}
end

-- Unreal uses centimetres per second. Keep room for simultaneous climb and travel.
local SPEED, CLIMB = 4800, 2700
local combined = math.sqrt(SPEED * SPEED + CLIMB * CLIMB)
local flight

local function configureTurbo(s, job)
    local factor = (job.percent or 200) / 100
    if s.turbo == factor then return end
    local move = s.move
    local limit = math.ceil(combined * factor)
    -- Track each field separately in case UE4SS rejects a partial update.
    if not s.limit or move.MaxFlySpeed == s.limit then
        move.MaxFlySpeed = limit
        s.limit = limit
    end
    if s.fly ~= nil and (not s.flyLimit or move.OverrideFlySpeed == s.flyLimit) then
        move.OverrideFlySpeed = limit
        s.flyLimit = limit
    end
    if s.sprint ~= nil and (not s.sprintLimit or move.OverrideFlySprintSpeed == s.sprintLimit) then
        move.OverrideFlySprintSpeed = limit
        s.sprintLimit = limit
    end
    s.turbo = factor
end
local function owned(s)
    return same(s.pawn, s.job.pawn) and s.pc:IsValid() and same(s.pc:K2_GetPawn(), s.job.pawn)
        and same(s.pc:GetWorld(), s.job.world) and not s.pc:GetWorld().NetDriver:IsValid()
        and same(s.pawn.CharacterMovement, s.movement) and not s.pc:IsRiding()
        and not s.utility:IsDead(s.pawn)
end

local function restore(destination)
    local s = flight
    if not s then return "expired" end
    local pawn, move = s.pawn, s.move
    if not same(pawn, s.job.pawn) then flight = nil; return "expired" end

    -- Restore collision even when checking the destination or the controller fails.
    pawn:SetActorEnableCollision(true)
    if not pawn:GetActorEnableCollision() then error("collision not restored") end
    if same(move, s.movement) then
        if s.limit and move.MaxFlySpeed == s.limit then move.MaxFlySpeed = s.speed end
        if s.flyLimit and move.OverrideFlySpeed == s.flyLimit then move.OverrideFlySpeed = s.fly end
        if s.sprintLimit and move.OverrideFlySprintSpeed == s.sprintLimit then move.OverrideFlySprintSpeed = s.sprint end
        if move.BrakingDecelerationFlying == 6000 then move.BrakingDecelerationFlying = s.brake end
        if move:IsFlying() then
            move:StopMovementImmediately()
            move:SetMovementMode(s.mode, 0)
            if move:IsFlying() then error("flight mode not restored") end
        end
    end
    flight = nil
    if not destination or not owned(s) then return "expired" end

    local rotation = pawn:K2_GetActorRotation()
    if destination == "off" then
        local here = position(pawn)
        here.Z = here.Z + 1
        if pawn:K2_TeleportTo(here, rotation) then return "off" end
    end
    if pawn:K2_TeleportTo(s.origin, rotation) then return "back" end
    return "error"
end

local function begin(job)
    if flight then return "busy" end
    local utility, pc, pawn = localPlayer(job)
    if not pawn or pc:IsRiding() or utility:IsDead(pawn) or pawn:IsGliding()
        or not pawn:GetActorEnableCollision() then return "ground" end
    local move = pawn.CharacterMovement
    if not move:IsValid() or not move:IsMovingOnGround() or move.MovementMode ~= 1 then return "ground" end
    local up = {KeyName=FName("PageUp", EFindName.FNAME_Find)}
    local down = {KeyName=FName("PageDown", EFindName.FNAME_Find)}
    local shift = {KeyName=FName("LeftShift", EFindName.FNAME_Find)}
    local rightShift = {KeyName=FName("RightShift", EFindName.FNAME_Find)}
    -- Check the key bindings before modifying the pawn.
    pc:IsInputKeyDown(up)
    pc:IsInputKeyDown(down)
    pc:IsInputKeyDown(shift)
    pc:IsInputKeyDown(rightShift)
    pawn:GetLastMovementInputVector()
    flight = {job=job, utility=utility, pc=pc, pawn=pawn, move=move, movement=move:GetAddress(),
        origin=position(pawn), mode=move.MovementMode, speed=move.MaxFlySpeed,
        fly=move.OverrideFlySpeed, sprint=move.OverrideFlySprintSpeed,
        brake=move.BrakingDecelerationFlying, up=up, down=down, shift=shift, rightShift=rightShift}
    move:StopMovementImmediately()
    configureTurbo(flight, job)
    move.BrakingDecelerationFlying = 6000
    move:SetMovementMode(5, 0) -- MOVE_Flying
    if not move:IsFlying() then error("flight mode refused") end
    pawn:SetActorEnableCollision(false)
    if pawn:GetActorEnableCollision() then error("collision still enabled") end
    return "active"
end

local function update()
    local s = flight
    if not s then return end
    local now = os.time()
    if not owned(s) or not s.move:IsFlying() or s.pawn:GetActorEnableCollision() then
        restore(nil)
        reply(s.job, "expired")
        return
    end
    if now >= s.job.expiry or now + 5 < s.job.expiry then
        restore("back")
        reply(s.job, "expired")
        return
    end

    -- Use the game's world-space input so remapped keys and analog controls still work.
    local x, y, z = 0, 0, 0
    if not s.pc.bShowMouseCursor and not s.pawn:IsMoveInputIgnored() then
        local input = s.pawn:GetLastMovementInputVector()
        local factor = (s.pc:IsInputKeyDown(s.shift) or s.pc:IsInputKeyDown(s.rightShift)) and s.turbo or 1
        local length = math.sqrt(input.X * input.X + input.Y * input.Y)
        if length > 0.05 then
            local speed = SPEED * factor / math.max(1, length)
            x, y = input.X * speed, input.Y * speed
        end
        local axis = (s.pc:IsInputKeyDown(s.up) and 1 or 0) - (s.pc:IsInputKeyDown(s.down) and 1 or 0)
        z = axis * CLIMB * factor
    end
    local velocity = s.move.Velocity
    velocity.X, velocity.Y, velocity.Z = x, y, z
end

local function process(job)
    if job.mode == "start" then return begin(job) end
    local old = flight and flight.job
    if not old or job.token ~= old.token or job.world ~= old.world or job.pawn ~= old.pawn
        or job.sequence <= old.sequence then return "expired" end
    if job.mode == "off" or job.mode == "back" then return restore(job.mode) end
    configureTurbo(flight, job)
    flight.job = job
    return "active"
end

local last, busy, ticks = read(), false, 0
LoopAsync(20, function()
    if busy then return false end
    ticks = (ticks + 1) % 8
    local line
    if ticks == 0 then line = read() end
    if not flight and (not line or line == last) then return false end
    busy = true
    ExecuteInGameThread(function()
        local job
        local ok, reason = pcall(function()
            update()
            if not line or line == last or line ~= read() then return end
            last = line
            job = parse(line)
            if job then reply(job, process(job)) end
        end)
        if not ok then
            local previous = flight and flight.job
            local restored = pcall(restore, "back")
            if job or previous then pcall(reply, job or previous, "error") end
            print("[TrainerNoClip] " .. tostring(reason) .. " cleanup=" .. tostring(restored) .. "\n")
        end
        busy = false
    end)
    return false
end)
print("[TrainerNoClip] v3 ready (standalone, adjustable Shift turbo)\n")
