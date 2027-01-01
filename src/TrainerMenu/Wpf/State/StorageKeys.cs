using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    private static string BoxKeysPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "PalboxKeys.txt");

    private static bool ValidBoxKeys(int open, int travel) =>
        open is >= 0 and <= 12 && travel is >= 0 and <= 12 && (open == 0 || open != travel);

    private void InitializeBoxKeys()
    {
        foreach (var combo in new[] { _boxOpenKey, _boxTravelKey })
        {
            combo.Items.Add("Desligado");
            for (int i = 1; i <= 12; i++) combo.Items.Add($"F{i}");
        }
        try
        {
            if (File.Exists(BoxKeysPath) && File.ReadAllText(BoxKeysPath).Split(' ') is [var a, var b] &&
                int.TryParse(a, out int open) && int.TryParse(b, out int travel) && ValidBoxKeys(open, travel))
                (_boxOpenCode, _boxTravelCode) = (open, travel);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            BoxMessage("Não foi possível ler os atalhos da Palbox.", true);
        }
        _boxOpenKey.SelectedIndex = _boxOpenCode;
        _boxTravelKey.SelectedIndex = _boxTravelCode;
        _boxKeys.Tick += PollBoxKeys;
        _boxKeys.Enabled = _boxOpenCode != 0 || _boxTravelCode != 0;
    }

    private void SaveBoxKeys(object? sender, EventArgs args)
    {
        int open = _boxOpenKey.SelectedIndex, travel = _boxTravelKey.SelectedIndex;
        if (!ValidBoxKeys(open, travel))
        {
            _boxOpenKey.SelectedIndex = _boxOpenCode;
            _boxTravelKey.SelectedIndex = _boxTravelCode;
            BoxMessage("Escolha teclas diferentes para a Palbox e a viagem.", true);
            return;
        }
        _boxKeyHeld = true;
        (_boxOpenCode, _boxTravelCode) = (open, travel);
        _boxKeys.Enabled = open != 0 || travel != 0;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BoxKeysPath)!);
            File.WriteAllText(BoxKeysPath + ".tmp", $"{open} {travel}");
            File.Move(BoxKeysPath + ".tmp", BoxKeysPath, true);
            BoxMessage("Atalhos salvos. Evite teclas usadas pelo jogo ou por outros mods.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            BoxMessage("Os atalhos ficarão ativos somente nesta sessão.", true);
        }
    }

    private static string? BoxShortcut(bool open, bool travel, bool modified, ref bool held)
    {
        if (!open && !travel) { held = false; return null; }
        if (held) return null;
        held = true;
        if (open == travel || modified) return null;
        return open ? "open" : "travel";
    }

    private async void PollBoxKeys(object? sender, EventArgs args)
    {
        if (_boxSession == default || _loadingBox || _travelBusy ||
            GetWindowThreadProcessId(GetForegroundWindow(), out var foreground) == 0 || foreground != _boxSession.Pid)
        {
            _boxKeyHeld = true;
            return;
        }
        static bool Down(int k) => k > 0 && GetAsyncKeyState(0x70 + k - 1) < 0;
        var action = BoxShortcut(Down(_boxOpenCode), Down(_boxTravelCode), (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Shift |
            System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt)) != 0, ref _boxKeyHeld);
        if (action != null) await RunBoxAsync(action);
    }
}
