namespace TrainerMenuExternal;
internal sealed partial class MainForm {
[STAThread] static void Main(){
Application.EnableVisualStyles();
using var f=new MainForm();
f.Size=new Size(980,760);
f.ShowPage(7);
f.Opacity=0;
f.Show();
for(var page=0;page<9;page++){ f.ShowPage(page); f.PerformLayout(); Application.DoEvents(); Console.WriteLine($"Page {page} OK"); }
f.ShowPage(7);
var old = new ActiveSkillProfile("Teste",Guid.Empty,"Test",[131,137,319],DateTime.Now);
var resolved=PalWazaCatalog.ResolveProfile(old);
if(!resolved.Skills.SequenceEqual(new ushort[]{140,146,328})||PalWazaCatalog.ResolveProfile(resolved)!=resolved||PalWazaCatalog.GetCatalog().Count!=406)throw new Exception("migration");
Console.WriteLine("Migration OK");
var skills=PalWazaCatalog.GetCatalog().Take(3).ToArray();
var snap=new ActiveSkillSnapshot(0,3,skills);
f.ShowActiveSkillSnapshot(snap);
if(!f.TryGetSelectedSkillValues(snap,out var ids))throw new Exception("selection");
f._activeSkillProfiles.Items.Add(new ActiveSkillProfile("Chefes",Guid.Empty,"Test",ids,DateTime.Now));
f._activeSkillProfiles.SelectedIndex=0;
f._activeSkillSlots[1].SelectedItem=skills[0];
if(f.TryGetSelectedSkillValues(snap,out _))throw new Exception("duplicate");
f._activeSkillSlots[1].Text="xyz";
if(f.TryGetSelectedSkillValues(snap,out _))throw new Exception("invalid");
f.ShowActiveSkillSnapshot(snap);
f.UpdateActiveSkillButtons();
Console.WriteLine("UI smoke OK");
}}
