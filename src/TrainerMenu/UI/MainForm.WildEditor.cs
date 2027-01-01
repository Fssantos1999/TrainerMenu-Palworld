namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly WildLibrary _wildLibrary = WildLibrary.Load(WildLibrary.DefaultPath);
    private WildOptions _wildOptions = new();

    private static PremiumButton WildButton(string text, bool primary = false)
    {
        var button = new PremiumButton { Text = text, AccessibleName = text };
        if (primary) StylePrimaryButton(button); else StyleSecondaryButton(button);
        return button;
    }

    private static TrainerDialog WildWindow(string title, int width, int height)
    {
        var window = new TrainerDialog
        {
            Text = title,
            Font = new Font("Segoe UI", 9.5f), BackColor = Background, ForeColor = TextMain,
            AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = new Size(width, height), AutoScroll = true
        };
#if !PAL_WPF
        ConfigureDialog(window, resizable: false, keyPreview: true);
        window.HandleCreated += (_, _) =>
        {
            var dark = 1;
            DwmSetWindowAttribute(window.Handle, 20, ref dark, sizeof(int));
        };
        window.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape && window.ActiveControl is not ComboBox { DroppedDown: true })
                window.Close();
        };
#endif
        return window;
    }

    private static T PlaceWild<T>(TrainerDialog form, T control, int x, int y, int w, int h = 32) where T : Control
    {
        control.SetBounds(x, y, w, h);
        form.Controls.Add(control);
        return control;
    }

    private TrainerDialog BuildWildEditor(WildSpecies pal, int level)
    {
        var o = _wildOptions;
        var dialog = WildWindow("PalTrainer · Configurar encontro", 696, 900);
        dialog.SuspendLayout();
        var scroll = new Panel
        {
            Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(20, 18, 20, 2),
            TabIndex = 0, TabStop = false
        };
        var fields = WildGrid();
        fields.Dock = DockStyle.Top;
        scroll.Controls.Add(fields);

        AmberFilter Choice(string text, object[] items, int index)
        {
            var combo = WildFilter(text);
            combo.Items.AddRange(items);
            combo.SelectedIndex = index;
            return combo;
        }
        Control Field(string label, Control input, bool left = false, int top = 0)
        {
            var field = WildGrid();
            field.BackColor = Card;
            field.Margin = new Padding(0, top, left ? 14 : 0, 0);
            input.Dock = DockStyle.Top;
            input.Margin = Padding.Empty;
            WildRow(field, (WildCaption(label), 1));
            WildRow(field, (input, 1));
            return field;
        }
        WildIdentity(fields, pal, level);
        var encounter = WildSection(fields);
        WildRow(encounter, (WildHeading("Atributos do encontro", WildIcon.Sliders), 2));
        var gender = Choice("Sexo", ["Natural", "Macho", "Fêmea"], o.Gender);
        var kind = Choice("Tipo de encontro", ["Natural", "Lucky", "Alpha"], o.Alpha ? 2 : o.Lucky ? 1 : 0);
        var stars = Choice("Estrelas", ["Natural", "0", "1", "2", "3", "4"], o.Stars+1);
        var amount = Choice("Quantidade", ["1 Pal", "2 Pals", "3 Pals"], o.Count-1);
        var attributes = WildGrid(3);
        WildRow(attributes, (Field("Sexo", gender, true), 1), (Field("Tipo de encontro", kind, true), 1),
            (Field("Estrelas", stars), 1));
        WildRow(encounter, (attributes, 2));
        var destination = WildHeading("Quantidade e destino", WildIcon.Target);
        destination.Margin = new Padding(0, 14, 0, 6);
        WildRow(encounter, (destination, 2));
        WildRow(encounter, (Field("Quantidade", amount, true), 1),
            (Field("Local de geração", WildLocation()), 1));
        void TypeChanged()
        {
            amount.Enabled = kind.SelectedIndex != 2;
            if (!amount.Enabled) amount.SelectedIndex = 0;
        }
        kind.SelectedIndexChanged += (_, _) => TypeChanged();
        TypeChanged();
        var potentials = WildSection(fields);
        var heading = WildHeading("Potenciais (IVs)", WildIcon.Chart);
        heading.Anchor = AnchorStyles.Left;
        var max = WildButton("Todos em 100");
        StyleWildAction(max, WildActionTone.Profile);
        max.MinimumSize = new Size(126, 32);
        max.AutoSize = true;
        max.Anchor = AnchorStyles.Right;
        max.Margin = heading.Margin;
        WildRow(potentials, (heading, 1), (max, 1));
        var iv = new AmberFilter[4];
        int[] values = [o.Hp, o.Melee, o.Shot, o.Defense];
        string[] stats = ["HP", "Corpo a corpo", "À distância", "Defesa"];
        object[] options = ["Natural", .. Enumerable.Range(0,101).Reverse().Select(n => n.ToString())];
        for (int i = 0; i < 4; i++)
            iv[i] = Choice(stats[i], options, values[i] < 0 ? 0 : 101 - values[i]);
        WildRow(potentials, (Field(stats[0], iv[0], true), 1), (Field("Ataque corpo a corpo", iv[1]), 1));
        WildRow(potentials, (Field("Ataque à distância", iv[2], true, 10), 1), (Field(stats[3], iv[3], top: 10), 1));
        max.Click += (_, _) => { foreach (var field in iv) field.SelectedIndex = 1; };
        var abilities = WildSection(fields);
        WildRow(abilities, (WildHeading("Passivas", WildIcon.Shield), 1),
            (WildHeading("Ataques equipados", WildIcon.Sword), 1));
        var traits = PalPassive.CatalogIds.Select(id => new PalPassive(0, id)).OrderBy(p => p.Label).ToArray();
        var attacks = PalWazaCatalog.GetCatalog().Where(a => WildOptions.Compatible(a.Value, pal.Id)).ToArray();
        var passives = new AmberFilter[4];
        var skills = new AmberFilter[3];
        for (int i = 0; i < 4; i++)
        {
            passives[i] = Choice($"Passiva {i+1}", ["-", .. traits],
                Array.FindIndex(traits, t => t.Name == o.Passives.ElementAtOrDefault(i))+1);
            if (i < 3)
            {
                skills[i] = Choice($"Ataque {i+1}", ["-", .. attacks],
                    Array.FindIndex(attacks, a => a.Value == o.Attacks.ElementAtOrDefault(i))+1);
                int gap = i == 0 ? 0 : 10;
                WildRow(abilities, (Field($"Passiva {i+1}", passives[i], true, gap), 1),
                    (Field($"Ataque {i+1}", skills[i], top: gap), 1));
            }
            else
                WildRow(abilities, (Field($"Passiva {i+1}", passives[i], true, 10), 1),
                    (WildNote("Lista vazia preserva a do jogo.", WildIcon.Info, 10), 1));
        }
        foreach (var list in passives.Concat(skills))
            list.DropDownWidth = dialog.LogicalToDeviceUnits(410);

        var model = WildSection(fields);
        WildRow(model, (WildHeading("Modelo opcional", WildIcon.Bookmark), 2));
        var name = new TextBox { AccessibleName = "Nome do modelo", MaxLength = 40,
            PlaceholderText = "Nome para salvar na biblioteca", BackColor = CardRaised,
            ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
        WildRow(model, (WildNameInput(name), 2));
        name.Enter += (_, _) => scroll.ScrollControlIntoView(model);

        var footer = WildGrid();
        footer.Dock = DockStyle.Bottom;
        footer.TabIndex = 1;
        footer.BackColor = Card;
        footer.Padding = new Padding(20, 9, 20, 14);
        footer.Paint += (_, e) =>
        {
            using var rule = new Pen(Border);
            e.Graphics.DrawLine(rule, 0, 0, footer.Width, 0);
        };
        var hint = MarkWildLabel(WildCaption("Experimental • Os Pals são gerados em sequência."), WildIcon.Info);
        hint.Margin = new Padding(0, 0, 0, 8);
        WildRow(footer, (hint, 1));
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft, WrapContents = true, Margin = Padding.Empty,
            TabStop = false
        };
        var reset = WildButton("Restaurar padrão");
        var cancel = WildButton("Cancelar");
        cancel.DialogResult = DialogResult.Cancel;
        var apply = WildButton("Aplicar perfil", true);
        foreach (var button in new[] { reset, cancel, apply })
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(108, 38);
            button.Padding = new Padding(12, 0, 12, 0);
            button.Margin = new Padding(9, 0, 0, 0);
        }
        reset.Margin = Padding.Empty;
        apply.MinimumSize = new Size(166, 38);
        StyleWildAction(reset, WildActionTone.Secondary);
        StyleWildAction(cancel, WildActionTone.Secondary);
        StyleWildAction(apply, WildActionTone.Primary, leadingIcon: WildIcon.Check);
        actions.Controls.AddRange([apply, cancel, reset]);
        SetTabSequence(reset, cancel, apply);
        WildRow(footer, (actions, 1));
        dialog.AutoScroll = false;
        dialog.Controls.Add(scroll);
        dialog.Controls.Add(footer);
        DarkAmber.StyleNativeControls(dialog);
#if !PAL_WPF
        dialog.Load += (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            int margin = dialog.LogicalToDeviceUnits(12);
            int chrome = dialog.Height - dialog.ClientSize.Height;
            int fullHeight = chrome + fields.Height + scroll.Padding.Vertical + footer.Height;
            int width = Math.Min(dialog.Width, Math.Max(1, area.Width - 2 * margin));
            int height = Math.Min(fullHeight, Math.Max(1, area.Height - 2 * margin));
            // CenterParent runs before the final content height is known.
            int x = Math.Clamp(Left + (Width - width) / 2, area.Left, area.Right - width);
            int y = Math.Clamp(Top + (Height - height) / 2, area.Top, area.Bottom - height);
            dialog.SetBounds(x, y, width, height);
        };
#endif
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
            dialog.DialogResult = DialogResult.OK;
        };
        dialog.ResumeLayout();
        dialog.ActiveControl = gender;
#if PAL_WPF
        dialog.View = (ui, window) => EncounterView(ui, window, dialog, pal, level, gender, kind, stars, amount,
            max, iv, passives, skills, name, hint, reset, cancel, apply);
#endif
        return dialog;
    }

    private WildPreset? BrowseWildPresets()
    {
        using var dialog = WildWindow("PalTrainer · Biblioteca", 530, 294);
        var source = PlaceWild(dialog, WildFilter("Lista de perfis"), 22, 21, 486);
        source.Items.AddRange(["Meus modelos", "Histórico de encontros"]);
        var entries = PlaceWild(dialog, WildFilter("Perfil salvo"), 22, 70, 486);
        var info = PlaceWild(dialog, MakeLabel("", 10, FontStyle.Regular, TextMuted), 22, 122, 486, 87);
        var remove = PlaceWild(dialog, WildButton("Excluir"), 22, 232, 108, 36);
        var use = PlaceWild(dialog, WildButton("Carregar perfil",true), 338, 232, 170, 36);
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
        use.DialogResult = DialogResult.OK;
#if PAL_WPF
        dialog.View = (ui, window) => PresetsView(ui, window, source, entries, info, remove, use);
#endif
        return dialog.ShowDialog(this) == DialogResult.OK ? entries.SelectedItem as WildPreset : null;
    }
}
