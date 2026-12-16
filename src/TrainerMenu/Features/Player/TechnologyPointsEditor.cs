namespace TrainerMenuExternal;

internal sealed class TechnologyPointsEditor
{
    private const ulong ControllerPlayerState = GameProfile.ControllerPlayerState;
    private const ulong PlayerStateTechnologyData = GameProfile.PlayerStateTechnologyData;
    private const ulong TechnologyPointOffset = GameProfile.TechnologyPoint;
    private const ulong AncientTechnologyPointOffset = GameProfile.AncientTechnologyPoint;
    private const int MaximumPointValue = 999999;

    public string Status { get; internal set; } = "Conecte ao jogo para ler os pontos.";

    public bool TryRead(MemoryReader memory, ulong worldStorage, ulong controller, out int regular, out int ancient)
    {
        regular = ancient = 0;
        if (!TryLocate(memory, worldStorage, controller, out var data, out var status))
        {
            Status = status;
            return false;
        }

        if (!TryReadValues(memory, data, out regular, out ancient))
        {
            Status = "Os saldos de tecnologia não passaram na validação.";
            return false;
        }

        Status = "Saldos lidos do personagem local.";
        return true;
    }

    public bool Apply(MemoryReader memory, ulong worldStorage, ulong controller, int regular, int ancient)
    {
        if (regular is < 0 or > MaximumPointValue || ancient is < 0 or > MaximumPointValue)
        {
            Status = $"Informe valores entre 0 e {MaximumPointValue:N0}.";
            return false;
        }

        if (!TryLocate(memory, worldStorage, controller, out var data, out var status) ||
            !TryReadValues(memory, data, out var originalRegular, out var originalAncient))
        {
            Status = status.Length == 0 ? "Não foi possível validar os saldos atuais." : status;
            return false;
        }

        var regularAddress = data + TechnologyPointOffset;
        var ancientAddress = data + AncientTechnologyPointOffset;
        if (!memory.TryWrite(regularAddress, regular))
        {
            Status = "Não foi possível atualizar os pontos de tecnologia.";
            return false;
        }

        if (!memory.TryWrite(ancientAddress, ancient))
        {
            memory.TryWrite(regularAddress, originalRegular);
            Status = "A alteração foi revertida porque o segundo saldo não pôde ser atualizado.";
            return false;
        }

        if (!memory.TryRead(regularAddress, out int verifiedRegular) || verifiedRegular != regular ||
            !memory.TryRead(ancientAddress, out int verifiedAncient) || verifiedAncient != ancient)
        {
            memory.TryWrite(regularAddress, originalRegular);
            memory.TryWrite(ancientAddress, originalAncient);
            Status = "A verificação falhou; os saldos originais foram restaurados.";
            return false;
        }

        Status = "Saldos gravados no personagem local. Reabra a tela de tecnologia para atualizar a interface do jogo.";
        return true;
    }

    private static bool TryLocate(MemoryReader memory, ulong worldStorage, ulong controller, out ulong data, out string status)
    {
        data = 0;
        if (!GameProfile.MatchesBuild(memory))
        {
            status = "O editor de pontos não reconhece este build do Palworld.";
            return false;
        }

        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) || netDriver != 0)
        {
            status = "O editor de pontos está disponível somente em mundo solo.";
            return false;
        }

        if (!Addressing.IsPlausible(controller) ||
            !memory.TryRead(controller + ControllerPlayerState, out ulong playerState) || !Addressing.IsPlausible(playerState) ||
            !memory.TryRead(playerState + PlayerStateTechnologyData, out data) || !Addressing.IsPlausible(data))
        {
            status = "Os dados de tecnologia do personagem local ainda não estão disponíveis.";
            return false;
        }

        status = string.Empty;
        return true;
    }

    private static bool TryReadValues(MemoryReader memory, ulong data, out int regular, out int ancient)
    {
        regular = ancient = 0;
        return memory.TryRead(data + TechnologyPointOffset, out regular) &&
               memory.TryRead(data + AncientTechnologyPointOffset, out ancient) &&
               regular is >= 0 and <= MaximumPointValue && ancient is >= 0 and <= MaximumPointValue;
    }
}
