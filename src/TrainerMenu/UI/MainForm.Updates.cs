using System.Diagnostics;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private Control _updatesPage = null!, _securityPage = null!;
    private PremiumButton _updatesNavigation = null!, _securityNavigation = null!;
    private readonly GitHubUpdates _updates = new();
    private static readonly Version Installed = Version.Parse(typeof(MainForm).Assembly.GetName().Version!.ToString(3));
    private static string ReleaseSettings => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "release-check.txt");
    private readonly Label _releaseStatus = InfoLabel("Consulte o GitHub para ver a versão estável mais recente.", TextMuted);
    private readonly Label _latest = InfoLabel("Ainda não consultada", TextMain, 12, true);
    private readonly TextBox _releaseNotes = ReadPanel("As notas da release aparecerão aqui após a consulta.", "Notas da versão");
    private readonly CheckBox _onStart = new() { Dock = DockStyle.Fill, Text = "Consultar o GitHub ao abrir o PalTrainer · sem download automático" };
    private readonly PremiumButton _check = CenterButton("Verificar agora", true);
    private readonly PremiumButton _download = CenterButton("Baixar ZIP", true);
    private readonly PremiumButton _restart = CenterButton("Atualizar e reiniciar", true);
    internal RestartUpdate? PendingUpdate { get; private set; }
    private readonly PremiumButton _prepare = CenterButton("Preparar versão");
    private readonly PremiumButton _later = CenterButton("Adiar 24 h");
    private readonly PremiumButton _cancelFetch = CenterButton("Cancelar");
    private readonly PremiumButton _folder = CenterButton("Abrir pasta");
    private CancellationTokenSource? _updateOperation;
    private ReleaseInfo? _release;
    private string? _zipPath, _preparedFolder;
    private readonly Label _signature = InfoLabel("Selecione um arquivo.", TextMuted);
    private readonly TextBox _fileHash = ReadPanel("", "SHA-256 do arquivo selecionado");
    private readonly PremiumButton _copyHash = CenterButton("Copiar SHA-256");
    private readonly PremiumButton _virusTotal = CenterButton("Consultar VirusTotal");
    private FileTrust? _trustResult;
    private string _component = "PalTrainer.exe";
    private int _inspection;
    private Label _releaseShortcut = null!;
    private bool _closeAfterUpdate;

    private void SignalRelease(ReleaseInfo? release)
    {
        _updatesNavigation.Text = release == null ? "Atualizações" : "Atualizações  •";
        _releaseShortcut.Text = release == null ? $"v{Installed}  ·  Atualizações" : $"Atualizar para v{release.Version}";
        _releaseShortcut.ForeColor = release == null ? TextMuted : Accent;
    }

    private static Label InfoLabel(string text, Color color, float size = 9, bool bold = false)
    {
        var label = MakeLabel(text, size, bold ? FontStyle.Bold : FontStyle.Regular, color);
        label.Dock = DockStyle.Fill;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.UseMnemonic = false;
        return label;
    }

    private static PremiumButton CenterButton(string text, bool primary = false)
    {
        var button = new PremiumButton { Dock = DockStyle.Fill, Text = text, AccessibleName = text, Margin = new Padding(3) };
        if (primary) StylePrimaryButton(button); else StyleSecondaryButton(button);
        return button;
    }

    private static TextBox ReadPanel(string text, string name) => new()
    {
        Text = text, AccessibleName = name, Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
        BackColor = Card, ForeColor = TextMain, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 10F), Margin = new Padding(8, 5, 8, 5)
    };

    private static TableLayoutPanel UpdateGrid(params int[] heights)
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = heights.Length, Margin = Padding.Empty };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int h in heights) grid.RowStyles.Add(h == 0
            ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, h));
        return grid;
    }

    private static TableLayoutPanel UpdateRow(params Control[] items)
    {
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = items.Length, Margin = Padding.Empty };
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i = 0; i < items.Length; i++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / items.Length));
            grid.Controls.Add(items[i], i, 0);
        }
        return grid;
    }

    private static RoundedPanel UpdateCard(Control child)
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 12,
            Padding = new Padding(13, 9, 13, 9), Margin = new Padding(0, 2, 0, 6) };
        child.BackColor = Card;
        card.Controls.Add(child);
        return card;
    }

    private static Control UpdateSurface(TableLayoutPanel layout, int minimum)
    {
        var page = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        layout.MinimumSize = new Size(0, minimum);
        page.Controls.Add(layout);
        return page;
    }

    private Control BuildUpdatesPage()
    {
        var grid = UpdateGrid(86, 104, 0, 42, 46, 46);
        grid.Controls.Add(PageHeading("APLICATIVO", "Central de atualizações",
            "Canal estável · Fssantos1999/TrainerMenu-Palworld · Você decide quando atualizar."), 0, 0);
        var summary = UpdateGrid(24, 0);
        summary.Controls.Add(UpdateRow(InfoLabel("INSTALADA", Accent, 8, true), InfoLabel("GITHUB", Accent, 8, true),
            InfoLabel("CONSULTA", Accent, 8, true)), 0, 0);
        summary.Controls.Add(UpdateRow(InfoLabel("v" + Installed, TextMain, 13, true), _latest, _check), 0, 1);
        grid.Controls.Add(UpdateCard(summary), 0, 1);
        var notes = UpdateGrid(28, 0);
        notes.Controls.Add(InfoLabel("Notas da versão", Accent, 10, true), 0, 0);
        notes.Controls.Add(_releaseNotes, 0, 1);
        grid.Controls.Add(UpdateCard(notes), 0, 2);
        var options = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 2, Margin = Padding.Empty };
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 188));
        options.Controls.Add(_onStart, 0, 0);
        options.Controls.Add(_restart, 1, 0);
        grid.Controls.Add(options, 0, 3);
        _restart.Click += async (_, _) => await UpdateAndRestart();
        grid.Controls.Add(_releaseStatus, 0, 4);
        var github = CenterButton("GitHub");
        github.Click += (_, _) => OpenExternal(_release?.Page ?? GitHubUpdates.Repository + "/releases");
        grid.Controls.Add(UpdateRow(github, _later, _cancelFetch, _folder, _prepare, _download), 0, 5);
        _check.Click += async (_, _) => await QueryRelease();
        _onStart.Click += (_, _) => ChangeReleasePreference();
        _later.Click += (_, _) =>
        {
            if (!SaveReleasePreference(DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds())) return;
            SignalRelease(null);
            UpdateNotice("Consulta automática adiada por 24 horas. A verificação manual continua disponível.");
        };
        _cancelFetch.Click += (_, _) => _updateOperation?.Cancel();
        _download.Click += async (_, _) => await SaveRelease();
        _prepare.Click += async (_, _) => await PrepareRelease();
        _folder.Click += (_, _) =>
        {
            var directory = _preparedFolder ?? Path.GetDirectoryName(_zipPath);
            if (Directory.Exists(directory)) OpenExternal(directory);
            else UpdateNotice("Pasta não encontrada.", true);
        };
        UpdateActions();
        return UpdateSurface(grid, 462);
    }

    internal async void CheckReleasePreference()
    {
        try
        {
            if (!File.Exists(ReleaseSettings)) return;
            var settings = File.ReadAllLines(ReleaseSettings);
            if (settings is not ["enabled", var value] || !long.TryParse(value, out long until)) return;
            _onStart.Checked = true;
            UpdateActions();
            if (until <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) await QueryRelease();
            else UpdateNotice("Consulta adiada. Você pode verificar manualmente.");
        }
        catch (Exception e) { if (!IsDisposed) UpdateNotice(e.Message, true); }
    }

    private void ChangeReleasePreference()
    {
        if (!SaveReleasePreference(0)) _onStart.Checked = !_onStart.Checked;
        else UpdateNotice(_onStart.Checked ? "Consulta ativada na próxima abertura." : "Consulta automática desligada.");
        UpdateActions();
    }

    private bool SaveReleasePreference(long until)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReleaseSettings)!);
            if (_onStart.Checked) File.WriteAllLines(ReleaseSettings, ["enabled", until.ToString()]);
            else File.Delete(ReleaseSettings);
            return true;
        }
        catch (Exception e) { UpdateNotice(e.Message, true); return false; }
    }

    private void UpdateNotice(string message, bool error = false)
    {
        _releaseStatus.Text = message;
        _releaseStatus.ForeColor = error ? Warning : TextMuted;
    }

    private void UpdateActions()
    {
        bool busy = _updateOperation != null;
        _check.Enabled = _onStart.Enabled = !busy;
        _cancelFetch.Enabled = busy;
        _later.Enabled = !busy && _onStart.Checked;
        _download.Enabled = !busy && _release != null && _release.Version > Installed;
        _restart.Enabled = _download.Enabled;
        _prepare.Enabled = !busy && _zipPath != null && _preparedFolder == null;
        _folder.Enabled = !busy && _zipPath != null;
    }

    private async Task RunUpdate(string message, Func<CancellationToken, Task> action)
    {
        if (_updateOperation != null) return;
        using var operation = new CancellationTokenSource();
        _updateOperation = operation;
        FormClosing += CancelBeforeClosing;
        UpdateActions();
        UpdateNotice(message);
        try { await action(operation.Token); }
        catch (OperationCanceledException)
        {
            if (!IsDisposed) UpdateNotice(operation.IsCancellationRequested ? "Operação cancelada." : "O tempo de espera terminou.", true);
        }
        catch (Exception e)
        {
            if (!IsDisposed) UpdateNotice("Operação interrompida. " + e.Message, true);
        }
        finally
        {
            _updateOperation = null;
            FormClosing -= CancelBeforeClosing;
            if (!IsDisposed) UpdateActions();
            if (_closeAfterUpdate && !IsDisposed) ScheduleClose();
        }
    }

    private void CancelBeforeClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.Cancel || e.CloseReason != CloseReason.UserClosing || _updateOperation == null) return;
        e.Cancel = _closeAfterUpdate = true;
        _updateOperation.Cancel();
    }

    private Task QueryRelease() => RunUpdate("Consultando a release estável no GitHub…", async token =>
    {
        var previous = _release;
        _release = null;
        _latest.Text = "Consultando…";
        SignalRelease(null);
        _releaseNotes.Text = "";
        try
        {
            var info = await _updates.Check(token);
            if (IsDisposed) return;
            if (previous?.Digest != info.Digest || previous.Version != info.Version || !File.Exists(_zipPath))
                _zipPath = _preparedFolder = null;
            _release = info;
            bool newer = info.Version > Installed;
            _latest.Text = "v" + info.Version;
            _latest.ForeColor = newer ? Accent : TextMain;
            string notes = string.Join(Environment.NewLine, info.Notes.Split(Environment.NewLine).Select(line =>
                line.StartsWith("- ") ? "• " + line[2..] : line.TrimStart('#').TrimStart())).Replace("**", "").Replace("`", "");
            string origin = _updates.UsingPage
                ? $"Página do GitHub · API limitada até {_updates.RetryAt.LocalDateTime:HH:mm:ss}"
                : $"{info.Size / 1048576d:N1} MB";
            _releaseNotes.Text = $"{info.FileName}   ·   {origin}\r\n" +
                $"SHA-256 publicado\r\n{info.Digest}\r\n\r\n{notes}";
            if (newer) SignalRelease(info);
            UpdateNotice(newer ? "Atualize nesta pasta com backup ou baixe o ZIP para preparar uma instalação separada." :
                info.Version == Installed ? "A versão instalada tem o mesmo número da release estável. A consulta não compara os binários." :
                "Sua versão é mais recente que a release estável.");
        }
        finally
        {
            if (!IsDisposed && _release == null)
            {
                _latest.Text = "Indisponível";
                _zipPath = _preparedFolder = null;
            }
        }
    });

    private bool CanRestart()
    {
        if (_clockHeld || _session.NoClipActive || _session.NoClipPending)
            UpdateNotice("Retome o ciclo do tempo e desligue o NoClip em segurança antes de atualizar.", true);
        else if (_travelBusy || _moduleWrite || _loadingBox || _changingTime || _generatingWildPal || _session.WildSpawnBusy)
            UpdateNotice("Aguarde a operação atual terminar antes de atualizar.", true);
        else return true;
        return false;
    }

    private async Task UpdateAndRestart()
    {
        if (_release is not { } release || release.Version <= Installed || _updateOperation != null || !CanRestart()) return;
        if (MessageBox.Show(this,
            $"Atualizar de {Installed} para {release.Version} nesta pasta?\n\n" +
            "O PalTrainer verificará o SHA-256, criará o backup, encerrará a sessão e executará a nova versão. " +
            "O pacote pode não ter assinatura digital. O jogo permanecerá aberto.\n\n" +
            $"Origem: {release.Page}\nBackup: PalTrainer-backups",
            "Atualizar e reiniciar", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await RunUpdate("Verificando o pacote e preparando o backup…", async token =>
        {
            var job = new RestartUpdate();
            try
            {
                var operation = _updateOperation;
                var progress = new Progress<int>(percent =>
                {
                    if (!IsDisposed && operation == _updateOperation)
                        UpdateNotice(percent == 100 ? "Conferindo arquivos e criando backup…" : $"Baixando {release.FileName} · {percent}%");
                });
                await Task.Run(() => job.Prepare(_updates, release, _zipPath, progress, token), token);
                token.ThrowIfCancellationRequested();
                if (IsDisposed || !CanRestart()) return;
                PendingUpdate = job;
                Enabled = false;
            }
            finally { if (PendingUpdate != job) job.Dispose(); }
        });
        if (PendingUpdate != null && !IsDisposed)
        {
            Close();
            if (!IsDisposed)
            {
                PendingUpdate.Dispose();
                PendingUpdate = null;
                Enabled = true;
                UpdateNotice("O fechamento foi cancelado. A versão atual foi mantida.", true);
            }
        }
    }

    private async Task SaveRelease()
    {
        if (_release is not { } release || release.Version <= Installed) return;
        var folder = SelectFolder(this, $"Escolha onde salvar {release.FileName}. O download não executa o arquivo.", true);
        if (folder == null) return;
        await RunUpdate("Verificando SHA256SUMS.txt…", async token =>
        {
            var operation = _updateOperation;
            var progress = new Progress<int>(percent =>
            {
                if (!IsDisposed && operation == _updateOperation) UpdateNotice($"Baixando {release.FileName} · {percent}%");
            });
            var path = await Task.Run(() => _updates.Download(release, folder, progress, token), token);
            if (IsDisposed) return;
            _zipPath = path;
            _preparedFolder = null;
            UpdateNotice("SHA-256 conferido com o GitHub e SHA256SUMS.txt. Preparar versão extrai o ZIP em uma pasta nova.");
        });
    }

    private async Task PrepareRelease()
    {
        if (_release is not { } release || _zipPath is not { } path || release.Version <= Installed) return;
        if (MessageBox.Show(this, $"Extrair a versão {release.Version} ao lado do ZIP?\n\nA pasta atual será preservada. Nada será executado automaticamente.",
            "Preparar atualização", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await RunUpdate("Conferindo novamente o ZIP e preparando uma pasta separada…", async token =>
        {
            var directory = await Task.Run(() => GitHubUpdates.Prepare(release, path, token), token);
            if (IsDisposed) return;
            _preparedFolder = directory;
            var trust = await Task.Run(() => FileTrust.Inspect(Path.Combine(directory, "PalTrainer.exe")));
            if (!IsDisposed) UpdateNotice($"{trust.Signature}. Abra a pasta, feche esta versão e inicie o novo PalTrainer.exe.");
        });
    }

    private void OpenExternal(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Não foi possível abrir"); }
    }
}
