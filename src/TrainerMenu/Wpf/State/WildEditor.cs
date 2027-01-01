namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly WildLibrary _wildLibrary = WildLibrary.Load(WildLibrary.DefaultPath);
    private WildOptions _wildOptions = new();

    private static TrainerDialog WildWindow(string title, int width, int height) =>
        new() { Text = title, ClientSize = new(width, height) };

    private TrainerDialog BuildWildEditor(WildSpecies pal, int level)
    {
        var o = _wildOptions;
        var dialog = WildWindow("PalTrainer · Configurar encontro", 696, 900);
        ChoiceState Choice(string text, object[] items, int index)
        {
            var combo = WildFilter(text);
            combo.Items.AddRange(items);
            combo.SelectedIndex = index;
            return combo;
        }
        var gender = Choice("Sexo", ["Natural", "Macho", "Fêmea"], o.Gender);
        var kind = Choice("Tipo de encontro", ["Natural", "Lucky", "Alpha"], o.Alpha ? 2 : o.Lucky ? 1 : 0);
        var stars = Choice("Estrelas", ["Natural", "0", "1", "2", "3", "4"], o.Stars+1);
        var amount = Choice("Quantidade", ["1 Pal", "2 Pals", "3 Pals"], o.Count-1);
        void TypeChanged()
        {
            amount.Enabled = kind.SelectedIndex != 2;
            if (!amount.Enabled) amount.SelectedIndex = 0;
        }
        kind.SelectedIndexChanged += (_, _) => TypeChanged();
        TypeChanged();
        var max = WildButton("Todos em 100");
        var iv = new ChoiceState[4];
        int[] values = [o.Hp, o.Melee, o.Shot, o.Defense];
        string[] stats = ["HP", "Corpo a corpo", "À distância", "Defesa"];
        object[] options = ["Natural", .. Enumerable.Range(0,101).Reverse().Select(n => n.ToString())];
        for (int i = 0; i < 4; i++)
            iv[i] = Choice(stats[i], options, values[i] < 0 ? 0 : 101 - values[i]);
        max.Click += (_, _) => { foreach (var field in iv) field.SelectedIndex = 1; };
        var traits = PalPassive.CatalogIds.Select(id => new PalPassive(0, id)).OrderBy(p => p.Label).ToArray();
        var attacks = PalWazaCatalog.GetCatalog().Where(a => WildOptions.Compatible(a.Value, pal.Id)).ToArray();
        var passives = new ChoiceState[4];
        var skills = new ChoiceState[3];
        for (int i = 0; i < 4; i++)
        {
            passives[i] = Choice($"Passiva {i+1}", ["-", .. traits],
                Array.FindIndex(traits, t => t.Name == o.Passives.ElementAtOrDefault(i))+1);
            if (i < 3)
            {
                skills[i] = Choice($"Ataque {i+1}", ["-", .. attacks],
                    Array.FindIndex(attacks, a => a.Value == o.Attacks.ElementAtOrDefault(i))+1);
            }
        }
        var name = new InputState { AccessibleName = "Nome do modelo", MaxLength = 40,
            PlaceholderText = "Nome para salvar na biblioteca", BackColor = CardRaised,
            ForeColor = TextMain };
        var hint = new TextState { Text = "Experimental • Os Pals são gerados em sequência." };
        var reset = WildButton("Restaurar padrão");
        var cancel = WildButton("Cancelar");
        var apply = WildButton("Aplicar perfil");
        name.TextChanged += (_, _) => apply.Text = name.Text.Trim().Length > 0 ? "Salvar e aplicar" : "Aplicar perfil";
        reset.Click += (_, _) =>
        {
            foreach (var field in new[] {gender,kind,stars,amount}.Concat(iv).Concat(passives).Concat(skills))
                field.SelectedIndex = 0;
            name.Clear();
        };
        int Value(int index) => iv[index].SelectedIndex == 0 ? -1 : 101 - iv[index].SelectedIndex;
        apply.Click += (_, _) =>
        {
            var selected = new WildOptions(gender.SelectedIndex, kind.SelectedIndex == 1, kind.SelectedIndex == 2,
                stars.SelectedIndex-1, Value(0), Value(1), Value(2), Value(3), amount.SelectedIndex+1)
            {
                Passives = passives.Select(f => f.SelectedItem).OfType<PalPassive>().Select(p => p.Name).ToArray(),
                Attacks = skills.Select(f => f.SelectedItem).OfType<ActiveSkill>().Select(a => a.Value).ToArray()
            };
            hint.ForeColor = Warning;
            if (!selected.Valid(pal.Id)) { hint.Text = "Escolha habilidades diferentes e compatíveis."; return; }
            var title = name.Text.Trim();
            if (title.Length > 0)
            {
                if (_wildLibrary.Templates.Any(t => string.Equals(t.Name, title, StringComparison.OrdinalIgnoreCase)))
                { hint.Text = "Este nome já existe. Escolha outro ou exclua o modelo anterior."; return; }
                _wildLibrary.Templates.Insert(0, new WildPreset(title, pal.Id, level, selected));
                if (!_wildLibrary.Save(WildLibrary.DefaultPath))
                { _wildLibrary.Templates.RemoveAt(0); hint.Text = "Não foi possível salvar o modelo."; return; }
            }
            _wildOptions = selected;
            dialog.DialogResult = System.Windows.MessageBoxResult.OK;
        };
        dialog.View = (ui, window) => EncounterView(ui, window, dialog, pal, level, gender, kind, stars, amount,
            max, iv, passives, skills, name, hint, reset, cancel, apply);
        return dialog;
    }

    private WildPreset? BrowseWildPresets()
    {
        var dialog = WildWindow("PalTrainer · Biblioteca", 530, 294);
        var source = WildFilter("Lista de perfis");
        source.Items.AddRange(["Meus modelos", "Histórico de encontros"]);
        var entries = WildFilter("Perfil salvo");
        var info = new TextState();
        var remove = WildButton("Excluir");
        var use = WildButton("Carregar perfil");
        List<WildPreset> Current() => source.SelectedIndex == 0 ? _wildLibrary.Templates : _wildLibrary.History;
        void RefreshEntries()
        {
            entries.Items.Clear();
            entries.Items.AddRange(Current().ToArray());
            remove.Enabled = use.Enabled = entries.Enabled = entries.Items.Count > 0;
            if (entries.Enabled) entries.SelectedIndex = 0;
            else info.Text = source.SelectedIndex == 0 ? "Dê um nome ao perfil em Configurar para salvar o primeiro modelo."
                : "Os últimos 30 encontros confirmados aparecerão aqui.";
        }
        entries.SelectedIndexChanged += (_, _) =>
        {
            if (entries.SelectedItem is WildPreset p)
                info.Text = $"{WildPalCatalog.Allowed[p.Id].Name}   ·   Nv. {p.Level}\n{(p.Options.Custom ? p.Options.Summary : "Configuração natural")}\nCarregar não gera o Pal.";
        };
        source.SelectedIndexChanged += (_, _) => RefreshEntries();
        source.SelectedIndex = _wildLibrary.Templates.Count == 0 && _wildLibrary.History.Count != 0 ? 1 : 0;
        remove.Click += (_, _) =>
        {
            if (entries.SelectedItem is not WildPreset p) return;
            var list = Current();
            var index = entries.SelectedIndex;
            list.RemoveAt(index);
            if (!_wildLibrary.Save(WildLibrary.DefaultPath))
            { list.Insert(index,p); info.Text = "Não foi possível excluir o registro."; return; }
            RefreshEntries();
        };
        dialog.View = (ui, window) => PresetsView(ui, window, source, entries, info, remove, use);
        return dialog.ShowDialog(this) == System.Windows.MessageBoxResult.OK ? entries.SelectedItem as WildPreset : null;
    }
}
