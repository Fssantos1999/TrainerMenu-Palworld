using System.Windows.Controls;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed class BaseNames(string directory)
{
    internal const int MaxLength = 40;

    private string PathFor(string id)
    {
        if (!PalboxProtocol.IsId(id)) throw new FormatException();
        return Path.Combine(directory, id + ".txt");
    }

    internal string Read(HomeBase camp)
    {
        var path = PathFor(camp.Id);
        if (!File.Exists(path)) return camp.Name;
        var name = File.ReadAllText(path).Trim();
        return name.Length is > 0 and <= MaxLength && !name.Any(char.IsControl) ? name : camp.Name;
    }

    internal void Save(string id, string name)
    {
        var path = PathFor(id);
        if (name.Length > MaxLength || name.Any(char.IsControl)) throw new FormatException();
        Directory.CreateDirectory(directory);
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, name);
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }
}

internal sealed partial class MainForm
{
    private readonly BaseNames _baseNames;

    internal void LoadBases(string[] rows, string? selectedId)
    {
        var camps = PalboxProtocol.ReadBases(rows);
        _originalBaseNames.Clear();
        bool readError = false;
        for (int i = 0; i < camps.Count; i++)
        {
            var camp = camps[i];
            _originalBaseNames.Add(camp.Id, camp.Name);
            try { camps[i] = camp with { Name = _baseNames.Read(camp) }; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { readError = true; }
        }
        _boxBase.BeginUpdate();
        try
        {
            _boxBase.Items.Clear();
            _boxBase.Items.AddRange(camps);
            _boxBase.SelectedIndex = camps.Count == 1 ? 0 : camps.FindIndex(b => b.Id == selectedId);
        }
        finally { _boxBase.EndUpdate(); }
        BoxMessage(readError ? "Não foi possível ler os nomes locais. Confira a pasta de configurações." :
            camps.Count == 0 ? "Nenhuma base disponível para seu grupo." :
            $"{camps.Count} base(s) disponíveis. Escolha a base para viagem e acesso à Palbox.", readError);
    }

    private void RenameBase()
    {
        if (_boxBase.SelectedItem is not HomeBase camp || !_originalBaseNames.TryGetValue(camp.Id, out var original)) return;
        var ui = new AmberView();
        var input = Name(new TextBox { Text = camp.Name, MaxLength = BaseNames.MaxLength }, "Nome da base");
        System.Windows.Window window = null!;
        var save = ui.ActionButton("Salvar", () => window.DialogResult = true, true);
        var cancel = ui.ActionButton("Cancelar", () => window.DialogResult = false);
        save.IsDefault = true;
        cancel.IsCancel = true;
        var content = Stack(ui.Text($"Base em {camp.X}, {camp.Y} m", 18, "Gold", true),
            Space(input), Space(ui.Text("Nome local no PalTrainer. Deixe em branco para restaurar o nome original.")),
            Space(Pair(cancel, save)));
        window = ui.Window("PalTrainer · Renomear base", content, 460, 280, Shell);
        window.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        if (window.ShowDialog() != true || IsDisposed || _boxBase.SelectedItem is not HomeBase selected ||
            selected.Id != camp.Id) return;
        string name = input.Text.Trim();
        try
        {
            _baseNames.Save(camp.Id, name);
            _boxBase.Items[_boxBase.SelectedIndex] = camp with { Name = name.Length == 0 ? original : name };
            BoxMessage(name.Length == 0 ? "Nome original restaurado." : "Nome da base salvo no PalTrainer.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            BoxMessage("Não foi possível salvar o nome da base.", true);
        }
    }
}
