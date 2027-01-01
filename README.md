# PalTrainer — Dark Amber

**Versão 1.7.1 · Windows x64 · Palworld Steam 27405241 · Mundo solo**

[Baixar PalTrainer 1.7.1 para Windows x64](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/download/v1.7.1/PalTrainer-1.7.1.zip) · [SHA-256](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/download/v1.7.1/SHA256SUMS.txt) · [Notas da versão](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.7.1) · [Compatibilidade](COMPATIBILIDADE.md) · [Histórico](CHANGELOG.md)

O PalTrainer é um aplicativo C# com interface WPF e tema Dark Amber para gerenciar o personagem, a equipe e o mundo solo.

**Atualização da 1.6.0** — Substitua também a pasta `TrainerWildPal` pela versão do ZIP. O módulo v8 lê as regras de perfil em `advanced.tsv`. A versão anterior do módulo não processa esses pedidos.

![Visão geral do PalTrainer com o tema Dark Amber](docs/dark-amber.png)

## Instalação e atualização

Baixe `PalTrainer-1.7.1.zip` e `SHA256SUMS.txt` na [página da versão](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.7.1). Na pasta de download, execute o comando abaixo no PowerShell e compare o resultado com o hash publicado antes de extrair o pacote.

```powershell
(Get-FileHash .\PalTrainer-1.7.1.zip -Algorithm SHA256).Hash
```

1. Instale o **.NET Desktop Runtime 10 x64** e extraia o ZIP em uma pasta nova. Mantenha `PalTrainer.exe`, `PalTrainer.dll`, os arquivos JSON, `TrainerExpBridge_1_4_11.dll` e `Assets` juntos.
2. Feche o Palworld e abra **Módulos** ao lado de **Conectar ao jogo**. Confira a instalação Steam detectada ou use **Escolher pasta** apontando para `Palworld` ou `Pal/Binaries/Win64`. Clique em **Instalar e atualizar**.
3. Confira se cada módulo contém `enabled.txt` e `Scripts/main.lua`. O arquivo `enabled.txt` vazio é intencional.
4. Carregue um mundo solo, abra `PalTrainer.exe` e clique em **Conectar ao jogo**. Retome o ciclo do relógio e desconecte antes de trocar de mundo.

| Componente | Uso |
| --- | --- |
| TrainerSkillSync | Sincronização dos ataques do Pal invocado |
| TrainerWorldTime | Consulta do relógio, mudança de horário e pausa do ciclo |
| TrainerNoClip | Voo sem colisão e turbo ajustável |
| TrainerWildPal v8 | Geração de Pals no mundo solo. Mantenha `species.txt` e `advanced.tsv` na raiz do módulo. |
| TrainerPalbox v1 | Consulta da Palbox, abertura do menu original e viagem à base. |
| TrainerExpBridge_1_4_11.dll | Multiplicadores de EXP. A DLL fica ao lado do executável |

### Central de atualizações

Em **Aplicativo → Atualizações**, clique em **Verificar agora** para consultar a [release estável](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/latest). A consulta ao iniciar é opcional, começa desligada e pode ser adiada por 24 horas. O botão de consulta manual continua disponível. A comparação usa o número da versão, por isso uma prévia local e um ZIP publicado com o mesmo número podem ter conteúdo diferente.

Consultas repetidas reaproveitam o resultado por até dois minutos. Se o GitHub informar [limite de requisições](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api), a central guarda o horário de liberação em `%LOCALAPPDATA%/TrainerMenu/github-retry.txt` e consulta a página pública da última release. A tela indica a origem e o horário local. Após o prazo, a próxima consulta volta à API. Um 403 sem indicação de limite continua sendo tratado como recusa de acesso.

#### Atualizar na mesma pasta

Quando houver uma versão estável superior, clique em **Atualizar e reiniciar** e confirme. O PalTrainer usa o ZIP baixado na consulta atual ou o baixa para uma pasta de trabalho. O aplicativo confere o SHA-256, valida o conteúdo e a versão da DLL e prepara o backup enquanto a janela ainda está aberta. O Windows pode pedir autorização para executar o arquivo baixado.

Mantenha uma única instância aberta nessa pasta. Desative o NoClip perto do chão, retome o ciclo do tempo e aguarde operações pendentes. O encerramento normal desconecta a sessão. O jogo permanece aberto. Após a troca, o mesmo caminho de `PalTrainer.exe` volta a funcionar com os atalhos existentes. Preferências, favoritos, kits e perfis permanecem em `%LOCALAPPDATA%/TrainerMenu`.

O backup dos arquivos gerenciados fica em `PalTrainer-backups/<identificador>` dentro da instalação. Uma falha durante a troca ou na inicialização da nova interface aciona a restauração automática e a tentativa de reabrir a versão anterior. Se o Windows bloquear a restauração, confira `update-error.txt` no backup. Se houver perda de energia ou encerramento forçado do atualizador, a recuperação pode exigir copiar os arquivos do backup com o trainer fechado. O aplicativo não monitora falhas posteriores à confirmação da nova janela.

#### Preparar uma pasta separada

1. Se houver versão mais nova, leia as notas e escolha **Baixar ZIP**. Selecione uma pasta local em NTFS. Nos dois fluxos, o gerenciador confere os hashes informados pela API ou pela lista de anexos do GitHub, o arquivo `SHA256SUMS.txt` e o conteúdo baixado. Se faltar um hash, o download pelo aplicativo fica bloqueado. O pacote recebe a marca de origem da internet do Windows.
2. Clique em **Preparar versão** e confirme a extração. A central verifica o ZIP novamente e cria uma pasta separada ao lado dele. Não substitui a instalação anterior nem inicia o executável.
3. Use **Abrir pasta**, feche a versão anterior e abra o novo `PalTrainer.exe` quando quiser. Para voltar, feche o aplicativo e abra o executável da pasta anterior. As duas versões compartilham as preferências locais. A atualização dos módulos é independente.

Caso o GitHub esteja indisponível, falte um anexo ou ocorra divergência, a versão aberta continua funcionando. Confira a release e a origem antes de prosseguir. A preferência de consulta fica em `%LOCALAPPDATA%/TrainerMenu/release-check.txt`.

### Segurança e transparência

Em **Aplicativo → Segurança**, selecione o executável, a DLL do aplicativo ou o módulo de EXP para calcular o SHA-256 do arquivo local e consultar a assinatura Authenticode pelo Windows. A consulta usa o cache local, sem verificação online de revogação. O botão **Consultar VirusTotal** pede confirmação antes de abrir o navegador com o hash. Nenhum binário é enviado pela central.

O SHA-256 de cada arquivo é diferente do hash do ZIP. O manifesto e o digest vêm do mesmo repositório e não são provas independentes de autoria. Nem a assinatura nem a conferência de integridade garantem ausência de malware. Mantenha a proteção do sistema ativa.

### Gerenciador de módulos

A opção automática começa desligada. Quando ativada, o PalTrainer usa a pasta salva em `%LOCALAPPDATA%/TrainerMenu/modules-path.txt` a cada inicialização com o jogo fechado. Se o jogo estava aberto, feche-o e use **Verificar** e **Instalar e atualizar**. Aguarde a conclusão antes de iniciar o Palworld. A indicação de carregamento vem do último log disponível e pode ser anterior à instalação.

O gerenciador usa os cinco módulos incorporados nesta versão do trainer e o [UE4SS para Palworld 4.0.0](https://github.com/Okaetsu/RE-UE4SS/releases/tag/palworld-4.0.0). Ele procura `UE4SS-Palworld.zip` em Win64, ao lado do trainer e em Downloads. Se necessário, baixa o pacote dessa release e confere o SHA-256 antes de aplicar. Versões futuras exigem um PalTrainer com o novo pacote aprovado. A DLL de EXP continua independente.

O gerenciador atualiza versões anteriores reconhecidas e repõe arquivos ausentes. Preserva módulos desativados, scripts personalizados, configurações existentes e mods de terceiros. Uma DLL de carregamento desconhecida bloqueia a operação. Backups de arquivos substituídos ficam em `Win64/.PalTrainer-backups`. Se houver falha durante a gravação, o gerenciador tenta restaurar os arquivos alterados e informa qualquer falha na restauração.

A atualização preserva os dados em `%LOCALAPPDATA%/TrainerMenu`. O trainer verifica o executável do jogo antes de habilitar as operações. Outras builds e servidores multiplayer não são suportados.

## Gerador de Pals (experimental)

![Gerador de Pals com busca, filtros, favoritos e biblioteca](docs/gerador-pals.png)

Em **Visão geral → Gerador de Pals**, procure uma espécie pelo nome, elemento, ID interno ou número da Paldeck. A busca `#005B`, por exemplo, seleciona Fuack Ignis. O catálogo oferece 288 espécies numeradas e 9 criaturas de evento. As criaturas de evento aceitam apenas a geração simples.

1. Com o NoClip desligado, fique a pé em terreno aberto. A seleção inicial é Lamball, nível 10.
2. Para uma espécie numerada, abra **Configurar**. Escolha sexo, estrelas, IVs, passivas e ataques. Deixe os valores em **Natural** ou as listas vazias para manter a escolha do jogo.
3. Clique em **Aplicar perfil** para usar a configuração. Se quiser reutilizá-la, preencha o nome do modelo e clique em **Salvar e aplicar**. Essa etapa ainda não gera o Pal.
4. Clique em **Gerar Pal** uma vez e aguarde a confirmação. O primeiro Pal aparece no mundo, com alvo a 5 m à sua frente. Para adicioná-lo à Palbox, é preciso capturá-lo.

O perfil permite até três encontros sequenciais. Alpha aceita apenas uma unidade e não pode ser combinado com Lucky. Se o lote parar, confira o contador de confirmações e os Pals no local antes de repetir. Um encontro pode continuar carregado longe do personagem.

**Sortear** troca a seleção dentro dos filtros. A estrela marca favoritos. **Biblioteca** recupera modelos e os últimos 30 pedidos confirmados. Trocar de espécie restaura o perfil natural.

[Ver o editor, os limites e a auditoria do catálogo](docs/gerador-pals.md)

## NoClip

O módulo TrainerNoClip v3 acompanha o ZIP. Desative o voo perto do chão antes de trocar de mundo ou reiniciar os mods.

Em um mundo solo, fique a pé no chão e selecione **Visão geral → Personagem → Ativar NoClip**. Aguarde a confirmação do jogo. Use as teclas normais de movimento, **PgUp** para subir e **PgDn** para descer.

Em **Turbo · Shift (×)**, use **−** e **+** para ajustar em passos de 0,25 ou digite um valor entre 1 e 50 e pressione **Enter**. O padrão ao abrir o trainer é **2×**. Você pode ajustar durante o voo. O painel confirma o valor quando o módulo responde. O multiplicador vale para todas as direções enquanto **Shift** estiver pressionado. Soltar a tecla retoma o voo normal.

Comece em uma área aberta e aumente aos poucos. Com turbo alto, você pode atravessar uma região antes que o terreno seja carregado. Depois de atualizar o módulo, reinicie o jogo e confira se o log do UE4SS mostra `[TrainerNoClip] v3 ready`.

- Para encerrar no destino, aproxime-se do chão em uma área livre e clique em **Desativar NoClip**. Se o jogo rejeitar a posição, o módulo tenta voltar à origem.
- **Voltar à origem** encerra o voo e solicita o retorno ao ponto de partida. Ao perder contato com o trainer, o módulo tenta a mesma recuperação enquanto o personagem original ainda é válido.
- Desative o voo antes de montar, viajar, sair do mundo ou reiniciar os mods. O retorno depende do terreno carregado. Não encerre o voo em altura.

## Horário do mundo

Em **Visão geral**, clique em **Consultar** para ler o horário e o período. **Deixar de noite** usa o ponto médio do intervalo noturno configurado no mundo. Para definir uma hora específica, escolha de 00h a 23h e clique em **Aplicar hora**.

**Congelar tempo** pausa o ciclo de dia e noite. **Retomar ciclo** restaura as velocidades anteriores. A pausa depende do trainer conectado. Se ele parar de renovar a solicitação, o módulo ativo libera o relógio após cerca de 10 segundos. Retome o ciclo antes de recarregar os mods ou sair do mundo.

## Recursos

| Área | Funcionalidades |
| --- | --- |
| Personagem | Stamina, invulnerabilidade, velocidade, pulo, saciedade, peso e recuperação |
| Progressão | Pontos de tecnologia e multiplicadores de EXP do personagem e da equipe |
| Inventário | Catálogo de 1.384 itens, busca em português, raridades, favoritos, histórico, quantidades rápidas e kits |
| Construção | Construção livre, construção instantânea, ignorar sobreposição e ajustes de fabricação |
| Pals | Captura, recuperação, atributos, aptidões, passivas e perfis de ataques |
| Exploração | Árvore do Mundo, minimapa com filtros e viagem rápida, teleporte, ESP e baús sem chaves |

A taxa individual de EXP tem prioridade sobre a geral. O modo **Máximo por ganho** permanece sujeito aos limites de nível do jogo.

### Peso ilimitado

Em mundo solo, ative **Peso ilimitado** na Visão geral. O trainer acompanha a capacidade do inventário local, reaplica o limite quando o jogo o recalcula e solicita a atualização do movimento. A carga real e as quantidades dos itens permanecem intactas. Ao desligar, o trainer restaura os últimos valores do jogo para os campos que ainda controla. O personagem pode voltar a ficar lento se estiver acima da capacidade normal.

Antes de trocar de versão, desligue o recurso no trainer antigo. Se houver uma mensagem de restauração pendente, aguarde a conclusão com o personagem no mundo.

### Inventário

![Filtros do catálogo](docs/filtros.png)

Use **Ctrl+F** para buscar por nome ou ID. **Adicionar**, **Remover** e **Definir total** são operações distintas. Confira a operação antes de confirmar a quantidade.

Em **Meus kits**, monte uma lista de itens e salve a combinação. Se a aplicação parar por falha, os itens já adicionados permanecem no inventário. Consulte o resultado antes de executar o kit novamente.

### Perfis de ataques

![Três campos editáveis com golpes distintos no tema Dark Amber](docs/ataques.png)

O tema Dark Amber corrige o fundo branco e a sobreposição de nomes ao alternar ataques ou editar passivas. A edição de texto fica a cargo do Windows. O trainer desenha a borda e a seta sem cobrir o campo. A busca e o preenchimento automático continuam disponíveis.

Selecione um Pal, escolha até três golpes distintos e clique em **Aplicar ataques**. **Salvar perfil** guarda a combinação localmente. Os perfis pertencem ao indivíduo selecionado.

Os menus **•••** reúnem sugestão de golpes, desfazer edição, editar cópia e excluir perfil. **Reaplicar** repete a solicitação de atualização da IA com a combinação atual.

Dos 406 IDs catalogados, 342 estão disponíveis para seleção. Para substituir um ataque indisponível, use **Editar cópia**. Os IDs foram alinhados ao dump UE4SS da build suportada. Perfis antigos são convertidos pelo nome original do golpe ao serem carregados. Golpes exclusivos podem depender de animações e comportamentos da espécie, mesmo quando o ID é válido.

### Sincronização automática

Copie a pasta [ue4ss/TrainerSkillSync](ue4ss/TrainerSkillSync) para a instalação do jogo, mantendo esta estrutura:

```text
Pal/Binaries/Win64/ue4ss/Mods/TrainerSkillSync/
├── enabled.txt
└── Scripts/
    └── main.lua
```

Reinicie o jogo ou os mods pelo painel do UE4SS. Depois, aplique os ataques pelo trainer para registrar o Pal no acompanhamento.

O módulo consulta mudanças aproximadamente a cada 600 ms. Quando a combinação ou a instância da IA muda, ele chama a atualização dos ataques na thread do jogo. O trainer compara os slots carregados pela IA com os golpes equipados antes de confirmar a sincronização.

Após reiniciar os mods ou o mundo, aplique a combinação novamente. Se a confirmação falhar, confira se o módulo está carregado, invoque o Pal e use **Reaplicar**.

A sincronização confirma os golpes carregados pela IA. A execução depende do alvo, da recarga e da compatibilidade do golpe com a espécie.

### Árvore do Mundo

Em mundo solo, abra o mapa do jogo com **M** e clique em **Atualizar**. A aba mostra apenas os pontos internos da Árvore identificados no mapa carregado. Selecione um destino e clique em **Viajar**. O jogo valida o pedido.

O catálogo inclui dez setores, o laboratório, três chefes intermediários e o chefe final. O ponto ao pé da Árvore pertence ao mapa externo. Para os demais destinos e para localizar Pals selvagens, use o **Minimapa**.

### Mapa

Use a roda do mouse para zoom, arraste para mover e pressione **Ctrl+F** para pesquisar. O botão direito limpa a seleção. **Ajustar mapa** recupera a visão geral.

Destinos oficiais são consultados no jogo. Marcadores do catálogo são referências de coordenadas e podem não corresponder a objetos carregados naquele momento. Pontos sem altitude permitem teleporte usando a altura atual do personagem como referência. O jogo recebe tentativas de chegada com os ajustes de altura previstos no editor. Não há detecção automática do solo; a chegada pode ficar acima ou abaixo do terreno.

### Palbox Manager

- O nome provisório em japonês agora aparece como **Base 1**, **Base 2** e assim por diante. Os nomes personalizados do jogo são preservados.
- Use **Listar bases**, selecione uma base e clique em **Renomear**. O nome local aceita até 40 caracteres. Para restaurar o padrão, apague o texto e clique em **Salvar**.
- O PalTrainer guarda o nome pelo identificador da base em `%LOCALAPPDATA%/TrainerMenu/BaseNames`. A edição vale apenas para o trainer.

Com o módulo **TrainerPalbox** carregado, entre em um mundo solo e conecte o trainer. Em **Equipe → Palbox Manager**, escolha uma tecla para a Palbox. Volte ao jogo e pressione essa tecla para abrir o armazenamento original. Sem escolha manual, o módulo procura a base disponível mais próxima do seu grupo. Para viajar, use **Listar bases** e selecione o destino. A base escolhida também passa a ser usada pelo menu até a troca de sessão.

- **Abrir no jogo** solicita o menu original do Palworld vinculado ao terminal da base. Use os controles do jogo para transferir Pals. Caso o menu ainda não esteja carregado, abra a Palbox presencialmente uma vez e tente de novo.
- **Ir à base** pede a viagem rápida nativa. A confirmação depende de o personagem chegar a até 25 m do ponto. Fique a pé, em solo firme, sem NoClip e com os menus fechados.
- Os dois atalhos começam desligados. Escolha teclas diferentes entre **F1** e **F12** e volte ao jogo. O trainer só verifica essas teclas com o Palworld em primeiro plano. Evite conflitos com atalhos da Steam, do jogo ou de outros mods.
- **Ler página** carrega os dados da caixa para consulta. Escolha outra página e leia novamente. Busca, ordenação por nível, favoritos e soma dos quatro IVs se aplicam à página lida. Depois de uma troca, atualize a consulta.

Se faltar confirmação, confira o estado do jogo antes de repetir a ação.

## Interface WPF

A [edição WPF](src/TrainerMenu/Wpf/PalTrainer.Wpf.csproj) usa a versão 1.7.1 e as cinco bibliotecas da edição clássica. As 12 páginas e os diálogos usam o tema Dark Amber. Os [estados dos campos](src/TrainerMenu/Wpf/State/Fields.cs) guardam valores, seleções e notificações sem carregar controles do Windows Forms. A [camada de apresentação](src/TrainerMenu/Wpf/AmberView.cs) sincroniza esses estados com os controles WPF e distingue mudanças programáticas de escolhas do usuário.

A [sobreposição WPF](src/TrainerMenu/Wpf/ChestOverlay.cs) acompanha a área de jogo em primeiro plano, sem solicitar foco. Ao alternar para outro aplicativo, perder a conexão ou desativar todos os marcadores, ela desaparece. As duas edições usam os mesmos [cálculos de projeção e distância](src/TrainerMenu/UI/OverlayGeometry.cs).

Os [temporizadores WPF](src/TrainerMenu/Wpf/DesktopTimer.cs) usam o Dispatcher da interface. Os intervalos configurados são de 250 ms para a sessão, 50 ms para a sobreposição e os atalhos da Palbox e 3 segundos para renovar o congelamento do tempo. Uma viagem suspende a atualização da sessão. Fechar a janela encerra os quatro temporizadores.

Na **Visão geral**, o cartão **NoClip** aparece abaixo de **Personagem**. Procure por `noclip` para exibir só esse cartão. Ajuste o turbo entre 1× e 50× e pressione Enter. Durante o voo, use WASD para se mover, PgUp para subir, PgDn para descer e Shift para acelerar.

O [minimapa WPF](src/TrainerMenu/Wpf/MinimapSurface.cs) compartilha a [geometria do mapa](src/TrainerMenu/Features/Map/MinimapGeometry.cs) com a edição clássica. Use a roda para ampliar, arraste para mover, clique repetidamente para alternar entre destinos próximos e use o botão direito para limpar a seleção.

As duas edições usam o nome `PalTrainer.exe` e compartilham os arquivos de preferências. Extraia cada edição em uma pasta separada. Antes de trocar de edição, desligue o NoClip perto do chão, retome o tempo se necessário e feche o trainer anterior. Para voltar, abra o executável da pasta anterior. A central de atualizações continua acompanhando o canal estável do GitHub.

### Testar a interface sem conectar

```powershell
dotnet build PalTrainer.slnx -c Release
dotnet run --project tools/WpfSmoke -c Release --no-build -- artifacts/wpf-check
```

O teste abre a janela sem conectar ao jogo e salva imagens em dois tamanhos. Verifica se o processo permanece sem WinForms e testa a troca de opções sem seleção, os eventos dos seletores, as operações do inventário, os diálogos, a leitura local dos módulos, o zoom e a seleção de pontos coincidentes. Com marcadores simulados, verifica a projeção, os limites da janela, o foco e qual janela recebe o clique. Também testa o descarte dos temporizadores e o fechamento durante uma viagem ou atualização simulada. Para iniciar o aplicativo normalmente, execute `dotnet run --project src/TrainerMenu/Wpf -c Release --no-build`.

Os pincéis congelados ficam em [Palette.xaml](src/TrainerMenu/Wpf/Themes/Palette.xaml). Os [estilos e templates](src/TrainerMenu/Wpf/Themes/Controls.xaml) usam `StaticResource` para aplicar a paleta Dark Amber aos campos, botões, menus e seletores. Ao mudar um seletor, confira tanto o campo fechado quanto a lista aberta. O campo editável usa `PART_EditableTextBox` e a lista de opções usa `PART_Popup`.

## Compilação

Execute os comandos na raiz do repositório, em Windows x64 com o SDK do .NET 10 instalado.

A solução [PalTrainer.slnx](PalTrainer.slnx) reúne o aplicativo, as bibliotecas gerenciadas e as ferramentas de validação. O primeiro comando também restaura as dependências.

```powershell
dotnet build PalTrainer.slnx -c Release
dotnet run --project tools/PalTrainer.Tests -c Release --no-build
dotnet run --project tools/UiSmoke -c Release --no-build
```

`PalTrainer.Tests` verifica as dependências entre projetos, os catálogos, os limites do mapa, as simulações de fome e peso, o gerenciador de módulos e as atualizações. Pode rodar sem abrir janelas. `UiSmoke` repete esses testes e exercita as 12 páginas em uma sessão gráfica.

O módulo de EXP também é escrito em C# e publicado como biblioteca nativa por Native AOT. Para compilá-lo, instale o Visual Studio com a carga de trabalho **Desenvolvimento para desktop com C++**, incluindo o toolchain e o Windows SDK.

Publique o bridge antes da aplicação. O projeto principal inclui a DLL quando ela existe no diretório de saída esperado.

```powershell
dotnet publish .\src\TrainerExpBridge\TrainerExpBridge.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do bridge de EXP." }

dotnet publish .\src\TrainerMenu\Wpf\PalTrainer.Wpf.csproj -c Release --self-contained false -p:PublishSingleFile=false -p:DebugType=None -o .\artifacts\windows-x64
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do trainer." }

New-Item -ItemType Directory -Force .\artifacts\windows-x64\ue4ss\Mods | Out-Null
Copy-Item .\ue4ss\TrainerSkillSync,.\ue4ss\TrainerWorldTime,.\ue4ss\TrainerNoClip,.\ue4ss\TrainerWildPal,.\ue4ss\TrainerPalbox .\artifacts\windows-x64\ue4ss\Mods -Recurse -Force
```

Confira a presença do executável, da DLL de EXP, de `Assets/T_WorldMap.png`, de `Assets/MapData/pois.json` e dos cinco módulos Lua no pacote local. A publicação do projeto C# não instala os módulos na pasta do jogo.

Com Lua 5.4 disponível, rode `lua tools/WildPalSmoke.lua` e `lua tools/NoClipSmoke.lua` na raiz do repositório. Os testes usam objetos simulados e não enviam pedidos ao jogo.

O nome TrainerExpBridge_1_4_11.dll identifica a versão do bridge e é mantido nesta versão da aplicação. Consulte também o [workflow de compilação](.github/workflows/windows.yml).

Para conferir um ZIP local, passe o caminho e a versão esperada. O teste usa uma pasta temporária, valida a extração pelo atualizador e compara os módulos com os recursos incorporados ao build de teste. Ele não executa o conteúdo do ZIP nem autentica a procedência do download.

```powershell
Compress-Archive -Path .\artifacts\windows-x64\* -DestinationPath .\artifacts\windows-x64.zip
dotnet run --project tools/PalTrainer.Tests -c Release --no-build -- --package .\artifacts\windows-x64.zip 1.7.1
```

## Organização do código

O pacote inclui cinco bibliotecas ao lado de `PalTrainer.exe`. A versão é definida em [Directory.Build.props](src/TrainerMenu/Directory.Build.props). Para migrar do ZIP público 1.6.2, extraia a versão 1.7.1 em uma nova pasta. A central de atualizações foi introduzida na 1.7.0.

| Projeto | Responsabilidade |
| --- | --- |
| [PalTrainer.Core](src/TrainerMenu/Data/PalTrainer.Core.csproj) | Catálogos de itens e espécies, validação dos limites do mapa. Usa .NET 10 sem dependência de Windows Forms. |
| [PalTrainer.Game](src/TrainerMenu/Core/Game/PalTrainer.Game.csproj) | Comunicação com o jogo, identificação do jogador, resolução de nomes e integração com a DLL de EXP. |
| [PalTrainer.Features](src/TrainerMenu/Features/PalTrainer.Features.csproj) | Sessão e regras dos recursos. Combina Core e Game e expõe as operações à interface. |
| [PalTrainer.Modules](src/TrainerMenu/Core/Modules/PalTrainer.Modules.csproj) | Detecção, instalação e verificação dos módulos UE4SS. Inclui os scripts e catálogos do gerador. |
| [PalTrainer.Updates](src/TrainerMenu/Core/Updates/PalTrainer.Updates.csproj) | Consulta ao GitHub, verificação do pacote, backup, reinício e restauração. |
| [PalTrainer](src/TrainerMenu/PalTrainer.csproj) | Interface WinForms, navegação, atalhos e apresentação dos resultados. |
| [PalTrainer.Wpf](src/TrainerMenu/Wpf/PalTrainer.Wpf.csproj) | Interface WPF, estados, diálogos, minimapa, sobreposição e temporizadores. |

`TrainerSession` é o ponto de entrada da interface para as operações do jogo. As cinco bibliotecas compilam sem WinForms. O desenho do minimapa e da sobreposição fica no projeto de interface, com cálculos geométricos comuns às duas edições. A tabela abaixo indica onde ficam os arquivos.

| Diretório | Responsabilidade |
| --- | --- |
| src/TrainerMenu/UI | Windows Forms, controles, navegação e apresentação de resultados |
| src/TrainerMenu/Core/Session | Conexão e coordenação dos recursos |
| src/TrainerMenu/Core/Memory | Leitura, escrita e chamadas no processo do jogo |
| src/TrainerMenu/Core/Game | Perfil da build, resolução de nomes e registro de objetos |
| src/TrainerMenu/Features | Implementações por domínio |
| src/TrainerMenu/Data/Catalogs | Catálogos, carregadores e avisos de origem |
| src/TrainerMenu/Assets | Mapa, ícones e dados locais |
| src/TrainerExpBridge | Bridge de EXP em C# com Native AOT |
| ue4ss/TrainerWorldTime | Leitura e controle do ciclo de dia e noite |
| ue4ss/TrainerNoClip | Voo e restauração da colisão na thread do jogo |
| ue4ss/TrainerSkillSync | Sincronização dos ataques na thread do jogo |
| ue4ss/TrainerWildPal | Validação da espécie e do perfil, geração e confirmação do encontro |
| ue4ss/TrainerPalbox | Consulta de páginas, abertura do menu nativo e viagem à base em mundo solo |

A interface delega as operações à sessão e aos editores de cada recurso. As operações de memória verificam o perfil e as condições exigidas pelo recurso. A sincronização de ataques combina a edição externa em C# com a notificação pelo UE4SS.

## Dados locais

| Caminho | Conteúdo |
| --- | --- |
| %LOCALAPPDATA%/TrainerMenu/Inventory.json | Favoritos, histórico e kits |
| %LOCALAPPDATA%/TrainerMenu/PalActiveSkillProfiles.json | Perfis de ataques por Pal |
| %LOCALAPPDATA%/TrainerMenu/WildPals.json | Favoritos, modelos e histórico do gerador |
| Assets/InventoryIcons/ID.png | Ícones de itens ao lado do executável |
| ue4ss/Mods/TrainerSkillSync/request.txt | Solicitação transitória de sincronização na pasta do jogo |

O ZIP não inclui os PNGs individuais dos itens. Na ausência de um ícone, a interface usa o símbolo da categoria.

## Compatibilidade e diagnóstico

O suporte é restrito à build indicada e a mundos solo. O reconhecimento da build e a leitura das estruturas foram conferidos nesse ambiente. A execução dos recursos nesta atualização ainda requer validação em gameplay. O estado dos recursos e os limites estão em [COMPATIBILIDADE.md](COMPATIBILIDADE.md).

Ao [abrir uma issue](https://github.com/Fssantos1999/TrainerMenu-Palworld/issues), informe a versão do trainer, a build do jogo, o recurso utilizado, os passos para reproduzir e a mensagem apresentada. Para problemas nos ataques, inclua a espécie, os golpes selecionados e se o Pal estava invocado. Revise os logs antes de anexá-los.

## Dados e créditos

- Os pontos do mapa derivam de pal-atlas. A licença está em [PAL-ATLAS-LICENSE.txt](src/TrainerMenu/Assets/MapData/PAL-ATLAS-LICENSE.txt).
- Os nomes em português usam PalDB como referência. Dados do catálogo e das raridades derivam de PalSphere.
- Consulte os avisos dos [itens](src/TrainerMenu/Data/Catalogs/PalItemCatalog-LICENSE.md), das [espécies](src/TrainerMenu/Data/Catalogs/PalSpeciesNames-LICENSE.md) e dos [ataques](src/TrainerMenu/Data/Catalogs/PalWazaCatalog-LICENSE.md).
- Palworld, seus nomes e assets pertencem aos respectivos titulares. Este é um projeto independente, sem afiliação com a Pocketpair.

O nome público passou a ser PalTrainer. Os dados locais continuam em %LOCALAPPDATA%/TrainerMenu para preservar favoritos, kits e perfis. Os nomes internos do bridge e do módulo UE4SS foram mantidos.
