using System.Diagnostics;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly GitHubUpdates _updates = new();
    private static readonly Version Installed = Version.Parse(typeof(MainForm).Assembly.GetName().Version!.ToString(3));
    private static string ReleaseSettings => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "release-check.txt");
    private readonly TextState _releaseStatus = InfoLabel("Consulte o GitHub para ver a versão estável mais recente.", TextMuted);
    private readonly TextState _latest = InfoLabel("Ainda não consultada", TextMain);
    private readonly InputState _releaseNotes = ReadPanel("As notas da release aparecerão aqui após a consulta.", "Notas da versão");
    private readonly ToggleState _onStart = new() { Text = "Consultar o GitHub ao abrir o PalTrainer · sem download automático" };
    private readonly CommandState _check = CenterButton("Verificar agora");
    private readonly CommandState _download = CenterButton("Baixar ZIP");
    private readonly CommandState _restart = CenterButton("Atualizar e reiniciar");
    internal RestartUpdate? PendingUpdate { get; private set; }
    private readonly CommandState _prepare = CenterButton("Preparar versão");
    private readonly CommandState _later = CenterButton("Adiar 24 h");
    private readonly CommandState _cancelFetch = CenterButton("Cancelar");
    private readonly CommandState _folder = CenterButton("Abrir pasta");
    private CancellationTokenSource? _updateOperation;
    private ReleaseInfo? _release;
    private string? _zipPath, _preparedFolder;
    private readonly TextState _signature = InfoLabel("Selecione um arquivo.", TextMuted);
    private readonly InputState _fileHash = ReadPanel("", "SHA-256 do arquivo selecionado");
    private readonly CommandState _copyHash = CenterButton("Copiar SHA-256");
    private readonly CommandState _virusTotal = CenterButton("Consultar VirusTotal");
    private FileTrust? _trustResult;
    private string _component = "PalTrainer.exe";
    private int _inspection;
    private TextState _releaseShortcut = null!;
    private bool _closeAfterUpdate;

    private void SignalRelease(ReleaseInfo? release)
    {
        _updatesNavigation.Text = release == null ? "Atualizações" : "Atualizações  •";
        _releaseShortcut.Text = release == null ? $"v{Installed}  ·  Atualizações" : $"Atualizar para v{release.Version}";
        _releaseShortcut.ForeColor = release == null ? TextMuted : Accent;
    }
    private static CommandState CenterButton(string text) => new() { Text = text, AccessibleName = text };
    private static TextState InfoLabel(string text, Color color) => new() { Text = text, ForeColor = color };
    private static InputState ReadPanel(string text, string name) => new() { Text = text, AccessibleName = name, ReadOnly = true };

    private void InitializeUpdates()
    {
        var version = new TextState { Text = $"v{Installed}  ·  Atualizações", ForeColor = TextMuted };
        _releaseShortcut = version;
        version.AccessibleName = "Abrir central de atualizações";
        _restart.Click += async (_, _) => await UpdateAndRestart();
        _check.Click += async (_, _) => await QueryRelease();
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
            if (!IsDisposed) UpdateActions();
            if (_closeAfterUpdate && !IsDisposed) ScheduleClose();
        }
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
            "Atualizar e reiniciar", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question,
            System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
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
                Shell.IsEnabled = false;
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
                Shell.IsEnabled = true;
                UpdateNotice("O fechamento foi cancelado. A versão atual foi mantida.", true);
            }
        }
    }

    private async Task SaveRelease()
    {
        if (_release is not { } release || release.Version <= Installed) return;
        var folder = SelectFolder($"Escolha onde salvar {release.FileName}. O download não executa o arquivo.");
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
            "Preparar atualização", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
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
