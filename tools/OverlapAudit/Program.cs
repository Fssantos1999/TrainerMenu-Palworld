using TrainerMenuExternal;
if (!MemoryReader.TryOpenPalworld(out var mem, out var status, readOnly:true) || mem is null) { Console.WriteLine(status); return; }
using var memory=mem;
if (!GameProfile.MatchesBuild(memory) || !GWorldResolver.TryResolve(memory,out var storage,out status) ||
!memory.TryRead(storage,out ulong world) || !memory.TryRead(world+GameProfile.WorldNetDriver,out ulong driver) || driver!=0)
{ Console.WriteLine("Build ou mundo incompatível"); return; }
if(!NamePoolLocator.TryGetPool(memory,out var pool) || !GameObjectRegistry.TryGetRegistry(memory,out var chunks,out var count,out _)) return;
string Name(ulong obj) => memory.TryRead(obj+0x18,out uint id) && NamePoolLocator.TryReadEntry(memory,pool,id,out var s) ? s : "?";
Console.WriteLine($"WORLD {world:X} objects {count}");
for(int first=0;first<count;first+=GameObjectRegistry.SlotsPerChunk){
int slots=Math.Min(GameObjectRegistry.SlotsPerChunk,count-first);
var entries=new byte[slots*GameObjectRegistry.SlotSize];
if(!memory.TryRead(chunks+(ulong)(first/GameObjectRegistry.SlotsPerChunk)*8,out ulong chunk)|| !memory.TryReadBlock(chunk,entries))continue;
for(int i=0;i<slots;i++){
ulong obj=BitConverter.ToUInt64(entries,i*GameObjectRegistry.SlotSize);
if(!Addressing.IsPlausible(obj)||!memory.TryRead(obj+0x10,out ulong cls)||!Addressing.IsPlausible(cls))continue;
string type=Name(cls);
if(!type.Contains("BuildObjectInstallChecker")&&!type.Contains("BuildObjectOverlapChecker"))continue;
memory.TryRead(obj,out ulong vt);
Console.WriteLine($"{type} {Name(obj)} {obj:X} VT {vt-memory.ModuleBase:X}");
if(type.Contains("InstallChecker") && !Name(obj).StartsWith("Default__")){
foreach(ulong offset in new ulong[]{0x290,0x298,0x2A0,0x2A8}){
memory.TryRead(obj+offset,out ulong value);
Console.WriteLine($"  +{offset:X} {value:X} {Name(value)}");
if(offset==0x2A8 && memory.TryRead(value+0x40,out byte result))Console.WriteLine($"Result {result:X}");
if(offset==0x2A8 && memory.TryRead(value,out ulong vtable) && memory.TryRead(vtable+0x2E8,out ulong method))Console.WriteLine($"strategy {method-memory.ModuleBase:X}");
}
}
if(type.Contains("OverlapChecker")){
memory.TryRead(obj+0x40,out ulong data);
memory.TryRead(obj+0x48,out int length);
Console.WriteLine($"  OverlapBuildObjects={length}");
if(length>0 && length<100 && memory.TryRead(data,out ulong other))Console.WriteLine($"  first={other:X} {Name(other)}");
}
}
}
