using System.Globalization;
using System.Text;
using TrainerMenuExternal;

const uint assetClassName = 0x520EF;
const ulong itemMapOffset = 0x30;
const ulong staticItemIdOffset = 0x28;
const int entryStride = 24;
var catalog = PalItemCatalog.Items;
Console.WriteLine($"Catálogo: {catalog.Count} IDs distintos, {catalog.Count(item => item.Category != "structure")} exibidos na tela de inventário.");
if (!MemoryReader.TryOpenPalworld(out var process, out var status, readOnly: true) || process is null)
    return Fail(status);

using var memory = process;
if (!GWorldResolver.TryResolve(memory, out var storage, out status))
    return Fail(status);
if (!memory.TryRead(storage, out ulong world) || !Addressing.IsPlausible(world) ||
    !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0)
    return Fail("O jogo precisa estar em mundo solo.");
if (!NamePoolLocator.TryGetPool(memory, out var pool))
    return Fail("A tabela de nomes não passou na validação.");
if (!GameObjectRegistry.TryGetRegistry(memory, out var chunks, out var count, out _))
    return Fail("Não foi possível ler o registro de objetos.");

var assets = new List<ulong>();
var objectHeader = new byte[0x20];
for (var first = 0; first < count; first += GameObjectRegistry.SlotsPerChunk)
{
    var slots = Math.Min(GameObjectRegistry.SlotsPerChunk, count - first);
    var entries = new byte[slots * GameObjectRegistry.SlotSize];
    if (!memory.TryRead(chunks + (ulong)(first / GameObjectRegistry.SlotsPerChunk) * 8, out ulong chunk) ||
        !memory.TryReadBlock(chunk, entries))
        return Fail("O registro mudou durante a leitura.");
    for (var index = 0; index < slots; index++)
    {
        var candidate = BitConverter.ToUInt64(entries, index * GameObjectRegistry.SlotSize);
        if (!Addressing.IsPlausible(candidate) || !memory.TryReadBlock(candidate, objectHeader) ||
            BitConverter.ToInt32(objectHeader, 12) != first + index)
            continue;
        var type = BitConverter.ToUInt64(objectHeader, 0x10);
        if (Addressing.IsPlausible(type) && memory.TryRead(type + 0x18, out uint name) && name == assetClassName &&
            NamePoolLocator.TryReadEntry(memory, pool, BitConverter.ToUInt32(objectHeader, 0x18), out var objectName) &&
            objectName == "DA_StaticItemDataAsset")
            assets.Add(candidate);
    }
}
if (assets.Count != 1 ||
    !NamePoolLocator.TryReadEntry(memory, pool, assetClassName, out var className) || className != "PalStaticItemDataAsset")
    return Fail($"Não foi possível confirmar a tabela estática de itens. Objetos candidatos: {assets.Count}.");

var map = assets[0] + itemMapOffset;
var header = new byte[0x38];
if (!memory.TryReadBlock(map, header))
    return Fail("Não foi possível ler o cabeçalho da tabela.");
var slotsAddress = BitConverter.ToUInt64(header, 0);
var slotCount = BitConverter.ToInt32(header, 8);
var capacity = BitConverter.ToInt32(header, 12);
var bitCount = BitConverter.ToInt32(header, 0x28);
var holes = BitConverter.ToInt32(header, 0x34);
if (slotCount is < 1 or > 100000 || capacity < slotCount || bitCount != slotCount || holes < 0 || holes >= slotCount)
    return Fail("O layout da tabela diverge do perfil da build.");
var keys = new byte[slotCount * entryStride];
var flags = new byte[((slotCount + 31) / 32) * 4];
var flagsAddress = BitConverter.ToUInt64(header, 0x20);
if (flagsAddress == 0 && flags.Length <= 16)
    header.AsSpan(0x10, flags.Length).CopyTo(flags);
else if (!memory.TryReadBlock(flagsAddress, flags))
    return Fail("Não foi possível ler os índices da tabela.");
if (!memory.TryReadBlock(slotsAddress, keys))
    return Fail("Não foi possível ler as chaves da tabela.");

var gameItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var sentinelCount = 0;
for (var index = 0; index < slotCount; index++)
{
    if ((flags[index / 8] & (1 << (index % 8))) == 0)
        continue;
    var offset = index * entryStride;
    var nameId = BitConverter.ToUInt32(keys, offset);
    var number = BitConverter.ToInt32(keys, offset + 4);
    var item = BitConverter.ToUInt64(keys, offset + 8);
    if (nameId == 0 && number == 0 && item == 0)
    {
        sentinelCount++;
        continue;
    }
    if (number < 0 || !NamePoolLocator.TryReadEntry(memory, pool, nameId, out var name))
        return Fail($"Não foi possível ler a chave da entrada {index} (FName {nameId:X}, número {number}).");
    if (!Addressing.IsPlausible(item) || !memory.TryRead(item + staticItemIdOffset, out ulong itemId))
        return Fail($"Não foi possível ler o registro de {name} na entrada {index}.");
    if (itemId != BitConverter.ToUInt64(keys, offset))
        return Fail($"A chave de {name} na entrada {index} difere do campo ID do registro ({itemId:X}).");
    if (number > 0)
        name += "_" + (number - 1).ToString(CultureInfo.InvariantCulture);
    if (!gameItems.Add(name))
        return Fail("A tabela retornou um ID duplicado.");
}
var latestHeader = new byte[header.Length];
if (gameItems.Count + sentinelCount != slotCount - holes || !memory.TryReadBlock(map, latestHeader) ||
    !header.AsSpan().SequenceEqual(latestHeader) || !memory.TryRead(storage, out ulong currentWorld) || currentWorld != world)
    return Fail("A tabela ou o mundo mudou durante a auditoria.");

var path = Path.GetFullPath(args.Length == 1 ? args[0] : "auditoria-itens.tsv");
using (var writer = new StreamWriter(path, false, new UTF8Encoding(true)))
{
    writer.WriteLine("id\tnome\tcategoria\tresultado");
    foreach (var entry in catalog)
        writer.WriteLine($"{entry.Id}\t{entry.Name}\t{entry.Category}\t{(gameItems.Contains(entry.Id) ? "confirmado" : "ausente")}");
}
var confirmed = catalog.Count(entry => gameItems.Contains(entry.Id));
Console.WriteLine($"Tabela do jogo: {gameItems.Count} IDs. Catálogo: {confirmed} confirmados e {catalog.Count - confirmed} ausentes.");
Console.WriteLine($"SFBow: {(gameItems.Contains("SFBow") ? "confirmado" : "ausente")}.");
Console.WriteLine(path);
return 0;

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
