namespace TrainerMenuExternal;

internal sealed class FreeCrafting(bool fast = false)
{
    private const ulong MasterDataTables = GameProfile.PalGameInstanceMasterDataTables;
    private const ulong MasterRecipeTable = GameProfile.PalMasterDataTablesItemRecipeData;
    private const ulong MasterRecipeAccess = GameProfile.PalMasterDataTablesItemRecipeAccess;
    private const ulong AccessDataTable = GameProfile.PalMasterDataTableAccessDataTable;
    private const ulong RowStruct = GameProfile.DataTableRowStruct;
    private const ulong RowMap = 0x30; // Layout antigo, isolado pela checagem de build suportada.
    private const ulong ParentTables = GameProfile.CompositeDataTableParents;
    private const int SlotSize = 24; // FName, row pointer and TSet hash links
    private const int MaxSlots = 8192;
    private const ulong IngredientOffset = GameProfile.RecipeMaterials;
    private const ulong WorkOffset = GameProfile.RecipeWorkAmount;
    private const int IngredientSize = 12; // FName followed by int32 amount
    private const int IngredientCount = 5;
    private static readonly byte[] NoIngredients = new byte[IngredientSize * IngredientCount];
    private static readonly byte[] MinimalWork = BitConverter.GetBytes(1f);

    private ulong ValueOffset => fast ? WorkOffset : IngredientOffset;
    private byte[] ActiveValue => fast ? MinimalWork : NoIngredients;
    private string FeatureName => fast ? "Fabricação instantânea" : "Fabricação livre";

    private readonly record struct Table(ulong Owner, ulong RowType, ulong SlotsAddress, int Slots, int Holes);
    private readonly record struct Recipe(Table Source, ulong Entry, ulong Key, ulong Row, ulong Product,
        byte[] Original);

    private readonly List<Recipe> _changed = [];
    private List<Table> _tables = [];
    private ulong _world;
    private bool _requested;
    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool requested)
    {
        if (!requested)
        {
            if (_requested)
                Reset(memory);
            return;
        }

        var solo = IsSolo(memory, worldStorage, out var world);
        if (_requested)
        {
            if (_changed.Count != 0 && (!solo || world != _world || _tables.Any(table => !SameTable(memory, table))))
            {
                Status = Restore(memory) ? $"A sessão mudou. Reative {FeatureName}." :
                    "As receitas mudaram. Reinicie o jogo para restaurar os valores.";
            }
            return;
        }

        _requested = true;
        if (!solo)
        {
            Status = $"{FeatureName} requer mundo solo.";
            return;
        }

        if (!TryLocateRecipes(memory, world, out var recipes, out var recipeCount) ||
            !IsSolo(memory, worldStorage, out var currentWorld) || currentWorld != world)
        {
            Status = "Não foi possível validar a tabela de fabricação.";
            return;
        }

        _world = world;
        var current = new byte[ActiveValue.Length];
        foreach (var recipe in recipes)
        {
            var address = recipe.Row + ValueOffset;
            if (!SameRecipe(memory, recipe) || !memory.TryReadBlock(address, current) ||
                !current.AsSpan().SequenceEqual(recipe.Original))
            {
                ReportApplyFailure(memory);
                return;
            }

            _changed.Add(recipe);
            if (!memory.TryWriteBlock(address, ActiveValue))
            {
                ReportApplyFailure(memory);
                return;
            }
        }

        Status = $"{FeatureName} ativa em {recipeCount} receitas.";
    }

    public void Reset(MemoryReader memory)
    {
        if (memory.HasExited)
        {
            _changed.Clear();
            Status = null;
        }
        else
        {
            Status = Restore(memory) ? null : "Reinicie o jogo para restaurar as receitas.";
        }
        _tables.Clear();
        _world = 0;
        _requested = false;
    }

    private void ReportApplyFailure(MemoryReader memory) =>
        Status = Restore(memory) ? $"Não foi possível aplicar {FeatureName}." :
            "Não foi possível restaurar todas as receitas. Reinicie o jogo.";

    private bool Restore(MemoryReader memory)
    {
        var restored = true;
        var current = new byte[ActiveValue.Length];
        foreach (var recipe in _changed)
        {
            var address = recipe.Row + ValueOffset;
            if (!SameRecipe(memory, recipe) || !memory.TryReadBlock(address, current))
            {
                restored = false;
                continue;
            }

            if (current.AsSpan().SequenceEqual(recipe.Original))
                continue;

            if (!current.AsSpan().SequenceEqual(ActiveValue) || !memory.TryWriteBlock(address, recipe.Original))
                restored = false;
        }

        _changed.Clear();
        return restored;
    }

    private bool TryLocateRecipes(MemoryReader memory, ulong world, out List<Recipe> recipes, out int count)
    {
        recipes = [];
        count = 0;
        if (!GameObjectRegistry.IsSupportedExecutable(memory) ||
            !memory.TryRead(world + GameProfile.WorldGameInstance, out ulong instance) || !Addressing.IsPlausible(instance) ||
            !memory.TryRead(instance + MasterDataTables, out ulong master) || !Addressing.IsPlausible(master) ||
            !memory.TryRead(master + MasterRecipeTable, out ulong composite) || !Addressing.IsPlausible(composite) ||
            !memory.TryRead(master + MasterRecipeAccess, out ulong access) || !Addressing.IsPlausible(access) ||
            !memory.TryRead(access + AccessDataTable, out ulong activeTable) || composite != activeTable ||
            !memory.TryRead(composite + RowStruct, out ulong rowType) || !Addressing.IsPlausible(rowType) ||
            !memory.TryRead(composite + ParentTables, out ulong parentList) || !Addressing.IsPlausible(parentList) ||
            !memory.TryRead(composite + ParentTables + 8, out int parentCount) || parentCount is < 1 or > 32)
            return false;

        _tables = [];
        var seen = new HashSet<ulong>();
        if (!TryReadTable(memory, composite, rowType, seen, recipes, out count))
            return false;

        for (var i = 0; i < parentCount; i++)
        {
            if (!memory.TryRead(parentList + (ulong)i * 8, out ulong parent) ||
                !TryReadTable(memory, parent, rowType, seen, recipes, out _))
                return false;
        }
        return true;
    }

    private bool TryReadTable(MemoryReader memory, ulong owner, ulong rowType,
        HashSet<ulong> seen, List<Recipe> recipes, out int count)
    {
        count = 0;
        if (!Addressing.IsPlausible(owner) ||
            !memory.TryRead(owner + RowStruct, out ulong type) || type != rowType)
            return false;

        var header = new byte[0x38];
        if (!memory.TryReadBlock(owner + RowMap, header))
            return false;

        var data = BitConverter.ToUInt64(header, 0);
        var slots = BitConverter.ToInt32(header, 8);
        var capacity = BitConverter.ToInt32(header, 12);
        var bitCount = BitConverter.ToInt32(header, 0x28);
        var holes = BitConverter.ToInt32(header, 0x34);
        if (slots is < 1 or > MaxSlots || capacity < slots || bitCount != slots || holes < 0 || holes >= slots)
            return false;

        var entries = new byte[slots * SlotSize];
        var flags = new byte[((slots + 31) / 32) * 4];
        var flagsAddress = BitConverter.ToUInt64(header, 0x20);
        if (flagsAddress == 0 && flags.Length <= 16)
            header.AsSpan(0x10, flags.Length).CopyTo(flags);
        else if (!memory.TryReadBlock(flagsAddress, flags))
            return false;
        if (!memory.TryReadBlock(data, entries))
            return false;

        var table = new Table(owner, rowType, data, slots, holes);
        var keys = new HashSet<ulong>();
        for (var i = 0; i < slots; i++)
        {
            if ((flags[i / 8] & (1 << (i % 8))) == 0)
                continue;

            var offset = i * SlotSize;
            var key = BitConverter.ToUInt64(entries, offset);
            var row = BitConverter.ToUInt64(entries, offset + 8);
            var original = new byte[ActiveValue.Length];
            if (!keys.Add(key) || !Addressing.IsPlausible(row) ||
                !memory.TryRead(row + 8, out ulong product) ||
                !memory.TryReadBlock(row + ValueOffset, original))
                return false;

            if (fast)
            {
                var work = BitConverter.ToSingle(original);
                if (!float.IsFinite(work) || work < 0f)
                    return false;

                // Preserve recipes whose requirement is already below the positive minimum.
                if (seen.Add(row) && work > 1f)
                    recipes.Add(new Recipe(table, data + (ulong)offset, key, row, product, original));
            }
            else
            {
                for (var j = 0; j < IngredientCount; j++)
                {
                    var amount = BitConverter.ToInt32(original, j * IngredientSize + 8);
                    if (amount is < 0 or > 100000)
                        return false;
                }

                if (seen.Add(row) && !original.AsSpan().SequenceEqual(ActiveValue))
                    recipes.Add(new Recipe(table, data + (ulong)offset, key, row, product, original));
            }

            count++;
        }

        _tables.Add(table);
        return count == slots - holes && SameTable(memory, table);
    }

    private static bool IsSolo(MemoryReader memory, ulong storage, out ulong world) =>
        memory.TryRead(storage, out world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0;

    private static bool SameTable(MemoryReader memory, Table table) =>
        Addressing.IsPlausible(table.Owner) &&
        memory.TryRead(table.Owner + RowStruct, out ulong rowType) && rowType == table.RowType &&
        memory.TryRead(table.Owner + RowMap, out ulong data) && data == table.SlotsAddress &&
        memory.TryRead(table.Owner + RowMap + 8, out int slots) && slots == table.Slots &&
        memory.TryRead(table.Owner + RowMap + 0x34, out int holes) && holes == table.Holes;

    private static bool SameRecipe(MemoryReader memory, Recipe recipe) => SameTable(memory, recipe.Source) &&
        memory.TryRead(recipe.Entry, out ulong key) && key == recipe.Key &&
        memory.TryRead(recipe.Entry + 8, out ulong row) && row == recipe.Row &&
        memory.TryRead(recipe.Row + 8, out ulong product) && product == recipe.Product;
}
