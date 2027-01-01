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
            var report = await Task.Run(() => ModuleManager.Run(options.Path, true));
            _moduleNotice = report.Message;
        }
        catch (Exception e) { _moduleNotice = e.Message; }
        finally
        {
            _moduleWrite = false;
            if (!IsDisposed && _moduleNotice != null) _footerStatus.Text = "Módulos · " + _moduleNotice;
        }
    }
    private void ShowModules()
    {
        if (_moduleWrite) { _footerStatus.Text = "Atualização de módulos em andamento…"; return; }
        var dialog = BuildModuleDialog();
        dialog.ShowDialog(this);
    }

    private TrainerDialog BuildModuleDialog()
    {
        var dialog = new TrainerDialog
        {
            Text = "PalTrainer · Gerenciador de módulos",
            ClientSize = new Size(700, 516)
        };
        var pathLabel = InfoLabel("Detectando instalação…", TextMuted);
        var select = CenterButton("Escolher pasta");
        var open = CenterButton("Abrir pasta");
        string[] titles = ["UE4SS · Palworld 4.0.0", "TrainerSkillSync · Ataques", "TrainerWorldTime · Horário",
            "TrainerNoClip · Voo", "TrainerWildPal · Gerador", "TrainerPalbox · Prévia"];
        var states = new List<TextState>();
        foreach (var _ in titles) states.Add(InfoLabel("—", TextMuted));
        var auto = new ToggleState { Text = "Instalar e atualizar automaticamente ao abrir o PalTrainer com o jogo fechado" };
        var note = InfoLabel("", TextMuted);
        var close = CenterButton("Fechar");
        var check = CenterButton("Verificar");
        var apply = CenterButton("Instalar e atualizar");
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
        dialog.OnShown = () => RefreshModules();
        check.Click += async (_, _) => await RefreshModules();
        apply.Click += async (_, _) => await RefreshModules(true);
        select.Click += async (_, _) =>
        {
            if (SelectFolder("Selecione Palworld ou Win64") is { } pathSelected)
                await RefreshModules(selected: pathSelected);
        };
        open.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception e) { Notice(e.Message, true); }
        };
        void SaveAuto()
        {
            try
            {
                SaveModules(path, auto.Checked);
                Notice(auto.Checked ? "Atualização automática ativada para esta pasta na próxima abertura." : "Atualização automática desativada.");
            }
            catch (Exception e) { auto.Checked = !auto.Checked; Notice(e.Message, true); }
        }
        dialog.CanDismiss = () => !busy;
        dialog.View = (ui, window) => ModuleView(ui, window, pathLabel, select, open, titles, states, auto, note,
            close, check, apply, SaveAuto);
        return dialog;
    }
}
