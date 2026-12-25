
namespace TrainerMenuExternal;
internal sealed partial class TrainerSession
{
    public bool TryListPassivePals(out PassivePal[] pals)
    {
        pals = [];
        return TryGetPassiveSession(out var memory, out var controller, out var individual) &&
            _passiveEditor.TryList(memory, _gWorldStorage, controller, individual, out pals);
    }

    public bool TryReadPalPassives(PassivePal pal, out PalPassiveSnapshot snapshot)
    {
        snapshot = null!;
        return TryGetPassiveSession(out var memory, out var controller, out var individual) &&
            _passiveEditor.TryRead(memory, _gWorldStorage, controller, individual, pal, out snapshot);
    }

    public bool TryReplacePalPassive(PassivePal pal, PalPassiveSnapshot original, PalPassive old, PalPassive replacement,
        out PalPassiveSnapshot updated)
    {
        updated = null!;
        return TryGetPassiveSession(out var memory, out var controller, out var individual) &&
            _passiveEditor.TryReplace(memory, _gWorldStorage, controller, individual, pal, original, old, replacement, out updated);
    }

    private bool TryGetPalEditorSession(out MemoryReader memory, out ulong controller, out ulong individual)
    {
        memory = null!;
        controller = individual = 0;
        if (_memory is not { } attached ||
            !TryGetPlayerComponents(out _, out _, out individual, out _, out controller))
            return false;
        memory = attached;
        return true;
    }
    private bool TryGetPassiveSession(out MemoryReader memory, out ulong controller, out ulong individual)
    {
        if (TryGetPalEditorSession(out memory, out controller, out individual)) return true;
        _passiveEditor.Status = "Conecte em um mundo solo e atualize a equipe.";
        return false;
    }

    internal Task<string> AttackSyncResult => _activeSkillEditor.SyncResult;

    public bool TryListPalActiveSkillPals(out ActiveSkillPal[] pals)
    {
        pals = [];
        return TryGetActiveSkillSession(out var memory, out var controller, out var individual) &&
            _activeSkillEditor.TryList(memory, _gWorldStorage, controller, individual, out pals);
    }

    public bool TryReadPalActiveSkills(ActiveSkillPal pal, out ActiveSkillSnapshot snapshot)
    {
        snapshot = null!;
        return TryGetActiveSkillSession(out var memory, out var controller, out var individual) &&
            _activeSkillEditor.TryRead(memory, _gWorldStorage, controller, individual, pal, out snapshot);
    }

    public IReadOnlyList<ActiveSkillProfile> GetPalActiveSkillProfiles(ActiveSkillPal pal) =>
        _activeSkillEditor.GetProfiles(pal);

    public bool TrySavePalActiveSkillProfile(ActiveSkillPal pal, ActiveSkillSnapshot original,
        IReadOnlyList<ushort> skills, string name)
    {
        return TryGetActiveSkillSession(out var memory, out var controller, out var individual) &&
            _activeSkillEditor.TrySaveProfile(memory, _gWorldStorage, controller, individual, pal, original,
                skills, name);
    }

    public bool TryApplyPalActiveSkillSelection(ActiveSkillPal pal, ActiveSkillSnapshot original,
        IReadOnlyList<ushort> skills, out ActiveSkillSnapshot updated)
    {
        updated = null!;
        return TryGetActiveSkillSession(out var memory, out var controller, out var individual) &&
            _activeSkillEditor.TryApplySelection(memory, _gWorldStorage, controller, individual, pal, original,
                skills, out updated);
    }

    public bool TryApplyPalActiveSkillProfile(ActiveSkillPal pal, ActiveSkillSnapshot original,
        ActiveSkillProfile profile, out ActiveSkillSnapshot updated)
    {
        updated = null!;
        return TryGetActiveSkillSession(out var memory, out var controller, out var individual) &&
            _activeSkillEditor.TryApplyProfile(memory, _gWorldStorage, controller, individual, pal, original,
                profile, out updated);
    }

    public bool TryDeletePalActiveSkillProfile(ActiveSkillPal pal, ActiveSkillProfile profile) =>
        _activeSkillEditor.TryDeleteProfile(pal, profile);

    private bool TryGetActiveSkillSession(out MemoryReader memory, out ulong controller, out ulong individual)
    {
        if (TryGetPalEditorSession(out memory, out controller, out individual)) return true;
        _activeSkillEditor.Status = "Conecte em um mundo solo e atualize a equipe.";
        return false;
    }

    public bool TryReadPalAttributes(WorkSuitabilityPal pal, out PalAttributeValues values)
    {
        values = default;
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out var individual, out _, out var controller))
        {
            _palAttributeEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _palAttributeEditor.TryRead(_memory, _gWorldStorage, controller, individual, pal, out values);
    }

    public bool ApplyPalAttributes(WorkSuitabilityPal pal, PalAttributeValues target)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out var individual, out _, out var controller))
        {
            _palAttributeEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _palAttributeEditor.Apply(_memory, _gWorldStorage, controller, individual, pal, target);
    }

}
