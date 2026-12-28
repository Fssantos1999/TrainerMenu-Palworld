namespace TrainerMenuExternal;
internal sealed partial class MainForm {
[STAThread] static void Main(){
Application.EnableVisualStyles();
using var f=new MainForm();
f.Size=new Size(980,760);
f.ShowPage(7);
f.Opacity=0;
f.Show();
for(var page=0;page<9;page++){ f.ShowPage(page); f.PerformLayout(); Application.DoEvents(); Console.WriteLine($"Page {page} OK");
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
        throw new Exception("inventory selection");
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
if (f._wildGenerate.Enabled || f._wildSpecies.SelectedItem is not WildSpecies { Id: "SheepBall" } ||
    f._wildLevel.Value != 10 || f._wildSpecies.Items.Count != 304 ||
    f._wildSpecies.Bottom >= f._wildLevel.Top || f._wildLevel.Bottom >= f._wildGenerate.Top ||
    f._wildGenerate.Bottom >= f._wildGenerate.Parent!.Height)
    throw new Exception("Wild Pal catalog, default or layout");
Console.WriteLine("Wild Pal offline UI OK");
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
