namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    partial void CaptureSecurity(Button[] files, Button refresh, Button source, Button workflow);
    private Control BuildSecurityPage()
    {
        var grid = UpdateGrid(86, 192, 0, 46);
        grid.Controls.Add(PageHeading("APLICATIVO", "Segurança e transparência",
            "Confira os arquivos locais e entenda quais dados o PalTrainer acessa."), 0, 0);
        var files = UpdateGrid(42, 32, 0, 40);
        var exe = CenterButton("PalTrainer.exe");
        var dll = CenterButton("PalTrainer.dll");
        var exp = CenterButton("Módulo de EXP");
        var buttons = new[] { exe, dll, exp };
        void SelectFile(PremiumButton button, string name)
        {
            foreach (var item in buttons)
            {
                item.BackColor = item == button ? AccentSoft : Card;
                item.ForeColor = item == button ? Accent : TextMain;
            }
            _component = name;
            InspectComponent();
        }
        exe.BackColor = AccentSoft;
        exe.ForeColor = Accent;
        exe.Click += (_, _) => SelectFile(exe, "PalTrainer.exe");
        dll.Click += (_, _) => SelectFile(dll, "PalTrainer.dll");
        exp.Click += (_, _) => SelectFile(exp, "TrainerExpBridge_1_4_11.dll");
        files.Controls.Add(UpdateRow(buttons), 0, 0);
        files.Controls.Add(_signature, 0, 1);
        _fileHash.Font = new Font("Consolas", 9.5F);
        _fileHash.ScrollBars = ScrollBars.None;
        files.Controls.Add(_fileHash, 0, 2);
        _copyHash.Enabled = _virusTotal.Enabled = false;
        _copyHash.Click += (_, _) =>
        {
            if (_trustResult == null) return;
            try { Clipboard.SetText(_trustResult.Hash); }
            catch (Exception e) { MessageBox.Show(this, e.Message, "Área de transferência"); }
        };
        _virusTotal.Click += (_, _) =>
        {
            if (_trustResult is not { } result) return;
            if (MessageBox.Show(this, "Abrir o VirusTotal no navegador com o SHA-256 deste arquivo? O arquivo não será enviado.",
                "Consulta externa", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                OpenExternal("https://www.virustotal.com/gui/file/" + result.Hash);
        };
        var refresh = CenterButton("Verificar de novo");
        refresh.Click += (_, _) => InspectComponent();
        files.Controls.Add(UpdateRow(refresh, _copyHash, _virusTotal), 0, 3);
        grid.Controls.Add(UpdateCard(files), 0, 1);

        var details = UpdateGrid(26, 0);
        details.Controls.Add(InfoLabel("Origem, permissões e privacidade", Accent, 10, true), 0, 0);
        details.Controls.Add(ReadPanel("""
            O SHA-256 identifica o arquivo selecionado. O hash publicado na release é do ZIP inteiro. Um hash coincidente ou uma assinatura válida não garante ausência de malware.

            ORIGEM
            Fssantos1999/TrainerMenu-Palworld no GitHub. A central confere o ZIP com o hash publicado pelo GitHub e o SHA256SUMS.txt da mesma release. Se a API atingir o limite, os hashes vêm da lista de anexos da release. As referências têm a mesma origem. O Windows consulta a assinatura Authenticode localmente, sem checagem online de revogação.

            ACESSO AO JOGO
            Ao conectar, o trainer lê e altera a memória do Palworld em mundo solo. O multiplicador de EXP usa uma DLL nativa. Os atalhos da Palbox consultam o estado das teclas configuradas. Essas operações podem gerar alertas do antivírus. Mantenha a proteção ativa e investigue qualquer detecção antes de executar.

            DADOS E REDE
            Preferências, kits e perfis ficam em %LOCALAPPDATA%\TrainerMenu. A central consulta a API pública do GitHub e baixa arquivos pelo GitHub e sua CDN. Não envia saves, inventário ou dados do personagem. A consulta opcional ao VirusTotal abre o navegador com o hash do arquivo.

            MÓDULOS E RECUPERAÇÃO
            O gerenciador usa scripts incorporados e o UE4SS 4.0.0 de Okaetsu/RE-UE4SS. Pode gravar na pasta Win64 e criar backups em .PalTrainer-backups. A atualização automática dos módulos é separada. Atualizar e reiniciar exige confirmação, grava um backup em PalTrainer-backups e substitui o aplicativo na pasta atual. Preparar versão extrai o ZIP separadamente, sem executar.
            """.ReplaceLineEndings(), "Como o PalTrainer funciona"), 0, 1);
        grid.Controls.Add(UpdateCard(details), 0, 2);
        var source = CenterButton("Código-fonte");
        source.Click += (_, _) => OpenExternal(_release?.Source ?? GitHubUpdates.Repository);
        var workflow = CenterButton("GitHub Actions");
        workflow.Click += (_, _) => OpenExternal(GitHubUpdates.Repository + "/actions/workflows/windows.yml");
        var modules = CenterButton("Módulos");
        modules.Click += (_, _) => ShowModules();
        var updates = CenterButton("Atualizações");
        updates.Click += (_, _) => ShowPage(10);
        grid.Controls.Add(UpdateRow(source, workflow, modules, updates), 0, 3);
        CaptureSecurity(buttons, refresh, source, workflow);
        return UpdateSurface(grid, 462);
    }

    private async void InspectComponent()
    {
        int request = ++_inspection;
        string name = _component;
        _trustResult = null;
        _copyHash.Enabled = _virusTotal.Enabled = false;
        _signature.Text = "Verificando " + name + "…";
        _fileHash.Clear();
        try
        {
            var result = await Task.Run(() => FileTrust.Inspect(Path.Combine(AppContext.BaseDirectory, name)));
            if (IsDisposed || request != _inspection) return;
            _trustResult = result;
            _signature.Text = result.Name + "  ·  " + result.Signature;
            _fileHash.Text = "SHA-256  " + result.Hash;
            _copyHash.Enabled = _virusTotal.Enabled = true;
        }
        catch (Exception e)
        {
            if (!IsDisposed && request == _inspection)
                _signature.Text = e is FileNotFoundException ? name + " não encontrado nesta pasta." : e.Message;
        }
    }
}
