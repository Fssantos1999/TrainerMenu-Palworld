namespace TrainerMenuExternal;

// Mantem fome e sanidade dos Pals da EQUIPE no maximo. Somente mundo solo.
//
// Como acha a equipe:
//   1. controller + <offset de PlayerState> -> APalPlayerState -> +0x628 -> UPalPlayerOtomoData -> +0x28 = ContainerId da equipe.
//   2. Varre o registry de objetos pela vtable de PalIndividualCharacterParameter
//      (copiada do parametro do proprio jogador, nao precisa de offset fixo).
//   3. Mantem so os objetos cujo SaveParameter.SlotId.ContainerId == ContainerId da equipe.
//
// O offset de PlayerState no controller e descoberto sozinho na primeira vez (somente leitura):
// testa cada ponteiro do controller e aceita o unico cujo OtomoData.ContainerId coincide com o
// SlotId de algum Pal do registry. Se voce ja souber o valor (Controller.hpp), preencha
// ControllerPlayerStateOverride e a descoberta e ignorada.
//
// NAO CONFIRMADO: que o ContainerId e o PRIMEIRO campo do SlotId (0x158). Se estiver errado,
// nenhum Pal casa e o recurso nao escreve nada.
internal sealed class PalCare
{
    private const ulong ControllerPlayerStateOverride = 0; // 0 = descobrir automaticamente
    private const ulong SdkControllerPlayerState = 0x298;
    private const ulong DiscoveryStart = 0x100;
    private const ulong DiscoveryEnd = 0x700;

    // APalPlayerState / UPalPlayerOtomoData (SDK enviado pelo usuario; conferidos pelo REPL).
    private const ulong PlayerStateOtomoData = 0x628;
    private const ulong OtomoContainerId = 0x28;

    // PalIndividualCharacterSaveParameter (offsets dentro do SaveParameter).
    private const ulong SaveParameter = GameProfile.IndividualSaveParameter; // 0x3D0
    private const ulong FullStomach = GameProfile.SaveFullStomach;           // 0x84
    private const ulong MaxFullStomach = GameProfile.SaveMaxFullStomach;     // 0x16C
    private const ulong SanityValue = 0x12C;
    private const ulong SlotContainerId = 0x158; // SlotId.ContainerId (suposto como 1o campo)
    private const float SanityTarget = 100f;     // valor padrao do jogo

    private const int MaxParty = 10;
    private const int ScanIntervalMs = 2000;

    private readonly Dictionary<ulong, (float Stomach, float Sanity)> _originals = [];
    private readonly List<ulong> _party = [];
    private ulong _controllerPlayerState = ControllerPlayerStateOverride;
    private ulong _world;
    private ulong _vtable;
    private byte[] _teamId = new byte[16];
    private long _nextScan;
    private long _nextDiscovery;
    private bool _requested;

    public string? Status { get; private set; }

    public bool TryGetPartyAddresses(MemoryReader memory, ulong controller, ulong playerIndividual,
        out List<ulong> party, out string status)
    {
        party = [];
        if (!TryFindPalObjects(memory, playerIndividual, out var matches))
        {
            status = "Não foi possível listar os Pals da equipe.";
            return false;
        }

        var stateOffset = _controllerPlayerState != 0 ? _controllerPlayerState : SdkControllerPlayerState;
        if (!TryReadTeamContainer(memory, controller, stateOffset, out var teamId) ||
            !matches.Any(candidate => candidate != playerIndividual && StillInTeam(memory, candidate, teamId)))
        {
            if (!TryDiscoverPlayerState(memory, controller, matches, out stateOffset, out status) ||
                !TryReadTeamContainer(memory, controller, stateOffset, out teamId))
            {
                if (string.IsNullOrEmpty(status))
                    status = "Contêiner da equipe não encontrado.";
                return false;
            }
        }
        _controllerPlayerState = stateOffset;

        foreach (var candidate in matches)
        {
            if (candidate != playerIndividual && StillInTeam(memory, candidate, teamId))
            {
                party.Add(candidate);
                if (party.Count >= MaxParty)
                    break;
            }
        }

        status = party.Count == 0 ? "Nenhum Pal da equipe encontrado." : $"{party.Count} Pal(s) da equipe encontrados.";
        return party.Count > 0;
    }

    public bool IsCurrentPartyMember(MemoryReader memory, ulong controller, ulong playerIndividual, ulong candidate)
    {
        return _controllerPlayerState != 0 && candidate != playerIndividual &&
            memory.TryRead(playerIndividual, out ulong playerVtable) &&
            playerVtable >= memory.ModuleBase && playerVtable < memory.ModuleBase + (ulong)memory.ModuleSize &&
            memory.TryRead(candidate, out ulong candidateVtable) && candidateVtable == playerVtable &&
            TryReadTeamContainer(memory, controller, _controllerPlayerState, out var teamId) &&
            StillInTeam(memory, candidate, teamId);
    }

    public void Update(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual, bool enabled)
    {
        if (!enabled)
        {
            if (_requested)
                Reset(memory);
            return;
        }

        _requested = true;

        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0)
        {
            Status = "Pals sem fome só está disponível em mundo solo.";
            return;
        }

        if (_world != world)
        {
            _originals.Clear();
            _party.Clear();
            _world = world;
            _nextScan = 0;
        }

        if (_controllerPlayerState == 0)
        {
            var now0 = Environment.TickCount64;
            if (now0 < _nextDiscovery)
                return;

            _nextDiscovery = now0 + 5000;
            if (!TryDiscoverPlayerState(memory, controller, playerIndividual, out _controllerPlayerState, out var why))
            {
                Status = why;
                return;
            }
        }

        if (!TryReadTeamContainer(memory, controller, _controllerPlayerState, out var teamId))
        {
            Status = "Contêiner da equipe não encontrado.";
            return;
        }

        _teamId = teamId;
        var now = Environment.TickCount64;
        if (now >= _nextScan)
        {
            _nextScan = now + ScanIntervalMs;
            Rescan(memory, playerIndividual, teamId);
        }

        var changed = 0;
        foreach (var individual in _party)
        {
            if (!StillInTeam(memory, individual, teamId))
                continue;

            var save = individual + SaveParameter;
            if (!memory.TryRead(save + FullStomach, out float stomach) || !float.IsFinite(stomach) || stomach < 0 || stomach > 100000 ||
                !memory.TryRead(save + MaxFullStomach, out float maxStomach) || !float.IsFinite(maxStomach) || maxStomach < 1 || maxStomach > 10000 ||
                !memory.TryRead(save + SanityValue, out float sanity) || !float.IsFinite(sanity) || sanity < 0 || sanity > 10000)
                continue;

            _originals.TryAdd(individual, (stomach, sanity));
            memory.TryWrite(save + FullStomach, Math.Max(stomach, maxStomach)); // nunca reduz a fome atual
            memory.TryWrite(save + SanityValue, Math.Max(sanity, SanityTarget));
            changed++;
        }

        Status = changed == 0 ? "Nenhum Pal da equipe encontrado." : $"{changed} Pal(s) da equipe protegido(s).";
    }

    public void Reset(MemoryReader memory)
    {
        if (!memory.HasExited && memory.IsOpen && _vtable != 0)
        {
            foreach (var (individual, original) in _originals)
            {
                // So restaura se o objeto ainda e do tipo certo E ainda esta na equipe.
                if (!memory.TryRead(individual, out ulong vtable) || vtable != _vtable ||
                    !StillInTeam(memory, individual, _teamId))
                    continue;

                var save = individual + SaveParameter;
                memory.TryWrite(save + FullStomach, original.Stomach);
                memory.TryWrite(save + SanityValue, original.Sanity);
            }
        }

        _originals.Clear();
        _party.Clear();
        _vtable = 0;
        _requested = false;
        Status = null;
    }

    private static bool TryReadTeamContainer(MemoryReader memory, ulong controller, ulong playerStateOffset, out byte[] id)
    {
        id = new byte[16];
        return Addressing.IsPlausible(controller) &&
               memory.TryRead(controller + playerStateOffset, out ulong state) && Addressing.IsPlausible(state) &&
               memory.TryRead(state + PlayerStateOtomoData, out ulong otomo) && Addressing.IsPlausible(otomo) &&
               memory.TryReadBlock(otomo + OtomoContainerId, id) &&
               id.Any(b => b != 0);
    }

    private static bool StillInTeam(MemoryReader memory, ulong individual, byte[] teamId)
    {
        var slot = new byte[16];
        return memory.TryReadBlock(individual + SaveParameter + SlotContainerId, slot) && slot.AsSpan().SequenceEqual(teamId);
    }

    private void Rescan(MemoryReader memory, ulong playerIndividual, byte[] teamId)
    {
        _party.Clear();
        if (!TryFindPalObjects(memory, playerIndividual, out var matches))
            return;

        foreach (var candidate in matches)
        {
            if (candidate != playerIndividual && StillInTeam(memory, candidate, teamId))
            {
                _party.Add(candidate);
                if (_party.Count >= MaxParty)
                    break;
            }
        }
    }

    private bool TryFindPalObjects(MemoryReader memory, ulong playerIndividual, out List<ulong> matches)
    {
        matches = [];
        if (!memory.TryRead(playerIndividual, out ulong vtable) || vtable < memory.ModuleBase ||
            vtable >= memory.ModuleBase + (ulong)memory.ModuleSize)
            return false;

        _vtable = vtable;
        return GameObjectRegistry.TryFind(memory, vtable - memory.ModuleBase, 0, out matches, out _);
    }

    // Somente leitura. Aceita um offset apenas se for o UNICO (ou todos apontarem ao mesmo PlayerState)
    // cujo OtomoData.ContainerId (nao nulo) coincide com o SlotId de algum Pal do registry.
    private bool TryDiscoverPlayerState(MemoryReader memory, ulong controller, ulong playerIndividual,
        out ulong offset, out string status)
    {
        if (!TryFindPalObjects(memory, playerIndividual, out var pals))
        {
            offset = 0;
            status = "Não foi possível listar os Pals para descobrir o PlayerState.";
            return false;
        }

        return TryDiscoverPlayerState(memory, controller, pals, out offset, out status);
    }

    private static bool TryDiscoverPlayerState(MemoryReader memory, ulong controller, List<ulong> pals,
        out ulong offset, out string status)
    {
        offset = 0;
        if (!Addressing.IsPlausible(controller))
        {
            status = "Controller não disponível.";
            return false;
        }

        var slotIds = new HashSet<string>();
        var slot = new byte[16];
        foreach (var pal in pals)
        {
            if (memory.TryReadBlock(pal + SaveParameter + SlotContainerId, slot) && slot.Any(b => b != 0))
                slotIds.Add(Convert.ToHexString(slot));
        }

        ulong foundOffset = 0;
        ulong foundState = 0;
        var id = new byte[16];
        for (var candidate = DiscoveryStart; candidate < DiscoveryEnd; candidate += 8)
        {
            if (!memory.TryRead(controller + candidate, out ulong state) || !Addressing.IsPlausible(state) ||
                !memory.TryRead(state + PlayerStateOtomoData, out ulong otomo) || !Addressing.IsPlausible(otomo) ||
                !memory.TryReadBlock(otomo + OtomoContainerId, id) || id.All(b => b == 0) ||
                !slotIds.Contains(Convert.ToHexString(id)))
                continue;

            if (foundOffset != 0 && state != foundState)
            {
                status = "Descoberta ambígua do PlayerState; preencha ControllerPlayerStateOverride.";
                return false;
            }

            if (foundOffset == 0)
            {
                foundOffset = candidate;
                foundState = state;
            }
        }

        if (foundOffset == 0)
        {
            status = "PlayerState não encontrado (precisa de ao menos 1 Pal na equipe).";
            return false;
        }

        offset = foundOffset;
        status = $"PlayerState descoberto em controller+0x{foundOffset:X}.";
        return true;
    }
}
