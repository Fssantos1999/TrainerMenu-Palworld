using System.Text.Json;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private void CheckTreePage()
    {
        using var catalog = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "MapData", "pois.json")));
        var points = catalog.RootElement.EnumerateArray()
            .Where(p => p.GetProperty("layerId").GetString() == "fast_travel")
            .Select(p => (Map: p.GetProperty("mapId").GetString(), Point: new FastTravelDestination(
                p.TryGetProperty("ftId", out var id) ? id.GetString()! : "Viagem rápida", Guid.NewGuid().ToString(), 1, default, 2)))
            .ToList();
        var interior = points.Where(x => x.Map == "worldtree").Select(x => x.Point).ToList();
        var exterior = points.Where(x => x.Map != "worldtree").Select(x => x.Point).ToList();
        var filtered = WorldTreeStop.Filter(points.Select(x => x.Point).Reverse());
        if (interior.Count != 15 || filtered.Count != interior.Count || filtered.Any(stop => !interior.Contains(stop.Destination))
            || filtered.Select(s => s.Name).Distinct().Count() != 15 || filtered[^1].Name != "Chefe final"
            || !exterior.Any(p => p.Id == "FootOfWorldTree") || WorldTreeStop.Filter(exterior).Count != 0)
            throw new Exception("World tree catalog filtering");

        var item = interior[0];
        var samples = WorldTreeStop.Filter([
            item with { Id = "WorldTree_C", NameNumber = 3 },
            item with { Id = "WorldTree_C", NameNumber = 2 },
            item with { Id = "WorldTree_C", NameNumber = -1 },
            item with { Id = "WorldTree_C_1" },
            item with { Id = "WorldTree_MiddleBoss", NameNumber = 4 },
            item with { Id = "WorldTree_MiddleBoss", NameNumber = 2 },
            item with { Id = "WorldTree_MiddleBoss", NameNumber = 3 },
            item with { Id = "WorldTree_Unknown" }]);
        if (!samples.Select(x => x.Name).SequenceEqual(["Setor C1","Setor C2","Chefe 1","Chefe 2","Chefe 3"]))
            throw new Exception("FName suffixes");
        if (_fastTravelNavigation!.Text != "Árvore do Mundo" ||
            Descendants(_fastTravelPage!).OfType<ListBox>().Count() != 1 ||
            Descendants(_fastTravelPage!).Any(c => c.Text.Contains("selvagens", StringComparison.OrdinalIgnoreCase)))
            throw new Exception("World tree navigation");

        bool running = _timer.Enabled;
        _timer.Stop();
        var original = Size;
        try
        {
            SetTreeDestinations(points.Select(x => x.Point));
            _fastTravelSelector.SelectedIndex = 3;
            var selected = (WorldTreeStop)_fastTravelSelector.SelectedItem!;
            SetTreeDestinations(interior.AsEnumerable().Reverse());
            if (_fastTravelSelector.Items.Count != 15 || _fastTravelSelector.SelectedItem as WorldTreeStop != selected ||
                _travelButton.Enabled || !_fastTravelSelector.Visible)
                throw new Exception("World tree selection or offline guard");
            foreach (var size in new[] { new Size(980,660), new Size(1320,840) })
            {
                Size = size;
                PerformLayout();
                Application.DoEvents();
                foreach (Control control in new Control[] { _travelButton, _refreshFastTravelButton, _fastTravelSelector })
                    if (!control.Parent!.ClientRectangle.Contains(control.Bounds)) throw new Exception("World tree clipping");
                if (Environment.GetEnvironmentVariable("TREE_PREVIEW") is string folder)
                {
                    using var image = new Bitmap(Width, Height);
                    DrawToBitmap(image, new Rectangle(Point.Empty, Size));
                    image.Save(Path.Combine(folder, $"Tree-{Width}.png"));
                }
            }
            SetTreeDestinations(exterior);
            if (_fastTravelSelector.Items.Count != 0 || !_treeEmpty.Visible || _travelButton.Enabled)
                throw new Exception("Exterior-only list");
            Console.WriteLine($"World tree OK: {interior.Count} internal, {exterior.Count} exterior excluded, FName, selection and offline guards");
        }
        finally
        {
            Size = original;
            RefreshState();
            if (running) _timer.Start();
        }
    }
}
