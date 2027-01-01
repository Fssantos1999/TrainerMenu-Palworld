using System.Diagnostics;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static string ModuleSettings => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "modules-path.txt");
    private string? _moduleNotice;
    private bool _moduleWrite;

    private static (string Path, bool Auto) ReadModules()
    {
        var lines = File.Exists(ModuleSettings) ? File.ReadAllLines(ModuleSettings) : [];
        return (lines.FirstOrDefault() ?? "", lines.ElementAtOrDefault(1) == "auto");
    }

    private static void SaveModules(string path, bool auto)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ModuleSettings)!);
        var temp = ModuleSettings + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllLines(temp, [path, auto ? "auto" : "manual"]);
            File.Move(temp, ModuleSettings, true);
        }
        finally { File.Delete(temp); }
    }

    internal async void CheckModuleUpdates()
    {
        try
        {
            var options = ReadModules();
            if (!options.Auto) return;
            _moduleWrite = true;
            FormClosing += WaitForModules;
            var report = await Task.Run(() => ModuleManager.Run(options.Path, true));
            _moduleNotice = report.Message;
        }
        catch (Exception e) { _moduleNotice = e.Message; }
        finally
        {
            _moduleWrite = false;
            FormClosing -= WaitForModules;
            if (!IsDisposed && _moduleNotice != null) _footerStatus.Text = "Módulos · " + _moduleNotice;
        }
    }

    private void WaitForModules(object? sender, FormClosingEventArgs e)
    {
        if (!_moduleWrite || e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        _footerStatus.Text = "Aguarde a conclusão da atualização dos módulos.";
    }

    private void ShowModules()
    {
        if (_moduleWrite) { _footerStatus.Text = "Atualização de módulos em andamento…"; return; }
        using var dialog = BuildModuleDialog();
        dialog.ShowDialog(this);
    }

    private TrainerDialog BuildModuleDialog()
    {
        var dialog = new TrainerDialog
        {
            Text = "PalTrainer · Gerenciador de módulos",
            BackColor = Background, ForeColor = TextMain, Font = new Font("Segoe UI", 9F),
            AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = new Size(700, 516), MinimumSize = new Size(650, 545)
        };
#if !PAL_WPF
        ConfigureDialog(dialog, resizable: true);
#endif
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(18, 10, 18, 12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int h in new[] { 40, 38, 26, 0, 36, 68, 44 })
            layout.RowStyles.Add(h == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, h));
        dialog.Controls.Add(layout);
        Label LabelAt(string value, Color color, float size = 9, bool bold = false)
        {
            var label = MakeLabel(value, size, bold ? FontStyle.Bold : FontStyle.Regular, color);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = true;
            return label;
        }
        PremiumButton ButtonAt(string text, bool primary = false)
        {
            var button = new PremiumButton { Text = text, Dock = DockStyle.Fill };
            if (primary) StylePrimaryButton(button); else StyleSecondaryButton(button);
            return button;
        }
        TableLayoutPanel Strip(int row, params int[] widths)
        {
            var strip = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = widths.Length, RowCount = 1 };
            foreach (int w in widths) strip.ColumnStyles.Add(w == 0 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.Absolute, w));
            layout.Controls.Add(strip, 0, row);
            return strip;
        }

        layout.Controls.Add(LabelAt("Módulos do PalTrainer", TextMain, 15, true), 0, 0);
        var location = Strip(1, 0, 120, 108);
        var pathLabel = LabelAt("Detectando instalação…", TextMuted);
        var select = ButtonAt("Escolher pasta");
        var open = ButtonAt("Abrir pasta");
        location.Controls.Add(pathLabel, 0, 0);
        location.Controls.Add(select, 1, 0);
        location.Controls.Add(open, 2, 0);
        layout.Controls.Add(LabelAt("COMPONENTES     /     STEAM 27405241", Accent, 8, true), 0, 2);
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Card, Padding = new Padding(10, 4, 10, 4) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        layout.Controls.Add(table, 0, 3);
        string[] titles = ["UE4SS · Palworld 4.0.0", "TrainerSkillSync · Ataques", "TrainerWorldTime · Horário",
            "TrainerNoClip · Voo", "TrainerWildPal · Gerador", "TrainerPalbox · Prévia"];
        var states = new List<Label>();
        for (int i = 0; i < titles.Length; i++)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / titles.Length));
            table.Controls.Add(LabelAt(titles[i], TextMain, 9, true), 0, i);
            var status = LabelAt("—", TextMuted);
            table.Controls.Add(status, 1, i);
            states.Add(status);
        }

        var auto = new CheckBox { Dock = DockStyle.Fill, Text = "Instalar e atualizar automaticamente ao abrir o PalTrainer com o jogo fechado" };
        layout.Controls.Add(auto, 0, 4);
        var note = LabelAt("", TextMuted);
        layout.Controls.Add(note, 0, 5);
        var actions = Strip(6, 114, 0, 112, 194);
        var close = ButtonAt("Fechar");
        var check = ButtonAt("Verificar");
        var apply = ButtonAt("Instalar e atualizar", true);
        actions.Controls.Add(close, 0, 0);
        actions.Controls.Add(check, 2, 0);
        actions.Controls.Add(apply, 3, 0);
#if !PAL_WPF
        dialog.CancelButton = close;
#endif
        string path = "";
        bool busy = false;
        void Notice(string text, bool error = false)
        {
            note.Text = text;
            note.ForeColor = error ? Warning : TextMuted;
        }

        async Task RefreshModules(bool install = false, string? selected = null)
        {
            if (busy) return;
            busy = true;
            select.Enabled = open.Enabled = check.Enabled = apply.Enabled = auto.Enabled = close.Enabled = false;
            Notice(install ? "Aplicando arquivos verificados… Mantenha o jogo fechado." : "Conferindo arquivos locais…");
            foreach (var state in states) state.Text = "—";
            try
            {
                var saved = ReadModules();
                var candidate = selected ?? (path.Length > 0 ? path : saved.Path);
                path = await Task.Run(() => candidate.Length == 0 ? ModuleManager.Detect() ?? "" :
                    ModuleManager.Locate(candidate) ?? "");
                pathLabel.Text = path.Length == 0 ? "Selecione a pasta do Palworld." : path;
                auto.Checked = path.Length > 0 && saved.Auto && path.Equals(saved.Path, StringComparison.OrdinalIgnoreCase);
                if (path.Length == 0) throw new IOException("Palworld não encontrado. Escolha a pasta Palworld ou Win64.");
                var report = await Task.Run(() => ModuleManager.Run(path, install));
                if (selected != null || install) SaveModules(path, auto.Checked);
                for (int i = 0; i < states.Count; i++)
                {
                    var row = report.Rows[i];
                    states[i].Text = row.State;
                    states[i].ForeColor = row.Ok ? Success : row.Pending ? Accent : Warning;
                }
                apply.Enabled = report.CanApply;
                auto.Enabled = true;
                Notice(_moduleNotice ?? report.Message);
                _moduleNotice = null;
            }
            catch (Exception e) { Notice(e.Message, true); }
            finally
            {
                busy = false;
                select.Enabled = check.Enabled = close.Enabled = true;
                open.Enabled = Directory.Exists(path);
            }
        }
#if PAL_WPF
        dialog.OnShown = () => RefreshModules();
#else
        dialog.Shown += async (_, _) => await RefreshModules();
        dialog.FormClosing += (_, e) => { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
#endif
        check.Click += async (_, _) => await RefreshModules();
        apply.Click += async (_, _) => await RefreshModules(true);
        select.Click += async (_, _) =>
        {
            if (SelectFolder(dialog, "Selecione Palworld ou Win64", false) is { } pathSelected)
                await RefreshModules(selected: pathSelected);
        };
        open.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception e) { Notice(e.Message, true); }
        };
        auto.Click += (_, _) => SaveAuto();
        void SaveAuto()
        {
            try
            {
                SaveModules(path, auto.Checked);
                Notice(auto.Checked ? "Atualização automática ativada para esta pasta na próxima abertura." : "Atualização automática desativada.");
            }
            catch (Exception e) { auto.Checked = !auto.Checked; Notice(e.Message, true); }
        }
#if PAL_WPF
        dialog.CanDismiss = () => !busy;
        dialog.View = (ui, window) => ModuleView(ui, window, pathLabel, select, open, titles, states, auto, note,
            close, check, apply, SaveAuto);
#endif
        return dialog;
    }
}
