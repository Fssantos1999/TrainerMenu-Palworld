
namespace TrainerMenuExternal;
internal sealed partial class TrainerSession
{
    public bool AddInventoryItem(string itemId, int count)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _inventoryItemEditor.Status = "Conecte ao trainer em um mundo solo antes de adicionar itens.";
            return false;
        }

        return _inventoryItemEditor.Add(_memory, _gWorldStorage, controller, itemId, count);
    }

    public bool RemoveInventoryItem(string itemId, int count)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _inventoryItemEditor.Status = "Conecte ao trainer em um mundo solo antes de remover itens.";
            return false;
        }

        return _inventoryItemEditor.Remove(_memory, _gWorldStorage, controller, itemId, count);
    }

    public bool SetInventoryItemTotal(string itemId, int total)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _inventoryItemEditor.Status = "Conecte ao trainer em um mundo solo antes de alterar quantidades.";
            return false;
        }

        return _inventoryItemEditor.SetTotal(_memory, _gWorldStorage, controller, itemId, total);
    }

}
