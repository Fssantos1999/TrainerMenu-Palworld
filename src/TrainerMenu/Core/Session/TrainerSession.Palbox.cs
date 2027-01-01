using System.Globalization;

namespace TrainerMenuExternal;

internal sealed record HomeBase(string Id, string Name, int X, int Y)
{
    public override string ToString() => $"{Name}  ·  {X}, {Y} m";
}

internal sealed record BoxPal(int Slot, string Species, int Level, int Stars, int Hp, int Melee, int Shot,
    int Defense, bool Favorite, bool Locked)
{
    public string Name => PalSpeciesNames.GetDisplayName(Species);
    public int Total => Hp + Melee + Shot + Defense;
}

internal sealed record BoxPage(int Index, int Pages, int Size, int Pending, List<BoxPal> Pals);

internal static class PalboxProtocol
{
    internal static bool IsId(string s) => s.Length == 32 && s.Any(c => c != '0') && s.All(char.IsAsciiHexDigitLower);

    private static string BaseName(string id, string name)
    {
        name = name.Trim();
        if (name.Length == 0) return $"Base {id[..6]}";
        const string prefix = "新規生成拠点テンプレート名";
        if (name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith("(仮)", StringComparison.Ordinal) &&
            int.TryParse(name.AsSpan(prefix.Length, name.Length - prefix.Length - 3),
                NumberStyles.None, CultureInfo.InvariantCulture, out int index))
            return $"Base {index + 1L}";
        return name;
    }
    private static int Number(string value, int min, int max) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max
            ? n : throw new FormatException();

    internal static List<HomeBase> ReadBases(string[] rows)
    {
        if (rows.Length is < 1 or > 513 || rows[0] != "bases") throw new FormatException();
        var result = new List<HomeBase>();
        var ids = new HashSet<string>();
        foreach (var line in rows.Skip(1))
        {
            if (line.Split(' ', 5) is not ["base", var id, var x, var y, var name] ||
                !IsId(id) || !ids.Add(id) || name.Length > 180) throw new FormatException();
            result.Add(new(id, BaseName(id, name),
                Number(x, -1000000, 1000000), Number(y, -1000000, 1000000)));
        }
        return result.OrderBy(b => b.Name).ThenBy(b => b.Id).ToList();
    }

    internal static BoxPage ReadPage(string[] rows, int requested)
    {
        if (rows.Length < 1 || rows[0].Split(' ') is not ["page", var index, var count, var size])
            throw new FormatException();
        var pages = Number(count, 1, 512);
        var capacity = Number(size, 1, 256);
        if (Number(index, 0, pages - 1) != requested || rows.Length > capacity + 1) throw new FormatException();
        var pals = new List<BoxPal>();
        var slots = new HashSet<int>();
        int pending = 0;
        foreach (var line in rows.Skip(1))
        {
            var fields = line.Split(' ');
            if (fields.Length < 2) throw new FormatException();
            var slot = Number(fields[1], 0, capacity - 1);
            if (!slots.Add(slot)) throw new FormatException();
            if (fields is ["pending", _]) { pending++; continue; }
            if (fields is not ["pal", _, var id, var level, var rank, var hp, var melee, var shot, var def, var fav, var locked] ||
                id.Length is < 1 or > 128 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
                throw new FormatException();
            pals.Add(new(slot + 1, id, Number(level, 1, 255), Math.Max(0, Number(rank, 0, 5) - 1),
                Number(hp, 0, 100), Number(melee, 0, 100), Number(shot, 0, 100), Number(def, 0, 100),
                Number(fav, 0, 1) == 1, Number(locked, 0, 1) == 1));
        }
        return new(requested, pages, capacity, pending, pals);
    }

    internal static async Task<string[]> SendAsync(string dir, ulong world, ulong pawn, string operation, string argument,
        Func<bool> current)
    {
        if (!(operation switch
        {
            "bases" => argument == "-",
            "page" => uint.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < 512,
            "open" => argument == "-" || IsId(argument),
            "travel" => IsId(argument),
            _ => false
        })) throw new FormatException();

        var token = Guid.NewGuid().ToString("N");
        var request = Path.Combine(dir, "request.txt");
        var reply = Path.Combine(dir, "result.txt");
        var tmp = request + "." + token;
        using var lease = new FileStream(Path.Combine(dir, "request.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        try
        {
            var deadline = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 4;
            File.WriteAllText(tmp, FormattableString.Invariant($"box1 {world} {pawn} {operation} {argument} {deadline} {token}"));
            if (!current()) return ["session"];
            File.Move(tmp, request, true);
            var until = Environment.TickCount64 + (operation == "travel" ? 12000 : 6000);
            while (Environment.TickCount64 < until)
            {
                await Task.Delay(125);
                if (!current()) return ["session"];
                string text;
                try
                {
                    if (!File.Exists(reply) || new FileInfo(reply).Length > 512 * 1024) continue;
                    text = File.ReadAllText(reply).ReplaceLineEndings("\n");
                }
                catch (IOException) { continue; }
                if (!text.StartsWith(token + " ", StringComparison.Ordinal) || !text.EndsWith("\nend", StringComparison.Ordinal)) continue;
                return text[(token.Length + 1)..^4].Split('\n');
            }
            return ["timeout"];
        }
        finally
        {
            File.Delete(tmp);
            File.Delete(request);
        }
    }
}

internal sealed partial class TrainerSession
{
    internal (int Pid, ulong World, ulong Player) PalboxSession =>
        RegistryAvailable && ProfileAvailable ? (ProcessId, _playerWorld, _player) : default;

    internal async Task<string[]> RequestPalboxAsync(string op, string arg)
    {
        var expected = PalboxSession;
        if (expected == default || _memory is not { } memory || Path.GetDirectoryName(memory.ExecutablePath) is not string folder)
            return ["session"];
        bool Current() => memory == _memory && memory.IsOpen && PalboxSession == expected &&
            !NoClipActive && !NoClipPending && !WildSpawnBusy && IsCurrentPlayer();
        if (!Current()) return ["session"];
        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerPalbox");
        if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")) || !File.Exists(Path.Combine(dir, "enabled.txt")))
            return ["module"];
        return await PalboxProtocol.SendAsync(dir, expected.World, expected.Player, op, arg, Current);
    }
}
