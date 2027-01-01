namespace TrainerMenuExternal;
internal sealed partial class MainForm {
[STAThread] static void Main(){
if (Environment.GetEnvironmentVariable("WEIGHT_READ_ONLY") == "1") { WeightSnapshot.ReadWeightSnapshot(); return; }
OfflineChecks.Run().GetAwaiter().GetResult();
Application.EnableVisualStyles();
using var f=new MainForm();
f.Size=new Size(980,760);
f.ShowPage(7);
f.Opacity=0;
f.Show();
using (var dialog = f.BuildModuleDialog())
{
    dialog.PerformLayout();
    if (dialog.Controls.Count == 0) throw new Exception("Missing module dialog");
    if (Environment.GetEnvironmentVariable("PALTRAINER_MODULE_PREVIEW") is string imagePath)
    {
        dialog.Opacity = 0;
        dialog.Show();
        var verify = Descendants(dialog).OfType<PremiumButton>().Single(b => b.Text == "Verificar");
        for (int i = 0; i < 200 && !verify.Enabled; i++) { Application.DoEvents(); Thread.Sleep(25); }
        Application.DoEvents();
        if (!verify.Enabled) throw new Exception("Module detection timed out");
        using var image = new Bitmap(dialog.Width, dialog.Height);
        dialog.DrawToBitmap(image, new Rectangle(Point.Empty, dialog.Size));
        image.Save(imagePath, System.Drawing.Imaging.ImageFormat.Png);
        dialog.Close();
    }
}
f.ShowPage(0);
f.RefreshState();
if (f._session.IsAttached || f._hungerSwitch.Enabled || f._recoverPlayerNeedsButton.Enabled)
    throw new Exception("disconnected hunger controls");
var initialSize = f.Size;
foreach (int width in new[] { 1320, 980 })
{
    f.Width = f.LogicalToDeviceUnits(width);
    f.PerformLayout();
    Application.DoEvents();
    var mod = f._connectButton.Parent!.Controls.Cast<Control>().Single(c => c.Text == "Módulos");
    if (mod.Right > f._connectButton.Left || f._connectionTitle.Right > mod.Left || mod.Left < 0)
        throw new Exception($"Module button overlap: {mod.Bounds}, {f._connectButton.Bounds}, {f._connectionTitle.Bounds}");
    var character = f._staminaSwitch.Parent!;
    var construction = f._buildMaterialsSwitch.Parent!;
    var grid = character.Parent!;
    int gap = grid.LogicalToDeviceUnits(12);
    var columns = grid.Controls.Cast<Control>().GroupBy(card => card.Left).ToArray();
    if (columns.Length != (width == 980 ? 1 : 2))
        throw new Exception("overview column count");
    foreach (var column in columns)
    {
        int top = 0;
        foreach (var card in column.OrderBy(c => c.Top))
        {
            if (card.Top != top || !grid.ClientRectangle.Contains(card.Bounds))
                throw new Exception("overview spacing or scroll extent");
            top = card.Bottom + gap;
        }
    }
    var generator = f._wildGenerate.Parent!;
    var progression = f._technologyPointsInput.Parent!;
    if (generator.Left != progression.Left || generator.Top != progression.Bottom + gap ||
        generator.Left != construction.Left)
        throw new Exception("overview generator placement");
}
f.Size = initialSize;
Console.WriteLine("Overview spacing OK");
for(var page=0;page<12;page++){ f.ShowPage(page); f.PerformLayout(); Application.DoEvents(); Console.WriteLine($"Page {page} OK");
if (page == 2) f.CheckTreePage();
if (page >= 10)
{
    if (page == 10)
    {
        if (f._download.Enabled || f._prepare.Enabled || f._restart.Enabled || f._onStart.Checked)
            throw new Exception("update defaults");
        f._release = new ReleaseInfo(new Version(99, 1, 1), "", 1, "", "");
        f.UpdateActions();
        if (!f._restart.Enabled) throw new Exception("restart unavailable");
        f._release = null;
        f.UpdateActions();
    }
    if (Environment.GetEnvironmentVariable("UPDATES_PREVIEW") is string dir)
    {
        if (page == 10)
        {
            if (Environment.GetEnvironmentVariable("UPDATES_PAGE") == "1") f._updates.SimulateCooldown();
            var query = f.QueryRelease();
            while (!query.IsCompleted) { Application.DoEvents(); Thread.Sleep(25); }
            if (f._release == null) throw new Exception(f._releaseStatus.Text);
        }
        else
        {
            var exe = Path.Combine(AppContext.BaseDirectory, "UiSmoke.exe");
            f._component = Path.GetFileName(exe);
            f.InspectComponent();
            for(int i = 0; i < 150 && f._trustResult == null; i++) {Application.DoEvents(); Thread.Sleep(20);}
            if (f._trustResult == null) throw new Exception(f._signature.Text);
        }
        foreach (var size in new[] { new Size(980,660), new Size(1320,840) })
        {
            f.Size = size;
            f.PerformLayout();
            Application.DoEvents();
            f.ShowPage(page);
            Application.DoEvents();
            if (f._updatesNavigation.Parent is ScrollableControl rail && rail.HorizontalScroll.Visible)
                throw new Exception("Horizontal navigation overflow");
            using var bmp = new Bitmap(f.Width,f.Height);
            f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
            bmp.Save(Path.Combine(dir,$"updates-{page}-{size.Width}.png"));
        }
        f.Size = initialSize;
    }
}
if (page == 9)
{
    if (!f._boxPage!.Visible || f._boxTravel.Enabled || f._boxOpen.Enabled || f._boxRefresh.Enabled ||
        ValidBoxKeys(5,5) || !ValidBoxKeys(0,0) || !ValidBoxKeys(3,6) || ValidBoxKeys(13,0))
        throw new Exception("Palbox offline guards");
    var camp = "base 0123456789abcdef0123456789abcdef -47 128 Costa Sul";
    bool held = true;
    if (BoxShortcut(true,false,false,ref held)!=null || BoxShortcut(false,false,false,ref held)!=null ||
        BoxShortcut(true,false,false,ref held)!="open" || BoxShortcut(true,false,false,ref held)!=null ||
        BoxShortcut(false,false,false,ref held)!=null || BoxShortcut(true,true,false,ref held)!=null ||
        BoxShortcut(false,false,false,ref held)!=null || BoxShortcut(false,true,true,ref held)!=null ||
        BoxShortcut(false,false,false,ref held)!=null || BoxShortcut(false,true,false,ref held)!="travel")
        throw new Exception("Palbox key edge guard");
    if (PalboxProtocol.ReadBases(["bases",camp]).Single().Name != "Costa Sul")
        throw new Exception("base name");
    static void Malformed(Action parse)
    {
        try { parse(); } catch (FormatException) { return; }
        throw new Exception("Palbox accepted malformed data");
    }
    Malformed(() => PalboxProtocol.ReadBases(["bases",camp,camp]));
    Malformed(() => PalboxProtocol.ReadPage(["page 0 2 30","pending 3","pending 3"],0));
    Malformed(() => PalboxProtocol.ReadPage(["page 1 2 30"],0));
    Malformed(() => PalboxProtocol.ReadPage(["page 0 2 30","pal 0 SheepBall 30 1 101 50 60 70 1 0"],0));
    f._boxData=PalboxProtocol.ReadPage(["page 0 2 30","pal 0 SheepBall 30 1 80 50 60 70 1 0",
        "pal 2 Anubis 52 5 100 100 100 98 0 0","pending 5"],0);
    f.RenderBox();
    if (f._boxTable.Rows.Count!=2 || f._boxData.Pending!=1) throw new Exception("Palbox count");
    f._boxSort.SelectedIndex=2;
    if ((int)f._boxTable.Rows[0].Cells[0].Value! != 3) throw new Exception("Palbox IV order");
    f._boxSort.SelectedIndex=3;
    if (f._boxTable.Rows.Count!=1) throw new Exception("Palbox favorites");
    f._boxSearch.Text="Anubis";
    if (f._boxTable.Rows.Count!=0) throw new Exception("Palbox search");
    f._boxSearch.Clear();
    f._boxSort.SelectedIndex=0;
    f.Size = new Size(980,660);
    f.PerformLayout();
    Application.DoEvents();
    foreach (var c in new Control[]{f._boxBase, f._boxLoadBases,f._boxTravel,f._boxRefresh,f._boxTable})
        if (!c.Parent!.ClientRectangle.Contains(c.Bounds) || c.Height<22) throw new Exception("Palbox clipped "+c.Text);
    if (Environment.GetEnvironmentVariable("PALBOX_PREVIEW") is string destination)
    {
        using var shot = new Bitmap(f.Width,f.Height);
        f.DrawToBitmap(shot,new Rectangle(Point.Empty,f.Size));
        shot.Save(destination);
    }
    f.Size=initialSize;
    f._boxData=null;
    f.RenderBox();
    Console.WriteLine("Palbox controls, pages, invalid responses, IVs and filters OK");
}
if (page == 8 && new[] { f._focusPlayer, f._focusDestination, f._minimapResetView }
    .Any(button => button.Parent == null || !button.Parent.ClientRectangle.Contains(button.Bounds)))
    throw new Exception("map toolbar clipping");
if (Environment.GetEnvironmentVariable("AMBER_PREVIEW") is string folder)
{
    f.ClientSize = new Size(1320, 900);
    f.PerformLayout();
    Application.DoEvents();
    if (page == 8)
        for (int i=0;i<60;i++){ Application.DoEvents(); Thread.Sleep(35); }
    using var bitmap = new Bitmap(f.Width,f.Height);
    f.DrawToBitmap(bitmap, new Rectangle(Point.Empty,f.Size));
    if (page == 0) bitmap.Save(Path.Combine(folder,"Dark-Amber.png"));
    using var thumb = new Bitmap(bitmap, 668, 470);
    thumb.Save(Path.Combine(folder,$"page{page}.png"));
} }
f.ShowPage(7);
f.ShowPage(6);
Application.DoEvents();
int originalCount = f._inventoryItemList.Items.Count;
var inventoryLayout = f._inventoryPage!.Controls.OfType<TableLayoutPanel>().Single();
var header = inventoryLayout.GetControlFromPosition(0, 0) ?? throw new Exception("Missing inventory header");
foreach (var label in header.Controls.OfType<Label>())
{
    int textHeight = TextRenderer.MeasureText(label.Text, label.Font, Size.Empty,
        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Height;
    if (label.Bottom > header.ClientSize.Height || label.Height < textHeight)
        throw new Exception($"Clipped header: {label.Text}");
}
if (f._inventoryItemCategoryFilter.TabIndex >= f._inventoryView.TabIndex ||
    f._inventoryView.TabIndex >= f._rarityFilter.TabIndex ||
    f._rarityFilter.TabIndex >= f._inventoryItemList.TabIndex ||
    f._hourPicker.TabIndex >= f._applyHour.TabIndex ||
    f._wildSearch.TabIndex >= f._wildSpecies.TabIndex)
    throw new Exception("keyboard navigation order");
// The preview loop pumps messages while drawing all nine pages. Start Tab from the actual filter.
f.Activate();
if (!f._inventoryItemCategoryFilter.Focus() ||
    !f.SelectNextControl(f._inventoryItemCategoryFilter, true, true, true, false) ||
    !f._inventoryView.Focused ||
    !f.SelectNextControl(f._inventoryView, false, true, true, false) ||
    !f._inventoryItemCategoryFilter.Focused)
    throw new Exception($"inventory forward/backward focus (form={f.ContainsFocus}, active={f.ActiveControl?.AccessibleName})");
foreach(var filter in new[] { f._inventoryItemCategoryFilter, f._inventoryView, f._rarityFilter })
{
    if(!filter.Focus() || !filter.Focused) throw new Exception("inventory filter focus");
    filter.DroppedDown=true;
    Application.DoEvents();
    if (!filter.DroppedDown) throw new Exception("inventory dropdown");
    filter.SelectedIndex=1;
    filter.DroppedDown=false;
    Application.DoEvents();
    if(filter.SelectedIndex!=1 || f._inventoryItemList.Items.Count >= originalCount)
        throw new Exception($"inventory selection {filter.AccessibleName}: index={filter.SelectedIndex}, count={f._inventoryItemList.Items.Count}/{originalCount}");
    filter.SelectedIndex=0;
    if(f._inventoryItemList.Items.Count!=originalCount) throw new Exception("inventory reset");
}
if(f._inventoryItemCategoryFilter.Bottom >= f._inventoryView.Top ||
    f._rarityFilter.Bottom >= f._inventoryItemList.Top) throw new Exception("inventory overlap");
if(Environment.GetEnvironmentVariable("AMBER_PREVIEW") is string preview)
{
    f._rarityFilter.SelectedIndex=f._rarityFilter.FindStringExact("Épico");
    f._inventoryItemCategoryFilter.Focus();
    Application.DoEvents();
    var panel=f._inventoryItemCategoryFilter.Parent!;
    using var catalog=new Bitmap(panel.Width,panel.Height);
    panel.DrawToBitmap(catalog,panel.ClientRectangle);
    using var crop=catalog.Clone(new Rectangle(0,0,panel.Width,205),catalog.PixelFormat);
    crop.Save(Path.Combine(preview,"Filtros.png"));
    f._rarityFilter.SelectedIndex=0;
    using var kit = f.BuildKitDialog();
    kit.Opacity = 0;
    kit.Show();
    Application.DoEvents();
    using var kitImage = new Bitmap(kit.Width, kit.Height);
    kit.DrawToBitmap(kitImage, new Rectangle(Point.Empty, kit.Size));
    kitImage.Save(Path.Combine(preview, "Kits.png"), System.Drawing.Imaging.ImageFormat.Png);
}
Console.WriteLine($"Inventory filters OK ({originalCount})");
f.ShowPage(7);
if (f._freezeTime.Enabled || f._resumeTime.Enabled || f._freezeTime.Bounds.IntersectsWith(f._resumeTime.Bounds) ||
    f._freezeTime.Top < f._applyHour.Bottom || f._resumeTime.Bottom > f._readClock.Top ||
    f._dayButton.Enabled || f._nightButton.Enabled || f._applyHour.Enabled || f._readClock.Enabled ||
    f._hourPicker.Enabled || f._hourPicker.Items.Count != 24 || f._hourPicker.SelectedIndex != 12 ||
    f._applyHour.Bounds.IntersectsWith(f._hourPicker.Bounds) || f._dayButton.Parent == null ||
    f._dayButton.Parent != f._nightButton.Parent || f._dayButton.Bounds.IntersectsWith(f._nightButton.Bounds) ||
    f._nightButton.Right > f._dayButton.Parent.ClientSize.Width)
    throw new Exception("world time layout or disconnected state");
Console.WriteLine("World time OK");
var old = new ActiveSkillProfile("Teste",Guid.Empty,"Test",[131,137,319],DateTime.Now);
var resolved=PalWazaCatalog.ResolveProfile(old);
if(!resolved.Skills.SequenceEqual(new ushort[]{140,146,328})||PalWazaCatalog.ResolveProfile(resolved)!=resolved||PalWazaCatalog.GetCatalog().Count!=406)throw new Exception("migration");
Console.WriteLine("Migration OK");
var allAttacks = PalWazaCatalog.GetCatalog();
var roll = allAttacks.Single(s => s.Value == 18);
if (!PalWazaCatalog.CanEquip(roll.Value) || f._activeSkillSlots.Any(box => box.Items.Count != 342 ||
    box.Items.Cast<ActiveSkill>().Any(s => !PalWazaCatalog.CanEquip(s.Value))))
    throw new Exception("attack catalog filtering");
foreach (ushort blocked in new ushort[] { 2, 3, 4, 5, 72 })
{
    if (!PalWazaCatalog.TryGetName(blocked, out _) || PalWazaCatalog.CanEquip(blocked))
        throw new Exception("legacy attack must be readable but unavailable");
    var broken = new ActiveSkillSnapshot(0, 1, [allAttacks.Single(s => s.Value == blocked)]);
    f.ShowActiveSkillSnapshot(broken);
    if (f.TryGetSelectedSkillValues(broken, out _) || !f._activeSkillSlots[0].Text.Contains("indisponível"))
        throw new Exception("blocked attack retained as a valid selection");
    f._activeSkillSlots[0].SelectedItem = roll;
    if (!f.TryGetSelectedSkillValues(broken, out var fixedIds) || !fixedIds.SequenceEqual(new ushort[] { 18 }))
        throw new Exception("manual repair of blocked attack");
}
Console.WriteLine("Unavailable attacks and Lamball repair OK");
var skills=PalWazaCatalog.GetCatalog().Where(s => s.Value is 43 or 65 or 315).ToArray();
var snap=new ActiveSkillSnapshot(0,3,skills);
f.ShowActiveSkillSnapshot(snap);
if(Environment.GetEnvironmentVariable("ATTACK_PREVIEW") is string output)
{
    f.ClientSize = new Size(1320,900);
    var slots=f._activeSkillSlots;
    foreach(var box in slots) box.Enabled=true;
    for(int i=0;i<12;i++)
    {
        var box=slots[i%3];
        box.Focus();
        box.SelectedIndex=i;
        box.Refresh();
        box.SelectedItem=skills[i%3];
        box.SelectionLength=0;
        Application.DoEvents();
    }
    f._activeSkillProfileName.Focus();
    Application.DoEvents();
    var grid=slots[0].Parent!;
    using var capture=new Bitmap(grid.Width, grid.Height);
    grid.DrawToBitmap(capture,grid.ClientRectangle);
    capture.Save(output);
    foreach (var slot in slots)
    {
        var textArea = new Rectangle(slot.Left + 5, slot.Top + 5, slot.Width - 34, slot.Height - 10);
        int dark = 0, light = 0;
        for (int x = textArea.Left; x < textArea.Right; x++)
            for (int y = textArea.Top; y < textArea.Bottom; y++)
            {
                float brightness = capture.GetPixel(x, y).GetBrightness();
                if (brightness < .35f) dark++;
                if (brightness > .70f) light++;
            }
        if (!SystemInformation.HighContrast && (light < 5 || dark < textArea.Width * textArea.Height / 2))
            throw new Exception("Attack text must render on a dark surface");
    }
    f.ShowActiveSkillSnapshot(snap);
}
if(!f.TryGetSelectedSkillValues(snap,out var ids))throw new Exception("selection");
f._activeSkillProfiles.Items.Add(new ActiveSkillProfile("Chefes",Guid.Empty,"Test",ids,DateTime.Now));
f._activeSkillProfiles.SelectedIndex=0;
f._activeSkillSlots[1].SelectedItem=skills[0];
if(f.TryGetSelectedSkillValues(snap,out _))throw new Exception("duplicate");
f._activeSkillSlots[1].Text="xyz";
if(f.TryGetSelectedSkillValues(snap,out _))throw new Exception("invalid");
f.ShowActiveSkillSnapshot(snap);
f.UpdateActiveSkillButtons();
if (!f.TryGetSelectedSkillValues(snap, out var restored) || !restored.SequenceEqual(ids))
    throw new Exception("undo after invalid text");
f.ShowActiveSkillSnapshot(new ActiveSkillSnapshot(0,1,[skills[0]]));
if (f._activeSkillSlots.Skip(1).Any(c => c.Enabled || c.Text.Length != 0))
    throw new Exception("stale slots");
var watch = System.Diagnostics.Stopwatch.StartNew();
for (int i = 0; i < 10000; i++) f.UpdateActiveSkillButtons();
var full = watch.Elapsed.TotalMilliseconds;
watch.Restart();
for (int i = 0; i < 10000; i++) f.UpdateAttackConnection();
Console.WriteLine($"10000 idle updates, disconnected: full={full:F2} ms, guarded={watch.Elapsed.TotalMilliseconds:F3} ms");
var missing = new PassiveSkillTable().Resolve(123, 0);
var lucky = new PalPassive(456, "Rare");
if (!missing.IsInvalid || missing.Value != 123 || lucky.Label != "Sorte")
    throw new Exception("passive slot or localized label");
f.ShowPassiveSnapshot(new(0, 1, [missing], [lucky]));
f._currentPassives.SelectedIndex = 0;
foreach (var label in new[] { "Sorte", "Raro", "Rare" })
{
    f._availablePassives.Text = label;
    if (f.FindNewPassive() != lucky || f._currentPassives.SelectedItem as PalPassive != missing)
        throw new Exception($"passive selection: {label}");
}
f.ClearPassiveSnapshot();
Console.WriteLine("Passive slot and aliases OK");
foreach (var box in f._activeSkillSlots.Append(f._availablePassives))
{
    if (box.DropDownStyle != ComboBoxStyle.DropDown || box.AutoCompleteMode != AutoCompleteMode.SuggestAppend ||
        box.AutoCompleteSource != AutoCompleteSource.ListItems) throw new Exception("editable combo lost autocomplete");
}
using (var host = new Form { Opacity=0, ShowInTaskbar=false })
{
    var editor = new AmberFilter { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.ListItems, Width = 220 };
    editor.Items.AddRange(["SeaGush","FlareArrow"]);
    var choice = new AmberFilter { Top=50, Width=220, FormattingEnabled=true };
    choice.Format += (_,e) => e.Value = "Kit " + e.ListItem;
    choice.Items.Add(1);
    host.Controls.AddRange([editor, choice]);
    DarkAmber.StyleNativeControls(host);
    host.Show();
    Application.DoEvents();
    foreach(var box in new[] { editor, choice })
    {
        box.Focus();
        box.DroppedDown = true;
        Application.DoEvents();
        if(!box.DroppedDown) throw new Exception("dropdown failed");
        box.SelectedIndex=0;
        box.DroppedDown=false;
    }
    if(choice.GetItemText(choice.SelectedItem)!="Kit 1" || editor.Text!="SeaGush") throw new Exception("selector formatting");
    editor.Focus();
    editor.SelectAll();
    editor.SelectedText="Flare";
    if(!editor.Text.StartsWith("Flare")) throw new Exception("selector edit");
    editor.SelectedIndex=1;
    if(editor.Text!="FlareArrow") throw new Exception("selector commit");
}
Console.WriteLine("Amber selectors OK");
if (f._noClipTurbo.Value != 2m || f._noClipTurbo.Bottom >= f._noClipToggle.Top ||
    f._noClipTurbo.Left < f._noClipTurboInfo.Right || f._noClipTurbo.Top <= f._speedInput.Bottom)
    throw new Exception("NoClip turbo layout or default");
f._noClipTurbo.Value = 100;
if (f._noClipTurbo.Value != 50) throw new Exception("NoClip turbo ceiling");
f._noClipTurbo.Value = 0;
if (f._noClipTurbo.Value != 1) throw new Exception("NoClip turbo minimum");
f._noClipTurbo.Value = 2m;
if (f._noClipToggle.Enabled || f._noClipReturn.Enabled || f._noClipToggle.Top <= f._speedInput.Bottom ||
    f._noClipReturn.Left <= f._noClipToggle.Right || f._noClipHint.Bottom > f._noClipToggle.Parent!.Height)
    throw new Exception("NoClip layout or disconnected state");
var linkDir = Directory.CreateTempSubdirectory("PalTrainer-NoClip-");
try
{
    var link = new NoClipLink(linkDir.FullName, 123, 456);
    var request = Path.Combine(linkDir.FullName, "request.txt");
    var result = Path.Combine(linkDir.FullName, "result.txt");
    link.Start(0);
    var fields = File.ReadAllText(request).Split(' ');
    if (!link.Pending || link.Active || fields[2] != "start" || fields[6] != "200") throw new Exception("unconfirmed NoClip");
    File.WriteAllText(result, "wrong 1 active");
    link.Poll(100);
    if (link.Active) throw new Exception("stale NoClip response");
    File.WriteAllText(result, fields[4] + " 1 active:200");
    link.Poll(200);
    link.Poll(1500);
    if (!link.Active || File.ReadAllText(request).Split(' ')[2] != "keep") throw new Exception("NoClip renewal");
    link.Stop(false, 1600);
    File.WriteAllText(result, fields[4] + " 2 active:200");
    link.Poll(1700);
    if (!link.Pending) throw new Exception("late NoClip renewal");
    File.WriteAllText(result, fields[4] + " 3 off");
    link.Poll(1800);
    if (!link.Finished || link.Active) throw new Exception("NoClip stop");
    var adjustable = new NoClipLink(linkDir.FullName, 123, 456) { Turbo = 1.25m };
    adjustable.Start(0);
    var first = File.ReadAllText(request).Split(' ');
    if (first[6] != "125") throw new Exception("NoClip decimal encoding");
    File.WriteAllText(result, first[4] + " 1 active:125");
    adjustable.Poll(10);
    adjustable.Turbo = 50;
    adjustable.Poll(20);
    if (!adjustable.Active || File.ReadAllText(request).Split(' ') is not [_, _, "keep", _, _, "2", "5000"])
        throw new Exception("NoClip live turbo update");
    adjustable.Turbo = 4;
    adjustable.Turbo = 2.25m;
    adjustable.Poll(30);
    if (File.ReadAllText(request).Split(' ')[5] != "2") throw new Exception("NoClip inflight overwrite");
    File.WriteAllText(result, first[4] + " 2 active:5000");
    adjustable.Poll(40);
    if (File.ReadAllText(request).Split(' ') is not [_, _, "keep", _, _, "3", "225"])
        throw new Exception("NoClip latest value lost");
    File.WriteAllText(result, first[4] + " 3 active:225");
    adjustable.Poll(50);
    if (!adjustable.Active || !adjustable.Status.Contains("× confirmado")) throw new Exception("NoClip ack");
    var timeout = new NoClipLink(linkDir.FullName, 123, 456);
    timeout.Start(0);
    timeout.Poll(3600);
    if (!timeout.Finished || File.ReadAllText(request).Split(' ')[2] != "back")
        throw new Exception("NoClip timeout");
}
finally
{
    File.Delete(Path.Combine(linkDir.FullName, "request.txt"));
    File.Delete(Path.Combine(linkDir.FullName, "result.txt"));
    linkDir.Delete();
}
Console.WriteLine("NoClip layout, lease, stale replies and timeout OK");
f.ShowPage(0);
Application.DoEvents();
var wildCard = f._wildGenerate.Parent!;
var globalSearch = Descendants(f).OfType<TextBox>().Single(t => t.AccessibleName == "Buscar recurso");
foreach (string keyword in new[] { "Sortear", "Biblioteca", "Espécie selvagem" })
{
    globalSearch.Text = keyword;
    if (!wildCard.Visible) throw new Exception("Generator search: " + keyword);
}
globalSearch.Clear();
Rectangle WithinCard(Control control) => wildCard.RectangleToClient(control.RectangleToScreen(control.ClientRectangle));
if (f._wildGenerate.Enabled || f._wildSpecies.SelectedItem is not WildSpecies { Id: "SheepBall" } ||
    f._wildLevel.Value != 10 || f._wildSpecies.Items.Count != 297 ||
    WithinCard(f._wildSpecies).Bottom >= WithinCard(f._wildLevel).Top ||
    WithinCard(f._wildLevel).Bottom >= f._wildGenerate.Top ||
    f._wildGenerate.Bottom >= f._wildGenerate.Parent!.Height)
    throw new Exception("Wild Pal catalog, default or layout");
var permitted = PalSpeciesNames.WildIds.ToHashSet(StringComparer.Ordinal);
if (permitted.Count != 297 || !permitted.SetEquals(File.ReadAllLines("ue4ss/TrainerWildPal/species.txt")) ||
    WildPalCatalog.All.Any(p => p.Name == "Unidentified Pal" || p.Name == "en_text" ||
        p.Available && p.ToString().Contains("Sem nome")) ||
    WildPalCatalog.All.Where(p => p.Kind == "Pal").Select(p => p.Number).Distinct().Count() != 288)
    throw new Exception("Wild Pal catalog and module mismatch");
var wildPreview = Environment.GetEnvironmentVariable("WILD_PREVIEW");
if (wildPreview != null)
{
    using var image = new Bitmap(wildCard.Width,wildCard.Height);
    wildCard.DrawToBitmap(image,wildCard.ClientRectangle);
    image.Save(wildPreview, System.Drawing.Imaging.ImageFormat.Png);
}
{
    using var editor = f.BuildWildEditor(WildPalCatalog.Allowed["SheepBall"],10);
    editor.Opacity=0;
    editor.Show();
    Application.DoEvents();
    if (!Screen.FromControl(f).WorkingArea.Contains(editor.Bounds))
        throw new Exception("Wild editor extends beyond working area");
    if (wildPreview != null)
    {
        using var previewImage = new Bitmap(editor.Width,editor.Height);
        editor.DrawToBitmap(previewImage,new Rectangle(Point.Empty,editor.Size));
        previewImage.Save(wildPreview+".editor.png",System.Drawing.Imaging.ImageFormat.Png);
    }
    PremiumButton ActionButton(string text) => Descendants(editor).OfType<PremiumButton>().Single(b=>b.Text==text);
    AmberFilter Field(string name) => Descendants(editor).OfType<AmberFilter>().Single(b=>b.AccessibleName==name);
    var scrollArea = editor.Controls.OfType<Panel>().Single(c => c.AutoScroll);
    var modelName = Descendants(editor).OfType<TextBox>().Single(c => c.AccessibleName == "Nome do modelo");
    static Rectangle ScreenBox(Control c) => c.RectangleToScreen(c.ClientRectangle);
    var ivHeading = Descendants(editor).OfType<Label>().Single(c => c.Text=="Potenciais (IVs)");
    var location = Descendants(editor).OfType<Label>().Single(c => c.Text=="5 m à sua frente");
    foreach (string attack in new[] { "Corpo a corpo", "À distância" })
        if (Field(attack).Parent!.Controls.OfType<Label>().Single().Text != "Ataque " + attack.ToLowerInvariant())
            throw new Exception("Wild IV label: " + attack);
    foreach (var size in new[] {new Size(650,582),new Size(545,450)})
    {
        editor.ClientSize = editor.LogicalToDeviceUnits(size);
        Application.DoEvents();
        var first = ScreenBox(Field("Sexo"));
        var second = ScreenBox(Field("Tipo de encontro"));
        var third = ScreenBox(Field("Estrelas"));
        var shortcut = ScreenBox(ActionButton("Todos em 100"));
        var quantity = ScreenBox(Field("Quantidade"));
        var place = ScreenBox(location.Parent!);
        if (quantity.Right >= place.Left || Math.Abs(quantity.Top - place.Top) > 1 ||
            Math.Abs(quantity.Bottom - place.Bottom) > editor.LogicalToDeviceUnits(2) ||
            location.GetPreferredSize(Size.Empty).Width > location.Width)
            throw new Exception($"Wild destination row: {quantity} / {place}");
        int titleCenter = ScreenBox(ivHeading).Top + ivHeading.Height / 2;
        if (scrollArea.HorizontalScroll.Visible || first.Top!=second.Top || third.Top!=second.Top ||
            first.Right>=second.Left || second.Right>=third.Left || titleCenter<shortcut.Top || titleCenter>=shortcut.Bottom)
            throw new Exception("Wild editor columns or IV heading");
        var footerY = ScreenBox(ActionButton("Aplicar perfil")).Top;
        Field("Sexo").Focus();
        foreach (Control next in new Control[] {Field("Tipo de encontro"), Field("Estrelas"),
            Field("Quantidade"), ActionButton("Todos em 100"), Field("HP")})
        {
            if (!editor.SelectNextControl(editor.ActiveControl,true,true,true,false) || editor.ActiveControl!=next)
                throw new Exception("Wild editor tab order: " + next.AccessibleName);
        }
        modelName.Focus();
        Application.DoEvents();
        if (!ScreenBox(scrollArea).Contains(ScreenBox(modelName.Parent!)) ||
            ScreenBox(ActionButton("Aplicar perfil")).Top!=footerY || ScreenBox(ActionButton("Cancelar")).Top!=footerY ||
            ScreenBox(ActionButton("Restaurar padrão")).Top!=footerY)
            throw new Exception("Wild editor footer or model name clipped");
        Field("Sexo").Focus();
    }
    Console.WriteLine("Wild editor compact layout, tab order and fixed footer OK");
    Field("Quantidade").SelectedIndex = 2;
    Field("Tipo de encontro").SelectedIndex = 2;
    if (Field("Quantidade").Enabled || Field("Quantidade").SelectedIndex != 0)
        throw new Exception("Alpha count lock");
    ActionButton("Restaurar padrão").PerformClick();
    if (!Field("Quantidade").Enabled) throw new Exception("Reset after Alpha");
    ActionButton("Todos em 100").PerformClick();
    Field("Ataque 1").SelectedIndex = Field("Ataque 2").SelectedIndex = 1;
    ActionButton("Aplicar perfil").PerformClick();
    if (editor.DialogResult == DialogResult.OK || f._wildOptions.Custom) throw new Exception("Repeated attacks");
    Field("Ataque 2").SelectedIndex = 2;
    Field("Passiva 1").SelectedIndex = 1;
    modelName.Focus();
    Application.DoEvents();
    if (!scrollArea.RectangleToScreen(scrollArea.ClientRectangle).Contains(modelName.RectangleToScreen(modelName.ClientRectangle)))
        throw new Exception("Wild profile name clipped");
    if (wildPreview != null)
    {
        using var bottom = new Bitmap(editor.Width,editor.Height);
        editor.DrawToBitmap(bottom,new Rectangle(Point.Empty,editor.Size));
        bottom.Save(wildPreview+".skills.png",System.Drawing.Imaging.ImageFormat.Png);
    }
    ActionButton("Aplicar perfil").PerformClick();
    if (f._wildOptions is not { Hp:100, Melee:100, Shot:100, Defense:100, Passives.Length:1, Attacks.Length:2 })
        throw new Exception("Wild editor IV shortcuts and skills");
    f._wildOptions = new();
}
var advanced = new WildOptions(2,true,false,4,100,99,98,97,3) { Passives=["Rare","CraftSpeed_up2"], Attacks=[10,11,12] };
if (!advanced.Valid("SheepBall") || advanced.Encode(0)!="2 1 0 4 100 99 98 97 0 Rare,CraftSpeed_up2 10,11,12" ||
    (advanced with {Alpha=true}).Valid("SheepBall") || (advanced with {Attacks=[6]}).Valid("SheepBall") ||
    (advanced with {Passives=["Rare","Rare"]}).Valid("SheepBall") || advanced.Valid("YakushimaMonster001") ||
    !(new WildOptions(Alpha:true)).Valid("Anubis")) throw new Exception("Advanced wild guards");
var wildPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
try
{
    var data=new WildLibrary();
    data.Favorites.Add("SheepBall");
    data.Templates.Add(new WildPreset("Modelo", "SheepBall",10,advanced));
    data.History.Add(data.Templates[0]);
    if (!data.Save(wildPath)) throw new Exception("Wild library save");
    var loaded=WildLibrary.Load(wildPath);
    if(!loaded.Favorites.Contains("SheepBall") || loaded.Templates.Single().Options.Encode(0)!=advanced.Encode(0) ||
        loaded.History.Count!=1) throw new Exception("Wild library reload");
    File.WriteAllText(wildPath,"{");
    if(WildLibrary.Load(wildPath).Save(wildPath)) throw new Exception("Wild library corrupted file protection");
}
finally {File.Delete(wildPath);}
Console.WriteLine("Wild templates, history, favorites and profile limits OK");
var mailbox = Directory.CreateTempSubdirectory("WildPalSmoke-");
try
{
    var requestPath = Path.Combine(mailbox.FullName, "request.txt");
    var replyPath = Path.Combine(mailbox.FullName, "result.txt");
    using (var channel = new WildPalChannel(mailbox.FullName))
    {
        channel.Send("first");
        try
        {
            using var competitor = new WildPalChannel(mailbox.FullName);
            throw new Exception("Concurrent wild request allowed");
        }
        catch (IOException) { }
        foreach (var reply in new[] { "old ok SheepBall 10 500", "first ok SheepBall 10", "" })
        {
            File.WriteAllText(replyPath, reply);
            if (channel.ReadReply("first") != null) throw new Exception("Stale or partial reply");
        }
        File.WriteAllText(replyPath, "first ok SheepBall 10 500\r\n");
        if (channel.ReadReply("first") is not ["first","ok","SheepBall","10","500"])
            throw new Exception("Valid reply lost");
        channel.Send("pending");
    }
    if (File.Exists(requestPath)) throw new Exception("Pending request survived cancellation");
    using (var channel = new WildPalChannel(mailbox.FullName))
    {
        channel.Send("pending");
        File.WriteAllText(requestPath, "replacement");
    }
    if (File.ReadAllText(requestPath) != "replacement") throw new Exception("Wrong request deleted");
    var libraryPath = Path.Combine(mailbox.FullName, "WildPals.json");
    File.WriteAllText(libraryPath, "{}");
    using (var lockedLibrary = File.OpenRead(libraryPath))
    {
        if (new WildLibrary().Save(libraryPath)) throw new Exception("Replaced locked library");
    }
    if (File.ReadAllText(libraryPath) != "{}") throw new Exception("Damaged locked library");
    using (var channel = new WildPalChannel(mailbox.FullName))
    {
        using var fileLock = File.Open(requestPath, FileMode.Open, FileAccess.Read, FileShare.None);
        try { channel.Send("locked"); throw new Exception("Expected locked request"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        fileLock.Dispose();
        if (File.ReadAllText(requestPath) != "replacement") throw new Exception("Locked request changed");
    }
    if (mailbox.GetFiles("*.tmp").Length != 0 || mailbox.GetFiles("*.lock").Length != 0)
        throw new Exception("Wild request temporary file or lease leaked");
}
finally { mailbox.Delete(true); }
Console.WriteLine("Wild request locking, cancellation, replacement and stale replies OK");
var rules = File.ReadAllLines("ue4ss/TrainerWildPal/advanced.tsv").Select(row => row.Split('\t'))
    .ToDictionary(row => (row[0],row[1]),row => row[2]);
foreach (var pal in WildPalCatalog.All.Where(p => p.Kind=="Pal"))
{
    if (!WildPalCatalog.All.Any(a => a.Kind=="Alfa" && a.Id == rules[("alpha",pal.Id)] &&
        a.Id.Equals("BOSS_"+pal.Id,StringComparison.OrdinalIgnoreCase))) throw new Exception("Missing alpha: "+pal.Id);
    foreach(var skill in PalWazaCatalog.GetCatalog())
    {
        var owner=rules.GetValueOrDefault(("attack",skill.Value.ToString()));
        if ((owner=="any" || owner==pal.Id)!=WildOptions.Compatible(skill.Value,pal.Id))
            throw new Exception($"Wild attack mismatch {pal.Id} {skill.Value}");
    }
}
foreach (var trait in PalPassive.CatalogIds)
    if(!rules.ContainsKey(("passive",trait))) throw new Exception("Missing wild trait "+trait);
Console.WriteLine("Wild module allowlist matches game catalogs");
f.ShowPage(0);
Application.DoEvents();
f._wildElement.SelectedItem="Água";
var originalWild=f._wildSpecies.SelectedItem as WildSpecies;
Descendants(wildCard).OfType<PremiumButton>().Single(b=>b.Text=="Sortear").PerformClick();
if (f._wildSpecies.SelectedItem is not WildSpecies drawn || drawn==originalWild || !drawn.Elements.Contains("Água"))
    throw new Exception("Random filtered species");
f._wildElement.SelectedIndex=0;
f._wildSearch.Text = "fuack";
if (f._wildSpecies.Items.Count != 2) throw new Exception("Fuack lookup");
f._wildSearch.Text = "#005b";
if (f._wildSpecies.SelectedItem is not WildSpecies { Id: "BluePlatypus_Fire" }) throw new Exception("Paldeck suffix");
f._wildElement.SelectedItem = "Fogo";
if (f._wildSpecies.Items.Count != 1) throw new Exception("Secondary element");
f._wildSearch.Text = "agua";
if (f._wildSpecies.Items.Count == 0) throw new Exception("Accent insensitive search");
f._wildSearch.Clear();
f._wildElement.SelectedIndex = 0;
f._wildCategory.SelectedItem = "Lendários";
if (f._wildSpecies.Items.Count != 6) throw new Exception("Legendary filter");
f._wildCategory.SelectedItem = "Variantes";
if (f._wildSpecies.Items.Count != 84) throw new Exception("Variant filter");
f._wildCategory.SelectedItem = "Chefes";
if (f._wildSpecies.Items.Count == 0 || f._wildLevel.Enabled || f._wildSpecies.Items.Cast<WildSpecies>().Any(p => permitted.Contains(p.Id)))
    throw new Exception("Boss guard");
f._wildCategory.SelectedItem = "Indisponíveis";
if (f._wildSpecies.Items.Count != 26 || f._wildLevel.Enabled || f._wildSpecies.Items.Cast<WildSpecies>().Any(p => permitted.Contains(p.Id)))
    throw new Exception("Unavailable species guard");
f._wildSearch.Text = "StrawHatCat";
if (f._wildSpecies.Items.Count != 1 || f._wildGenerate.Enabled) throw new Exception("Unidentified species");
f._wildSearch.Text = "sem-resultado";
if (f._wildSpecies.SelectedItem != null || f._wildLevel.Enabled || f._wildGenerate.Enabled) throw new Exception("Empty filters");
f._wildSearch.Clear();
f._wildCategory.SelectedIndex = 0;
Console.WriteLine("Wild Pal filters, catalog, offline UI and blocked species OK");
f._clockContext = (1, 65536);
f._clockHeld = true;
f._clockRenewal.Start();
f.RefreshClock();
if (f._clockHeld || f._clockRenewal.Enabled || f._clockContext != default)
    throw new Exception("clock survived disconnect");
f.BeginTravelOperation();
if (f._timer.Enabled || f._connectButton.Enabled || !f._travelBusy)
    throw new Exception("travel guard");
f.Close();
if (f.IsDisposed || !f._closeAfterTravel) throw new Exception("closed during travel");
f.EndTravelOperation();
if (!f.IsDisposed || f._timer.Enabled || f._overlayTimer.Enabled)
    throw new Exception("deferred close failed");
Console.WriteLine("Clock reset and deferred close OK");
Console.WriteLine("UI smoke OK");
}}
