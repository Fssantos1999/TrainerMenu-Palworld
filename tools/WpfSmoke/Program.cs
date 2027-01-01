using Size = System.Drawing.Size;
using Point = System.Drawing.Point;
using System.IO;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UI = System.Windows.Controls;
using W = System.Windows;
using TrainerMenuExternal;

internal static partial class Program
{
    private static int result = 1;
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var app = new W.Application { ShutdownMode = W.ShutdownMode.OnExplicitShutdown };
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(app.Dispatcher));
            var baseDirectory = Directory.CreateTempSubdirectory("PalTrainer-BaseDialog-");
            using var form = new MainForm(baseDirectory.FullName);
            form.BindLifetime();
            form.Shell.ContentRendered += async (_, _) =>
            {
                try
                {
                    await Task.Delay(250);
                    await Test(form, args.FirstOrDefault());
                    baseDirectory.Delete(true);
                    await app.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                    Check(form.IsDisposed && !form.Shell.IsVisible, "Janela principal ainda aberta");
                    result = 0;
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); }
                finally
                {
                    if (form.Shell.IsVisible) form.Shell.Close();
                    app.Shutdown(result);
                }
            };
            var code = app.Run(form.Shell);
            Console.WriteLine($"Saída WPF {code}, formulário descartado: {form.IsDisposed}");
            if (!form.IsDisposed || code != 0) return 1;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); }
        return result;
    }

    private static IEnumerable<T> Elements<T>(W.DependencyObject root) where T : W.DependencyObject
    {
        if (root is T current) yield return current;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var value in Elements<T>(VisualTreeHelper.GetChild(root, i))) yield return value;
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    private static void TestFieldEvents(AmberView view)
    {
        var camp = PalboxProtocol.ReadBases(["bases",
            "base 0123456789abcdef0123456789abcdef -2091 840 新規生成拠点テンプレート名0(仮)"]).Single();
        Check(camp.ToString() == "Base 1  ·  -2091, 840 m", "Nome provisório da base");
        var directory = Directory.CreateTempSubdirectory("PalTrainer-BaseNames-");
        try
        {
            var aliases = new BaseNames(directory.FullName);
            aliases.Save(camp.Id, "Mineração");
            Check(new BaseNames(directory.FullName).Read(camp) == "Mineração", "Nome persistente");
            Check(aliases.Read(camp with { Id = new string('a', 32), Name = "東京" }) == "東京", "Outra base");
            aliases.Save(camp.Id, "");
            Check(aliases.Read(camp) == "Base 1", "Restaurar nome");
        }
        finally { directory.Delete(true); }
        var source = new ChoiceState();
        int commits = 0, selections = 0, lists = 0;
        var picker = view.Picker(source, committed: () => commits++);
        source.SelectedIndexChanged += (_, _) => selections++;
        source.OptionsChanged += (_, _) => lists++;
        source.Items.AddRange(["A", "B"]);
        source.BeginUpdate();
        source.Items.Clear();
        source.Items.AddRange(["C", "D"]);
        source.EndUpdate();
        Check(lists == 2 && selections == 0 && picker.SelectedIndex == -1 &&
            Equals(picker.Items[0], "C"), "Atualização de opções sem seleção");
        source.SelectedIndex = 1;
        source.SelectedIndex = 1;
        Check(picker.SelectedIndex == 1 && commits == 0 && selections == 1, "Seleção programática");
        picker.SelectedIndex = 0;
        Check(source.Text == "C" && commits == 1 && selections == 2, "Evento duplicado no seletor");
        source.Items[0] = "Novo nome";
        Check(picker.SelectedIndex == 0 && picker.Text == "Novo nome" && commits == 1, "Renomear sem trocar seleção");
        source.Items.Clear();
        Check(picker.SelectedIndex == -1 && picker.Items.Count == 0 && commits == 1, "Limpeza de opções");
        var command = new CommandState { Enabled = false };
        int calls = 0;
        command.Click += (_, _) => calls++;
        command.PerformClick();
        command.Enabled = true;
        command.PerformClick();
        Check(calls == 1, "Estado de comando");
    }

    private static async Task Test(MainForm form, string? output)
    {
        var window = form.Shell;
        Check(!typeof(MainForm).Assembly.GetReferencedAssemblies().Any(a => a.Name!.StartsWith("System.Windows.Forms")), "Dependência WinForms");
        var nav = Elements<UI.Border>(window).Single(x => AutomationProperties.GetName(x) == "Navegação");
        var page = Elements<UI.Grid>(window).Single(x => AutomationProperties.GetName(x) == "Recursos");
        var map = Elements<MinimapSurface>(page).Single();
        var palette = new AmberView();
        TestFieldEvents(palette);
        foreach (var key in new[] { "Canvas", "Surface", "Ink", "Gold", "Outline", "Raised", "Muted", "Selection" })
        {
            var brush = (SolidColorBrush)palette.Paint(key);
            var color = (System.Drawing.Color)typeof(DarkAmber).GetField(key,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
            Check(brush.IsFrozen && brush.Color.R == color.R && brush.Color.G == color.G && brush.Color.B == color.B, key);
        }
        var buttons = Elements<UI.Button>(nav).Where(b => b.Parent is UI.StackPanel).ToArray();
        Check(buttons.Length == 12, "Navegação incompleta");
        void Capture(string name, W.Window? popup = null)
        {
            if (output == null) return;
            Directory.CreateDirectory(output);
            var root = (W.FrameworkElement)(popup ?? window).Content;
            root.UpdateLayout();
            var dpi = VisualTreeHelper.GetDpi(root);
            var surface = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX),
                (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            surface.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(surface));
            using var stream = File.Create(Path.Combine(output, name + ".png"));
            png.Save(stream);
        }
        var timers = await TestDesktop(form, Capture);
        async Task Click(UI.Button button)
        {
            var peer = new ButtonAutomationPeer(button);
            ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
            await button.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            await Task.Delay(60);
        }
        static UI.Button Find(W.DependencyObject root, string caption) =>
            Elements<UI.Button>(root).Single(b => b.IsVisible && Equals(b.Content, caption));
        static void Press(UI.Button button)
        {
            Check(button.IsEnabled, "Botão indisponível: " + button.Content);
            button.RaiseEvent(new W.RoutedEventArgs(UI.Button.ClickEvent));
        }
        void Modal(Action open, string caption, Action<W.Window> inspect)
        {
            Exception? failure = null;
            bool inspected = false;
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            timer.Tick += (_, _) =>
            {
                var popup = window.OwnedWindows.OfType<W.Window>().FirstOrDefault(w => w.IsVisible);
                if (popup == null) return;
                if (caption == "Gerenciador" && Elements<UI.Button>(popup)
                    .Any(b => Equals(b.Content, "Fechar") && !b.IsEnabled)) return;
                timer.Stop();
                try
                {
                    Check(popup.Title.Contains(caption), "Título: " + popup.Title);
                    inspect(popup);
                    inspected = true;
                }
                catch (Exception ex) { failure = ex; }
                finally { if (popup.IsVisible) popup.Close(); }
            };
            timer.Start();
            try { open(); }
            finally { timer.Stop(); }
            if (failure != null) throw failure;
            Check(inspected, "Não abriu " + caption);
            Console.WriteLine("OK diálogo WPF " + caption);
        }
        foreach (var size in new[] { new Size(1320,840), new Size(980,660) })
        {
            window.Width = size.Width;
            window.Height = size.Height;
            await Task.Delay(160);
            for (int index = 0; index < buttons.Length; index++)
            {
                var button = buttons[index];
                await Click(button);
                Check(Equals(button.Tag, "current"), "Seleção " + index);
                Check(map.IsVisible == (index == 4), "Mapa");
                Check(Elements<UI.TextBlock>(page).Any(x => x.IsVisible && x.FontSize >= 27), "Página vazia");
                if (index == 4)
                {
                    await map.LoadMapAsync().WaitAsync(TimeSpan.FromSeconds(15));
                    Check(map.Ready && map.ActualWidth > 250 && map.ActualHeight > 200, "Superfície do mapa");
                    Capture($"{size.Width}-map");
                    var center = new Point((int)map.ActualWidth / 2, (int)map.ActualHeight / 2);
                    for (int i = 0; i < 20; i++) map.ZoomAt(center, 120);
                    Check(map.Zoom == 8, "Zoom máximo");
                    for (int i = 0; i < 32; i++) map.ZoomAt(center, -120);
                    Check(map.Zoom == .75f, "Zoom mínimo");
                    map.ResetView();
                    var location = new System.Numerics.Vector3(-375008, -4, 100);
                    MinimapTarget Target(string id) => new(id, id, location, DarkAmber.Gold, MinimapTargetKind.CatalogPoi);
                    map.SetFrame(null, [Target("B"), Target("A")]);
                    void Select() => typeof(MinimapSurface).GetMethod("SelectAt",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(map, [center]);
                    Select();
                    Check(map.SelectedTarget?.Key == "A", "Primeiro destino sobreposto");
                    Select();
                    Check(map.SelectedTarget?.Key == "B", "Alternar destinos");
                    map.FocusPosition(location);
                    Check(map.Zoom >= 4, "Foco do destino");
                    map.ClearSelection();
                    Check(map.SelectedTarget == null, "Limpar destino");
                    map.SetFrame(null, []);
                    map.ResetView();
                }
                else Capture($"{size.Width}-{index}");
                if (index == 1)
                {
                    var list = Elements<UI.ListBox>(page).Single(t => t.IsVisible);
                    var query = Elements<UI.TextBox>(page).Single(t => t.IsVisible && AutomationProperties.GetName(t) == "Buscar item por nome ou ID");
                    Check(list.Items.Count == 1384, "Inventário " + list.Items.Count);
                    var operations = new[] { Find(page, "Adicionar"), Find(page, "Remover"), Find(page, "Definir total") };
                    var amount = Field<UI.TextBox>("Quantidade da operação");
                    foreach (var selected in new[] { 2, 1, 0 })
                    {
                        Press(operations[selected]);
                        Check(operations.Single(x => Equals(x.Tag, "current")) == operations[selected], "Operação do inventário");
                        Check(AutomationProperties.GetName(amount) == (selected == 2 ? "Quantidade total desejada" :
                            "Quantidade da operação"), "Nome acessível da quantidade");
                    }
                    var filters = Elements<UI.ComboBox>(page).Where(t => t.IsVisible).ToArray();
                    Check(filters.Length == 3, "Filtros do catálogo");
                    foreach (var itemFilter in filters)
                    {
                        itemFilter.IsDropDownOpen = true;
                        await Task.Delay(60);
                        Check(itemFilter.IsDropDownOpen, "Abrir " + AutomationProperties.GetName(itemFilter));
                        itemFilter.SelectedIndex = 1;
                        itemFilter.IsDropDownOpen = false;
                        await Task.Delay(60);
                        Check(itemFilter.SelectedIndex == 1 && list.Items.Count < 1384, "Filtrar " + AutomationProperties.GetName(itemFilter));
                        itemFilter.SelectedIndex = 0;
                        Check(list.Items.Count == 1384, "Restaurar " + AutomationProperties.GetName(itemFilter));
                    }
                    Console.WriteLine("OK categoria, favoritos e raridade");
                    query.Text = "SFBow";
                    Check(list.Items.Count > 0 && list.Items.Count < 1384, "Busca por ID");
                    list.SelectedIndex = 0;
                    await Task.Delay(60);
                    Check(Elements<UI.TextBlock>(page).Any(x => x.IsVisible && x.Text == "ID  SFBow"), "Seleção do inventário");
                    if (size.Width == 1320)
                        Modal(() => Press(Find(page, "Meus kits")), "Kits", popup =>
                        {
                            Press(Find(popup, "Incluir / atualizar"));
                            var lines = Elements<UI.ListBox>(popup).Single();
                            Check(lines.Items.Count == 1, "Incluir no rascunho");
                            Capture("kits", popup);
                            lines.SelectedIndex = 0;
                            Press(Find(popup, "Retirar do kit"));
                            Check(lines.Items.Count == 0, "Retirar do rascunho");
                        });
                    query.Clear();
                }
                if (index == 3)
                {
                    foreach (var name in new[] { "Multiplicador de EXP", "Somente personagem", "Somente Pals da equipe" })
                        Check(!Field<UI.CheckBox>("EXP máxima: " + name).IsEnabled, "EXP desconectada");
                }
                if (index == 8)
                {
                    Check(Field<UI.TextBox>("Nome do perfil").MaxLength == 40, "Limite do nome do perfil");
                    Check(Elements<UI.ComboBox>(page).Count(t => t.IsVisible && t.IsEditable) == 3, "Ataques");
                    var slot = Elements<UI.ComboBox>(page).First(t => t.IsVisible && t.IsEditable);
                    var original = ((ChoiceState[])typeof(MainForm).GetField("_activeSkillSlots",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(form)!)[0];
                    slot.SelectedIndex = 1;
                    Check(slot.SelectedIndex == 1 && original.SelectedIndex == 1 && original.Text == slot.Text && slot.Text.Length > 0, "Ataque WPF para estado");
                    original.SelectedIndex = 2;
                    Check(slot.SelectedIndex == 2 && slot.Text == original.Text, "Ataque estado para WPF");
                    slot.SelectedIndex = -1;
                    slot.Text = "";
                    Check(original.SelectedIndex == -1 && original.Text == "", "Limpar seleção de ataque");
                    var more = Elements<UI.Button>(page).Single(b => b.IsVisible && AutomationProperties.GetName(b) == "Opções dos ataques");
                    await Click(more);
                    Check(more.ContextMenu.IsOpen && more.ContextMenu.Items.Count == 2, "Menu de ataques");
                    more.ContextMenu.IsOpen = false;
                }
                if (index == 9)
                {
                    Check(Equals(Field<UI.ComboBox>("Base de destino").Tag, "Palbox automática"), "Base sem seleção");
                    var picker = Field<UI.ComboBox>("Base de destino");
                    var rename = Find(page, "Renomear");
                    Check(!rename.IsEnabled, "Renomear sem base");
                    string[] data = ["bases", "base 0123456789abcdef0123456789abcdef -2091 840 新規生成拠点テンプレート名0(仮)"];
                    form.LoadBases(data, null);
                    foreach (string name in new[] { "Mineração", "" })
                    {
                        Modal(() => Press(rename), "Renomear base", popup =>
                        {
                            Elements<UI.TextBox>(popup).Single().Text = name;
                            Press(Find(popup, "Salvar"));
                        });
                        string expected = (name == "" ? "Base 1" : name) + "  ·  -2091, 840 m";
                        Check(picker.Text == expected, "Nome atualizado");
                        form.LoadBases(data, null);
                        Check(picker.Text == expected, "Nome após listar bases");
                    }
                    form.LoadBases(["bases"], null);
                }
                if (index != 0) continue;
                T Field<T>(string name) where T : W.FrameworkElement =>
                    Elements<T>(page).Single(x => x.IsVisible && AutomationProperties.GetName(x) == name);
                var filter = Field<UI.TextBox>("Buscar recurso");
                filter.Text = "noclip";
                Check(Elements<UI.TextBlock>(page).Any(t => t.Text == "NoClip" && t.IsVisible) &&
                    !Elements<UI.TextBlock>(page).Any(t => t.IsVisible && t.Text == "Personagem"), "Cartão NoClip isolado");
                Capture($"{size.Width}-noclip");
                Check(!Elements<UI.TextBlock>(page).Any(t => t.Text == "Gerador de Pals" && t.IsVisible), "Filtro NoClip");
                filter.Text = "folego";
                await Task.Delay(60);
                Check(Field<UI.CheckBox>("Stamina infinita").IsEnabled == false, "Estado offline");
                filter.Text = "zzzzzzz";
                Check(Elements<UI.TextBlock>(page).Any(t => t.Text == "Nenhum recurso encontrado" && t.IsVisible), "Filtro vazio");
                await Click(Field<UI.Button>("Limpar busca"));
                Check(filter.Text.Length == 0, "Limpar");
                var turbo = Field<UI.TextBox>("Turbo do NoClip (Shift)");
                turbo.Focus();
                turbo.Text = "4,25";
                filter.Focus();
                await Click(Field<UI.Button>("Aumentar Turbo do NoClip (Shift)"));
                Check(turbo.Text.Replace(',', '.') == "4.50", "Turbo " + turbo.Text);
                filter.Text = "Gerador";
                var search = Field<UI.TextBox>("Buscar Pal selvagem");
                var species = Field<UI.ComboBox>("Espécie selvagem");
                Check(species.Items.Count == 297, "Catálogo " + species.Items.Count);
                search.Text = "zzzzzzz";
                Check(species.Items.Count == 0, "Espécie retida");
                search.Text = "Lamball";
                Check(species.Items.Count > 0 && species.SelectedIndex >= 0, "Seleção do gerador");
                await Task.Delay(80);
                Capture($"{size.Width}-generator");
                Check(Elements<UI.TextBlock>(species).Any(t => t.Text.Contains("Lamball")), "Nome da espécie não renderizado");
                species.IsDropDownOpen = true;
                await Task.Delay(100);
                Check(species.IsDropDownOpen && species.ItemContainerGenerator.ContainerFromIndex(0) is UI.ComboBoxItem, "Popup");
                species.IsDropDownOpen = false;
                Modal(() => Press(Find(page, "Configurar")), "Configurar encontro", popup =>
                {
                    var fields = Elements<UI.ComboBox>(popup).ToDictionary(AutomationProperties.GetName);
                    Check(fields.Count == 15, "Campos de encontro: " + fields.Count);
                    fields["Quantidade"].SelectedIndex = 2;
                    fields["Tipo de encontro"].SelectedIndex = 2;
                    Check(!fields["Quantidade"].IsEnabled && fields["Quantidade"].SelectedIndex == 0, "Alpha");
                    Press(Find(popup, "Todos em 100"));
                    Check(fields["HP"].SelectedIndex == 1 && fields["Defesa"].SelectedIndex == 1, "IVs");
                    popup.Height = Math.Min(popup.Height, size.Height);
                    Capture($"{size.Width}-encontro", popup);
                    Press(Find(popup, "Restaurar padrão"));
                    Check(fields["Quantidade"].IsEnabled && fields["HP"].SelectedIndex == 0, "Restaurar padrão");
                    Press(Find(popup, size.Width == 1320 ? "Aplicar perfil" : "Cancelar"));
                    Check(!popup.IsVisible, "Fechar editor");
                });
                if (size.Width == 1320)
                    Modal(() => Press(Find(page, "Biblioteca")), "Biblioteca", popup =>
                    {
                        var source = Elements<UI.ComboBox>(popup).First();
                        source.SelectedIndex = 1;
                        source.SelectedIndex = 0;
                        Capture("biblioteca", popup);
                    });
                await Click(Field<UI.Button>("Limpar filtros de Pals"));
                Check(species.Items.Count == 297 && search.Text.Length == 0, "Restaurar catálogo");
                filter.Text = "";
            }
            Console.WriteLine($"OK {size} DPI {VisualTreeHelper.GetDpi(window).PixelsPerInchX}, 12 abas, filtro, gerador, seleção e turbo");
        }
        var modules = Elements<UI.Button>(window).Except(Elements<UI.Button>(page))
            .Single(button => button.IsVisible && Equals(button.Content, "Módulos"));
        Modal(() => Press(modules), "Gerenciador", popup =>
        {
            Check(Elements<UI.TextBlock>(popup).Any(t => t.Text.Contains("TrainerNoClip")), "Módulo NoClip");
            Capture("modulos", popup);
            Press(Find(popup, "Fechar"));
            Check(!popup.IsVisible, "Fechar gerenciador");
        });
        W.MessageBoxResult answer = W.MessageBoxResult.Yes;
        Modal(() => answer = AmberDialogs.Show(form, "Confirmação de teste", "Teste", W.MessageBoxButton.YesNo,
            W.MessageBoxImage.Question, W.MessageBoxResult.No), "Teste", popup => Press(Find(popup, "Não")));
        Check(answer == W.MessageBoxResult.No, "Recusa");
        void Travel(string method) => typeof(MainForm).GetMethod(method, System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)!.Invoke(form, null);
        Travel("BeginTravelOperation");
        Check(!timers["_timer"].Enabled, "Pausa do timer durante viagem");
        Travel("EndTravelOperation");
        Check(timers["_timer"].Enabled, "Retomada do timer após viagem");
        Travel("BeginTravelOperation");
        window.Close();
        Check(window.IsVisible && !form.IsDisposed, "Fechamento durante viagem");
        Travel("EndTravelOperation");
        Check(form.IsDisposed, "Sessão não descartada");
        await TestUpdateClose();
        Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a =>
            a.GetName().Name is "System.Windows.Forms" or "System.Windows.Forms.Primitives" or "WindowsFormsIntegration"),
            "WinForms carregado durante a navegação");
        foreach (var timer in timers.Values)
        {
            timer.Start();
            Check(!timer.Enabled, "Timer reiniciado após descarte");
        }
        Console.WriteLine("OK fechamento adiado, descarte e cancelamento");
    }
}
