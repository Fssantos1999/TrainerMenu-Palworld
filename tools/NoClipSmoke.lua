-- Run from the repository root with Lua 5.4. The game and file channel are simulated.
local module = assert(loadfile("ue4ss/TrainerNoClip/Scripts/main.lua"))
local now, request, result, tick = 100
os.time = function() return now end
io.open = function(path)
    local value = request
    return {read=function() return value end, close=function() end,
        write=function(_, text) assert(path:match("result.txt$")); result=text end}
end
function LoopAsync(_, fn) tick=fn end
function ExecuteInGameThread(fn) fn() end
function FName(name) return name end
EFindName = {FNAME_Find=0}

local function obj(id)
    return {IsValid=function(self) return not self.invalid end, GetAddress=function() return id end}
end
local world, pc, pawn, move, util = obj(1000), obj(111), obj(2000), obj(3000), obj(444)
world.NetDriver = obj(9)
world.NetDriver.invalid = true
function StaticFindObject() return util end
function FindAllOf() return {pc} end
function util:GetLocalPlayerController() return pc end
function util:GetPlayerCharacter() return pawn end
function util:IsDead() return false end
function pc:IsRiding() return self.mounted end
function pc:GetWorld() return world end
function pc:K2_GetPawn() return self.other or pawn end
function pc:IsInputKeyDown(key) return key.KeyName == self.key or key.KeyName == self.boost end
pawn.CharacterMovement = move
pawn.collision = true
pawn.location = {X=1,Y=2,Z=3}
function pawn:K2_GetActorLocation() return self.location end
function pawn:K2_GetActorRotation() return {} end
function pawn:K2_TeleportTo(p) if p.X == 99 then return false end; self.location=p; return true end
function pawn:GetActorEnableCollision() return self.collision end
function pawn:SetActorEnableCollision(value)
    self.collision=value
    if not value and self.fail then error("simulated collision failure") end
end
function pawn:IsGliding() return false end
function pawn:IsMoveInputIgnored() return self.ignored end
function pawn:GetLastMovementInputVector() return self.input or {X=0,Y=0,Z=0} end
move.OverrideFlySpeed, move.OverrideFlySprintSpeed = 0, 720
move.MaxFlySpeed, move.BrakingDecelerationFlying, move.MovementMode=600, 10, 1
function move:SetMovementMode(mode) self.MovementMode=mode end
function move:IsMovingOnGround() return self.MovementMode==1 end
function move:IsFlying() return self.MovementMode==5 end
function move:StopMovementImmediately() self.Velocity={Z=0} end
local key=string.rep("a",32)
local function run() for i=1,8 do tick() end end
local seq=0
local function send(mode, expected, token, percent)
    seq=seq+1
    token=token or key
    request="1000 2000 "..mode.." "..(now+5).." "..token.." "..seq
    if percent then request=request.." "..percent end
    run()
    assert(result==token.." "..seq.." "..expected, tostring(result).." expected "..expected)
end
local function restored()
    assert(pawn.collision and move.MovementMode==1 and move.MaxFlySpeed==600 and move.BrakingDecelerationFlying==10)
    assert(move.OverrideFlySpeed==0 and move.OverrideFlySprintSpeed==720)
end
module()
world.NetDriver.invalid=false; send("start","ground"); restored()
world.NetDriver.invalid=true; pc.mounted=true; send("start","ground"); restored()
pc.mounted=false; send("start","active"); run()
assert(not pawn.collision and move:IsFlying())
local function check(x,y,z)
    tick()
    local v=move.Velocity
    assert(math.abs(v.X-x)<0.001 and math.abs(v.Y-y)<0.001 and math.abs(v.Z-z)<0.001)
    assert(math.sqrt(x*x+y*y+z*z)<=move.MaxFlySpeed)
end
pawn.input={X=1,Y=0}; check(4800,0,0)
pc.key="PageUp"; check(4800,0,2700)
pc.boost="LeftShift"; check(9600,0,5400)
pc.boost="RightShift"; pc.key="PageDown"; check(9600,0,-5400)
pc.key=nil; pawn.input={X=-1,Y=1}; check(-9600/math.sqrt(2),9600/math.sqrt(2),0)
pc.boost=nil; pawn.input={X=0,Y=-0.5}; check(0,-2400,0)
pc.bShowMouseCursor=true; check(0,0,0)
pc.bShowMouseCursor=false; pawn.ignored=true; check(0,0,0)
pawn.ignored=false; pawn.input={X=0.01,Y=0}; check(0,0,0)
pawn.input=nil; pc.key="PageDown"; check(0,0,-2700)
pc.key=nil; check(0,0,0)
print("NoClip movement OK: horizontal 4800/9600, vertical 2700/5400, diagonal, analog, menu and stop")
send("off","expired",string.rep("b",32)); assert(move:IsFlying())
now=104; send("keep","active"); now=106; run(); assert(move:IsFlying())
pawn.location.X=22; send("off","off"); restored(); assert(pawn.location.X==22)
send("start","active"); pawn.location.X=99; send("off","back"); restored(); assert(pawn.location.X==22)
send("start","active"); pawn.location.X=44; send("back","back"); restored(); assert(pawn.location.X==22)
send("start","active"); pawn.location.X=77; now=112; run(); restored(); assert(pawn.location.X==22)
send("keep","expired"); restored()
send("start","active"); pc.other=obj(4444); run(); restored(); pc.other=nil
for _, value in ipairs({"99","0","-50","5001","999999","1.75","200 300","0200"}) do
    local previous=result
    request="1000 2000 start "..(now+5).." "..key.." 1 "..value
    run()
    assert(previous==result)
    restored()
end
send("start","active:125",nil,125)
pawn.input={X=1,Y=0}; pc.key="PageUp"; pc.boost="LeftShift"
check(6000,0,3375)
send("keep","active:5000",nil,5000)
check(240000,0,135000)
pc.boost=nil; check(4800,0,2700)
pc.boost="RightShift"
send("keep","expired",string.rep("b",32),100)
check(240000,0,135000)
for percent=100,5000,25 do
    send("keep","active:"..percent,nil,percent)
    check(48*percent,0,27*percent)
end
send("keep","active:100",nil,100); check(4800,0,2700)
pc.key=nil; pc.boost=nil; pawn.input=nil
send("off","off"); restored()
print("NoClip v3: 197 turbo steps, invalid input, live changes, release and restore OK")
pawn.fail=true; send("start","error"); restored()
print("NoClip smoke OK")
