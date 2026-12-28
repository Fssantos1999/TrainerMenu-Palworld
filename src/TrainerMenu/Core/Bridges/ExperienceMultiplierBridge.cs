using System.IO.MemoryMappedFiles;

namespace TrainerMenuExternal;

internal sealed class ExperienceMultiplierBridge : IDisposable
{
    internal const string ModuleFileName = "TrainerExpBridge_1_4_11.dll";
    private const ulong AwardEntryRva = 0x2F49600;
    private const int SharedSize = 48;
    private const int Magic = 0x54504558;
    private const int Version = 6;
    private const long RecipientRatesOffset = 8;
    private const long StatusOffset = 16;
    private const long LastPlayerExpOffset = 32;
    private const long LastPartyExpOffset = 40;
    private readonly MemoryMappedFile? _mapping;
    private readonly MemoryMappedViewAccessor? _view;
    private bool _injected;
    private string _initializationStatus;

    private ExperienceMultiplierBridge(MemoryMappedFile? mapping, MemoryMappedViewAccessor? view, string status, bool injected)
    {
        _mapping = mapping;
        _view = view;
        _initializationStatus = status;
        _injected = injected;
    }

    public static ExperienceMultiplierBridge Create(MemoryReader memory)
    {
        if (!GameObjectRegistry.IsSupportedExecutable(memory))
            return new(null, null, "EXP indisponível nesta build. Biblioteca antiga bloqueada.", false);
        var name = $"Local\\TrainerMenuPrivateExp6_{memory.ProcessId}_{Environment.ProcessId}";
        var entry = new byte[13];
        if (!memory.TryReadBlock(memory.ModuleBase + AwardEntryRva, entry))
            return new(null, null, "Não foi possível ler a rotina de EXP. Reconecte o trainer.", false);

        ReadOnlySpan<byte> expected = [0x4D, 0x85, 0xC0, 0x0F, 0x84, 0xAE, 0x02, 0, 0, 0x48, 0x8B, 0xC4, 0x48];
        if (!entry.AsSpan().SequenceEqual(expected))
        {
            var alreadyPatched = entry[0] == 0xE9 && entry.AsSpan(5).SequenceEqual(expected[5..]);
            if (alreadyPatched && TryReconnect(memory, name) is { } current)
                return current;
            var reason = alreadyPatched
                ? "Não foi possível iniciar a EXP. Outro interceptador já está ativo. Salve e reinicie o Palworld."
                : "A rotina de EXP diverge do perfil desta build. O multiplicador está indisponível.";
            return new(null, null, reason, false);
        }

        var modulePath = Path.Combine(AppContext.BaseDirectory, ModuleFileName);
        if (!File.Exists(modulePath))
            return new(null, null, $"Módulo nativo não encontrado: {ModuleFileName}. Extraia o ZIP inteiro.", false);

        MemoryMappedFile? mapping = null;
        MemoryMappedViewAccessor? view = null;
        try
        {
            mapping = MemoryMappedFile.CreateOrOpen(name, SharedSize, MemoryMappedFileAccess.ReadWrite);
            view = mapping.CreateViewAccessor(0, SharedSize, MemoryMappedFileAccess.ReadWrite);
            view.Write(RecipientRatesOffset, 0L);
            if (view.ReadInt32(0) != Magic || view.ReadInt32(4) != Version)
            {
                view.Write(4, Version);
                view.Write(StatusOffset, 0);
                view.Write(20, memory.ProcessId);
                view.Write(24, Environment.ProcessId);
                view.Write(0, Magic);
            }

            if (!memory.TryInjectDll(modulePath, out var status))
                return new ExperienceMultiplierBridge(mapping, view, status, false);
            return new ExperienceMultiplierBridge(mapping, view, status, true);
        }
        catch (Exception ex)
        {
            view?.Dispose();
            mapping?.Dispose();
            return new ExperienceMultiplierBridge(null, null, $"Não foi possível inicializar o controle nativo: {ex.Message}", false);
        }
    }

    private static ExperienceMultiplierBridge? TryReconnect(MemoryReader memory, string name)
    {
        MemoryMappedFile? mapping = null;
        MemoryMappedViewAccessor? view = null;
        try
        {
            mapping = MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.ReadWrite);
            view = mapping.CreateViewAccessor(0, SharedSize, MemoryMappedFileAccess.ReadWrite);
            if (view.ReadInt32(0) == Magic && view.ReadInt32(4) == Version &&
                view.ReadInt32(20) == memory.ProcessId && view.ReadInt32(24) == Environment.ProcessId &&
                view.ReadInt32(StatusOffset) is 2 or 6)
            {
                var bridge = new ExperienceMultiplierBridge(mapping, view, "Bridge de EXP reconectado.", true);
                mapping = null;
                view = null;
                return bridge;
            }
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        finally
        {
            view?.Dispose();
            mapping?.Dispose();
        }
    }

    public string GetStatus()
    {
        if (!_injected)
            return _initializationStatus;

        try
        {
            if (_view is null)
                return _initializationStatus;
            var state = _view.ReadInt32(StatusOffset);
            var rates = _view.ReadInt64(RecipientRatesOffset);
            return state switch
            {
                1 => "Preparando o multiplicador de EXP para mundo solo.",
                2 => DescribeWaitingForAward(rates),
                3 => "O bridge n\u00E3o reconheceu o execut\u00E1vel/perfil do jogo.",
                5 => "N\u00E3o foi poss\u00EDvel instalar o interceptador de EXP.",
                6 => rates != 0
                    ? DescribeLastAward((uint)rates != 0 ? _view.ReadInt64(LastPlayerExpOffset) : 0,
                        (rates >> 32) != 0 ? _view.ReadInt64(LastPartyExpOffset) : 0)
                    : DescribeWaitingForAward(rates),
                8 => "O bridge parou durante a inicializa\u00E7\u00E3o; reinicie o jogo e conecte novamente.",
                9 => "Não foi possível confirmar a proteção ou o cache da página de EXP. Reinicie o jogo.",
                _ => _initializationStatus
            };
        }
        catch (ObjectDisposedException)
        {
            return "Bridge nativo desconectado.";
        }
    }

    private static string DescribeLastAward(long player, long pal)
    {
        var playerText = player > 0 ? $"+{player:N0}" : "aguardando";
        var palText = pal > 0 ? $"+{pal:N0}" : "aguardando";
        return $"Última EXP ajustada | Personagem: {playerText} | Pal da equipe: {palText}";
    }

    private static string DescribeWaitingForAward(long rates) => rates == 0
        ? "Rotina de EXP pronta. Ganhos seguem a taxa do jogo."
        : "Aguardando o próximo ganho de EXP.";

    public void Set(float playerMultiplier, float partyMultiplier)
    {
        if (!_injected || _view is null || !_view.CanWrite)
            return;
        try
        {
            var rates = ((long)EncodeRate(partyMultiplier) << 32) | EncodeRate(playerMultiplier);
            if (_view.ReadInt64(RecipientRatesOffset) != rates)
                _view.Write(RecipientRatesOffset, rates);
        }
        catch (ObjectDisposedException)
        {
            _initializationStatus = "Bridge nativo desconectado.";
        }
    }

    private static uint EncodeRate(float multiplier) => (multiplier is > 1 and <= 900_000 ||
        float.IsPositiveInfinity(multiplier))
        ? (uint)BitConverter.SingleToInt32Bits(multiplier) : 0;

    public void Dispose()
    {
        try { Set(1.0f, 1.0f); }
        finally
        {
            _injected = false;
            try { _view?.Dispose(); }
            finally { _mapping?.Dispose(); }
        }
    }
}

