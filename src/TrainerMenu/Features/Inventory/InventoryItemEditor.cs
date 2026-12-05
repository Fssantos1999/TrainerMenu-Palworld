using System.Text.RegularExpressions;

namespace TrainerMenuExternal;

internal sealed class InventoryItemEditor
{
    private const ulong ControllerPlayerState = 0x298;
    private const ulong PlayerStateInventoryData = 0x638;
    private const ulong ClassSuperStruct = 0x40;
    private const int MaximumItemCount = 9999;
    private const ulong ObjectRegistryOffset = 0x9520980;
    private const int SlotsPerChunk = 65536;
    private const int SlotSize = 24;
    private const int MaximumChunks = 32;
    private readonly Dictionary<(int ProcessId, ulong ModuleBase), InventoryFunctions> _functions = [];

    private readonly record struct InventoryFunctions(ulong AddItem, ulong CountItem, ulong GetContainer,
        ulong DisposeItem, uint NetworkItemClass);

    public string Status { get; internal set; } = "Conecte ao jogo em uma sessão solo.";

    public bool Add(MemoryReader memory, ulong worldStorage, ulong controller, string itemId, int count)
    {
        itemId = itemId.Trim();
        if (count is < 1 or > MaximumItemCount)
        {
            Status = $"A quantidade deve ficar entre 1 e {MaximumItemCount:N0}.";
            return false;
        }

        if (itemId.Length is < 1 or > 128 || !Regex.IsMatch(itemId, "^[A-Za-z0-9_]+$"))
        {
            Status = "Informe o ID interno do item usando letras, números ou sublinhado.";
            return false;
        }

        if (!IsSupportedSoloWorld(memory, worldStorage))
        {
            Status = "Adicionar itens está disponível somente no Palworld Steam 1.0.5, em mundo solo.";
            return false;
        }

        if (!TryGetInventoryData(memory, controller, out var inventoryData, out var componentError))
        {
            Status = componentError;
            return false;
        }

        if (!FNameReader.TryResolveFName(memory, itemId, out var itemNameId, out var itemNameNumber))
        {
            Status = "Esse ID não foi encontrado nos nomes carregados do jogo. Confira a grafia e tente novamente.";
            return false;
        }

        if (!TryGetInventoryFunctions(memory, out var functions))
        {
            Status = "As funções de leitura e adição do inventário não foram encontradas neste build. Nenhuma alteração foi feita.";
            return false;
        }

        if (!TryReadItemCount(memory, inventoryData, functions.CountItem, itemNameId, itemNameNumber, out var countBefore))
        {
            Status = "Não foi possível ler a quantidade atual do item. Nenhuma alteração foi feita.";
            return false;
        }

        // AddItem_ServerInternal(FName, int32, bool, float, bool) returns an
        // EPalItemOperationResult byte at offset 0x15 in this 22-byte struct.
        var parameters = new byte[22];
        BitConverter.GetBytes(itemNameId).CopyTo(parameters, 0);
        BitConverter.GetBytes(itemNameNumber).CopyTo(parameters, 4);
        BitConverter.GetBytes(count).CopyTo(parameters, 8);
        BitConverter.GetBytes(0f).CopyTo(parameters, 0x10); // LogDelay
        parameters[0x14] = 0; // bNotifyLog=false; evita executar a notificação interna do item
        if (!FastTravelEditor.TryCallFunction(memory, inventoryData, functions.AddItem, parameters, out var result) ||
            result.Length <= 0x15)
        {
            Status = "A chamada ao jogo não terminou corretamente. Confira o inventário antes de tentar de novo.";
            return false;
        }

        var operationResult = result[0x15];
        if (!TryReadItemCount(memory, inventoryData, functions.CountItem, itemNameId, itemNameNumber, out var countAfter))
        {
            Status = $"A função retornou {DescribeOperationResult(operationResult)} (código {operationResult}), mas não foi possível confirmar a quantidade. Confira o inventário antes de repetir.";
            return false;
        }

        var added = countAfter - countBefore;
        if (added == count)
        {
            Status = operationResult == 0
                ? $"Confirmado: +{added:N0} × {itemId} (total: {countAfter:N0})."
                : $"A quantidade mudou +{added:N0} × {itemId} (total: {countAfter:N0}), mas o jogo retornou {DescribeOperationResult(operationResult)} (código {operationResult}). Confira antes de repetir.";
            return operationResult == 0;
        }

        if (added > 0)
        {
            Status = $"A quantidade mudou +{added:N0} após pedir {count:N0} × {itemId} (total: {countAfter:N0}); retorno: {DescribeOperationResult(operationResult)} (código {operationResult}). Confira antes de repetir.";
            return false;
        }

        Status = added < 0
            ? $"A quantidade de {itemId} diminuiu {Math.Abs(added):N0} durante a operação (total: {countAfter:N0}); retorno: {DescribeOperationResult(operationResult)}. Confira o inventário."
            : operationResult == 0
                ? $"O jogo retornou sucesso, mas a quantidade de {itemId} não aumentou. Confira o inventário antes de repetir."
            : $"O jogo não adicionou {itemId}: {DescribeOperationResult(operationResult)} (código {operationResult}; total: {countAfter:N0}).";
        return false;
    }

    public bool Remove(MemoryReader memory, ulong worldStorage, ulong controller, string itemId, int count)
    {
        itemId = itemId.Trim();
        if (count is < 1 or > MaximumItemCount)
        {
            Status = $"A quantidade deve ficar entre 1 e {MaximumItemCount:N0}.";
            return false;
        }
        if (!TryPrepareOperation(memory, worldStorage, controller, itemId, out var inventoryData, out var itemNameId,
                out var itemNameNumber, out var functions))
            return false;
        if (!TryReadItemCount(memory, inventoryData, functions.CountItem, itemNameId, itemNameNumber, out var countBefore))
        {
            Status = "Não foi possível ler a quantidade atual. Nenhuma alteração foi feita.";
            return false;
        }
        if (countBefore < count)
        {
            Status = $"Quantidade insuficiente: {itemId} tem {countBefore:N0} e foram solicitados {count:N0}.";
            return false;
        }
        if (!TryGetItemContainer(memory, inventoryData, functions.GetContainer, itemNameId, itemNameNumber, out var container) ||
            !TryFindItemSlots(memory, container, itemNameId, itemNameNumber, out var slots) || slots.Count == 0)
        {
            Status = "Não foi possível localizar com segurança os slots desse item no inventário. Nenhuma alteração foi feita.";
            return false;
        }
        if (!TryGetDisposeFunction(memory, controller, functions, out var disposeObject))
        {
            Status = "A função local de descarte não está disponível neste build. Nenhuma alteração foi feita.";
            return false;
        }

        var remaining = count;
        foreach (var slot in slots)
        {
            var take = Math.Min(remaining, slot.StackCount);
            if (take <= 0)
                continue;
            var parameters = new byte[40];
            Guid.NewGuid().ToByteArray().CopyTo(parameters, 0);
            slot.ContainerId.CopyTo(parameters, 0x10);
            BitConverter.GetBytes(slot.SlotIndex).CopyTo(parameters, 0x20);
            BitConverter.GetBytes(take).CopyTo(parameters, 0x24);
            if (!FastTravelEditor.TryCallFunction(memory, disposeObject, functions.DisposeItem, parameters, out _))
            {
                Status = "O jogo não confirmou a chamada de remoção. Confira o inventário antes de repetir.";
                return false;
            }
            remaining -= take;
            if (remaining == 0)
                break;
        }

        if (!TryReadItemCount(memory, inventoryData, functions.CountItem, itemNameId, itemNameNumber, out var countAfter))
        {
            Status = "A remoção foi solicitada, mas não foi possível confirmar o total. Confira o inventário antes de repetir.";
            return false;
        }
        var removed = countBefore - countAfter;
        if (removed == count)
        {
            Status = $"Confirmado: −{removed:N0} × {itemId} (total: {countAfter:N0}).";
            return true;
        }
        Status = removed > 0
            ? $"O total mudou −{removed:N0} após solicitar {count:N0} × {itemId} (total: {countAfter:N0}). Confira o inventário antes de repetir."
            : "O jogo ainda não refletiu a remoção solicitada. Confira o inventário antes de repetir.";
        return false;
    }

    public bool SetTotal(MemoryReader memory, ulong worldStorage, ulong controller, string itemId, int targetCount)
    {
        if (targetCount is < 0 or > MaximumItemCount)
        {
            Status = $"A quantidade total deve ficar entre 0 e {MaximumItemCount:N0}.";
            return false;
        }
        itemId = itemId.Trim();
        if (!TryPrepareOperation(memory, worldStorage, controller, itemId, out var inventoryData, out var itemNameId,
                out var itemNameNumber, out var functions))
            return false;
        if (!TryReadItemCount(memory, inventoryData, functions.CountItem, itemNameId, itemNameNumber, out var currentCount))
        {
            Status = "Não foi possível ler a quantidade atual do item.";
            return false;
        }
        if (currentCount == targetCount)
        {
            Status = $"{itemId} já está na quantidade total solicitada ({targetCount:N0}).";
            return true;
        }
        var difference = Math.Abs((long)targetCount - currentCount);
        if (difference > MaximumItemCount)
        {
            Status = "A diferença excede o limite seguro de uma operação. Ajuste o total em etapas de até 9.999 unidades.";
            return false;
        }
        if (targetCount > currentCount)
            return Add(memory, worldStorage, controller, itemId, (int)difference);
        return Remove(memory, worldStorage, controller, itemId, (int)difference);
    }

    private bool TryPrepareOperation(MemoryReader memory, ulong worldStorage, ulong controller, string itemId,
        out ulong inventoryData, out uint itemNameId, out int itemNameNumber, out InventoryFunctions functions)
    {
        inventoryData = 0;
        itemNameId = 0;
        itemNameNumber = 0;
        functions = default;
        if (itemId.Length is < 1 or > 128 || !Regex.IsMatch(itemId, "^[A-Za-z0-9_]+$"))
        {
            Status = "Informe um ID interno válido para o item.";
            return false;
        }
        if (!IsSupportedSoloWorld(memory, worldStorage))
        {
            Status = "A alteração de itens está disponível somente no Palworld Steam 1.0.5, em mundo solo.";
            return false;
        }
        if (!TryGetInventoryData(memory, controller, out inventoryData, out var componentError))
        {
            Status = componentError;
            return false;
        }
        if (!FNameReader.TryResolveFName(memory, itemId, out itemNameId, out itemNameNumber))
        {
            Status = "Esse ID não foi encontrado nos nomes carregados do jogo. Confira a grafia e a versão do catálogo.";
            return false;
        }
        if (!TryGetInventoryFunctions(memory, out functions))
        {
            Status = "As funções de inventário necessárias não foram encontradas neste build. Nenhuma alteração foi feita.";
            return false;
        }
        return true;
    }

    private static bool TryGetItemContainer(MemoryReader memory, ulong inventoryData, ulong function,
        uint itemNameId, int itemNameNumber, out ulong container)
    {
        container = 0;
        var parameters = new byte[17];
        BitConverter.GetBytes(itemNameId).CopyTo(parameters, 0);
        BitConverter.GetBytes(itemNameNumber).CopyTo(parameters, 4);
        if (!FastTravelEditor.TryCallFunction(memory, inventoryData, function, parameters, out var result) ||
            result.Length < 17 || result[0x10] == 0)
            return false;
        container = BitConverter.ToUInt64(result, 8);
        return Addressing.IsPlausible(container);
    }

    private static bool TryFindItemSlots(MemoryReader memory, ulong container, uint itemNameId, int itemNameNumber,
        out List<ItemSlot> matchingSlots)
    {
        matchingSlots = [];
        var containerId = new byte[16];
        if (!memory.TryRead(container + 0x70, out ulong data) || !memory.TryRead(container + 0x78, out int count) ||
            !Addressing.IsPlausible(data) || count is < 1 or > 10000 ||
            !memory.TryReadBlock(container + 0x38, containerId))
            return false;
        for (var i = 0; i < count; i++)
        {
            if (!memory.TryRead(data + (ulong)i * sizeof(ulong), out ulong slot) || !Addressing.IsPlausible(slot) ||
                !memory.TryRead(slot + 0x12C, out uint nameId) || !memory.TryRead(slot + 0x130, out int nameNumber) ||
                !memory.TryRead(slot + 0x154, out int stackCount))
                return false;
            if (nameId == itemNameId && nameNumber == itemNameNumber && stackCount > 0 &&
                memory.TryRead(slot + 0x118, out int slotIndex))
                matchingSlots.Add(new ItemSlot(containerId, slotIndex, stackCount));
        }
        return true;
    }

    private static bool TryGetDisposeFunction(MemoryReader memory, ulong controller, InventoryFunctions functions,
        out ulong disposeObject)
    {
        disposeObject = 0;
        const ulong controllerTransmitter = 0x870;
        const ulong transmitterItemComponent = 0x2E8;
        return memory.TryRead(controller + controllerTransmitter, out ulong transmitter) && Addressing.IsPlausible(transmitter) &&
               memory.TryRead(transmitter + transmitterItemComponent, out disposeObject) && Addressing.IsPlausible(disposeObject) &&
               IsObjectOfClass(memory, disposeObject, functions.NetworkItemClass);
    }

    private readonly record struct ItemSlot(byte[] ContainerId, int SlotIndex, int StackCount);

    private static bool TryReadItemCount(MemoryReader memory, ulong inventoryData, ulong countFunction,
        uint itemNameId, int itemNameNumber, out long count)
    {
        count = 0;
        var parameters = new byte[16];
        BitConverter.GetBytes(itemNameId).CopyTo(parameters, 0);
        BitConverter.GetBytes(itemNameNumber).CopyTo(parameters, 4);
        if (!FastTravelEditor.TryCallFunction(memory, inventoryData, countFunction, parameters, out var result) ||
            result.Length < 16)
            return false;

        count = BitConverter.ToInt64(result, 8);
        return count >= 0;
    }

    private static string DescribeOperationResult(byte result) => result switch
    {
        0 => "sucesso",
        1 => "nenhuma alteração necessária",
        2 => "gerenciador do inventário encerrado",
        3 => "dados do inventário indisponíveis",
        4 or 5 or 6 => "limite de slots ou pilha atingido",
        7 or 8 or 13 or 14 => "contêiner ou slot não encontrado",
        9 or 10 => "contêiner incompatível",
        11 or 12 => "falha ao criar dados do item",
        15 or 32 => "ID do item não reconhecido neste build",
        16 => "espaço insuficiente no inventário",
        17 or 18 or 19 or 20 or 21 or 23 or 24 or 25 => "operação de itens inválida",
        22 => "slot local indisponível",
        26 or 27 or 29 => "operação bloqueada pelas regras do jogo",
        28 => "personagem ainda não pode controlar o inventário",
        30 => "item recebido diferente do solicitado",
        31 => "inventário ocupado por outra transação",
        33 or 34 => "falha interna do inventário",
        _ => $"UnknownResult({result})"
    };

    private static bool IsSupportedSoloWorld(MemoryReader memory, ulong worldStorage) =>
        GameObjectRegistry.IsSupportedExecutable(memory) &&
        memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;

    internal static bool TryGetInventoryData(MemoryReader memory, ulong controller, out ulong inventoryData, out string error)
    {
        inventoryData = 0;
        error = "Os dados locais do inventário ainda não estão disponíveis.";
        if (!FNameReader.TryFindNameIndices(memory,
                ["PalPlayerController", "PalPlayerState", "PalPlayerInventoryData"], out var names))
        {
            error = "Não foi possível localizar as classes locais do inventário na memória.";
            return false;
        }

        if (!IsObjectOfClass(memory, controller, names["PalPlayerController"]))
        {
            error = "O controlador local do Palworld ainda não está pronto. Aguarde alguns segundos e atualize a lista.";
            return false;
        }

        if (!memory.TryRead(controller + ControllerPlayerState, out ulong playerState) ||
            !IsObjectOfClass(memory, playerState, names["PalPlayerState"]))
        {
            error = "O PlayerState local ainda não está disponível.";
            return false;
        }

        if (!memory.TryRead(playerState + PlayerStateInventoryData, out inventoryData) ||
            !IsObjectOfClass(memory, inventoryData, names["PalPlayerInventoryData"]))
        {
            error = "O inventário do personagem ainda não foi inicializado.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool IsObjectOfClass(MemoryReader memory, ulong address, uint expectedClassName)
    {
        if (!Addressing.IsPlausible(address) ||
            !memory.TryRead(address + 0x10, out ulong classAddress) || !Addressing.IsPlausible(classAddress))
            return false;

        // Os objetos podem ser instâncias de classes geradas pelo jogo. Aceitar a
        // hierarquia até a classe base evita rejeitar subclasses válidas.
        var current = classAddress;
        for (var depth = 0; depth < 16 && Addressing.IsPlausible(current); depth++)
        {
            if (!memory.TryRead(current + 0x18, out uint nameId))
                return false;
            if (nameId == expectedClassName)
                return true;
            if (!memory.TryRead(current + ClassSuperStruct, out current))
                return false;
        }

        return false;
    }

    private bool TryGetInventoryFunctions(MemoryReader memory, out InventoryFunctions functions)
    {
        functions = default;
        var cacheKey = (memory.ProcessId, memory.ModuleBase);
        if (_functions.TryGetValue(cacheKey, out functions))
            return true;

        if (!FNameReader.TryFindNameIndices(memory,
                ["Function", "AddItem_ServerInternal", "CountItemNum64", "TryGetContainerFromStaticItemID",
                    "PalPlayerInventoryData", "PalNetworkItemComponent", "RequestDispose_ToServer"], out var names) ||
            !FastTravelEditor.TryGetRegistry(memory, out var chunkList, out var count, out _))
            return false;

        var functionClassId = names["Function"];
        var addItemNameId = names["AddItem_ServerInternal"];
        var countItemNameId = names["CountItemNum64"];
        var getContainerNameId = names["TryGetContainerFromStaticItemID"];
        var disposeNameId = names["RequestDispose_ToServer"];
        var ownerClassId = names["PalPlayerInventoryData"];
        var networkItemClassId = names["PalNetworkItemComponent"];
        var foundAddItem = 0UL;
        var foundCountItem = 0UL;
        var foundGetContainer = 0UL;
        var foundDisposeItem = 0UL;
        for (var first = 0; first < count; first += SlotsPerChunk)
        {
            var slots = Math.Min(SlotsPerChunk, count - first);
            var entries = new byte[slots * SlotSize];
            if (!memory.TryRead(chunkList + (ulong)(first / SlotsPerChunk) * sizeof(ulong), out ulong chunk) ||
                !Addressing.IsPlausible(chunk) || !memory.TryReadBlock(chunk, entries))
                return false;

            var header = new byte[0x28];
            for (var index = 0; index < slots; index++)
            {
                var candidate = BitConverter.ToUInt64(entries, index * SlotSize);
                if (!Addressing.IsPlausible(candidate) || !memory.TryReadBlock(candidate, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + index)
                    continue;

                var nameId = BitConverter.ToUInt32(header, 0x18);
                if (nameId != addItemNameId && nameId != countItemNameId &&
                    nameId != getContainerNameId && nameId != disposeNameId)
                    continue;

                var functionClass = BitConverter.ToUInt64(header, 0x10);
                var outer = BitConverter.ToUInt64(header, 0x20);
                var expectedOwnerClass = nameId == disposeNameId ? networkItemClassId : ownerClassId;
                if (!Addressing.IsPlausible(functionClass) || !Addressing.IsPlausible(outer) ||
                    !memory.TryRead(functionClass + 0x18, out uint actualFunctionClass) || actualFunctionClass != functionClassId ||
                    !memory.TryRead(outer + 0x18, out uint actualOwnerClass) || actualOwnerClass != expectedOwnerClass)
                    continue;

                if (nameId == addItemNameId)
                {
                    if (foundAddItem != 0)
                        return false;
                    foundAddItem = candidate;
                }
                else if (nameId == countItemNameId)
                {
                    if (foundCountItem != 0)
                        return false;
                    foundCountItem = candidate;
                }
                else if (nameId == getContainerNameId)
                {
                    if (foundGetContainer != 0)
                        return false;
                    foundGetContainer = candidate;
                }
                else
                {
                    if (foundDisposeItem != 0)
                        return false;
                    foundDisposeItem = candidate;
                }
            }
        }

        if (foundAddItem == 0 || foundCountItem == 0 || foundGetContainer == 0 || foundDisposeItem == 0)
            return false;

        functions = new InventoryFunctions(foundAddItem, foundCountItem, foundGetContainer,
            foundDisposeItem, networkItemClassId);
        _functions[cacheKey] = functions;
        return true;
    }
}
