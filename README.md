# PalTrainer — Dark Amber

**1.6.0 · Palworld Steam 27405241 · Windows x64 · Mundo solo**

[Baixar PalTrainer para Windows x64](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/download/v1.6.0/PalTrainer-1.6.0.zip) · [Histórico](CHANGELOG.md) · [Compatibilidade](COMPATIBILIDADE.md) · [Reportar problema](https://github.com/Fssantos1999/TrainerMenu-Palworld/issues)

Aplicativo em C# e Windows Forms para gerenciar o personagem, a equipe e o mundo solo. A versão Dark Amber unifica as nove abas e os seletores de inventário, kits, equipe, mapa e horário.

![Visão geral do PalTrainer com o tema Dark Amber](docs/dark-amber.png)

## Instalação e atualização

Confira o SHA-256 do ZIP com o arquivo SHA256SUMS.txt do [release](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.6.0).

1. Instale o **.NET Desktop Runtime 10 x64** e extraia o ZIP em uma pasta nova. Mantenha `PalTrainer.exe`, `PalTrainer.dll`, os arquivos JSON, `TrainerExpBridge_1_4_11.dll` e `Assets` juntos.
2. Para usar os recursos da tabela abaixo, instale o UE4SS separadamente. Com o jogo fechado, copie as pastas de `ue4ss/Mods` do ZIP para `Pal/Binaries/Win64/ue4ss/Mods` dentro da instalação do Palworld. Preserve os outros mods.
3. Confira se cada módulo contém `enabled.txt` e `Scripts/main.lua`. O arquivo `enabled.txt` vazio é intencional.
4. Carregue um mundo solo, abra `PalTrainer.exe` e clique em **Conectar ao jogo**. Retome o ciclo do relógio e desconecte antes de trocar de mundo.

| Componente | Uso |
| --- | --- |
| TrainerSkillSync | Sincronização dos ataques do Pal invocado |
| TrainerWorldTime | Consulta do relógio, mudança de horário e pausa do ciclo |
| TrainerNoClip | Voo sem colisão e turbo ajustável |
| TrainerWildPal | Encontros selvagens experimentais. Requer species.txt e módulo v6 |
| TrainerExpBridge_1_4_11.dll | Multiplicadores de EXP. A DLL fica ao lado do executável |

A atualização preserva os dados em `%LOCALAPPDATA%/TrainerMenu`. O trainer verifica o executável do jogo antes de habilitar as operações. Outras builds e servidores multiplayer não são suportados.

## Gerador de Pals selvagens (experimental)

Em **Visão geral → Gerador de Pals selvagens**, selecione uma das 304 espécies e o nível. Fique a pé em terreno aberto, desligue o NoClip e clique uma vez em **Gerar Pal**. O alvo fica 5 m à frente. O padrão é Lamball nível 10. O encontro acontece no mundo e não adiciona o Pal à Palbox.

Use o módulo do ZIP com `species.txt` na raiz de `TrainerWildPal`. Após reiniciar o jogo, confira `[TrainerWildPal] v6 ready` no log do UE4SS. Se a resposta demorar, confira o local antes de repetir. O encontro pode continuar carregado mesmo longe do personagem. Evite gerar vários Pals em sequência.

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
| Exploração | Viagem rápida, mapa com filtros, teleporte, ESP e baús sem chaves |

A taxa individual de EXP tem prioridade sobre a geral. O modo **Máximo por ganho** permanece sujeito aos limites de nível do jogo.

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

### Mapa

Use a roda do mouse para zoom, arraste para mover e pressione **Ctrl+F** para pesquisar. O botão direito limpa a seleção. **Ajustar mapa** recupera a visão geral.

Destinos oficiais são consultados no jogo. Marcadores do catálogo são referências de coordenadas e podem não corresponder a objetos carregados naquele momento. Pontos sem altitude permitem teleporte usando a altura atual do personagem como referência. O jogo recebe tentativas de chegada com os ajustes de altura previstos no editor. Não há detecção automática do solo; a chegada pode ficar acima ou abaixo do terreno.

## Compilação

Execute os comandos na raiz do repositório, em Windows x64 com o SDK do .NET 10 instalado.

Para compilar a aplicação:

```powershell
dotnet restore .\src\TrainerMenu\PalTrainer.csproj
dotnet build .\src\TrainerMenu\PalTrainer.csproj -c Release --no-restore
dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release
```

O módulo de EXP também é escrito em C# e publicado como biblioteca nativa por Native AOT. Para compilá-lo, instale o Visual Studio com a carga de trabalho **Desenvolvimento para desktop com C++**, incluindo o toolchain e o Windows SDK.

Publique o bridge antes da aplicação. O projeto principal inclui a DLL quando ela existe no diretório de saída esperado.

```powershell
dotnet publish .\src\TrainerExpBridge\TrainerExpBridge.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do bridge de EXP." }

dotnet publish .\src\TrainerMenu\PalTrainer.csproj -c Release --self-contained false -p:PublishSingleFile=false -p:DebugType=None -o .\artifacts\windows-x64
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do trainer." }

New-Item -ItemType Directory -Force .\artifacts\windows-x64\ue4ss\Mods | Out-Null
Copy-Item .\ue4ss\TrainerSkillSync,.\ue4ss\TrainerWorldTime,.\ue4ss\TrainerNoClip,.\ue4ss\TrainerWildPal .\artifacts\windows-x64\ue4ss\Mods -Recurse -Force
```

Confira a presença do executável, da DLL de EXP, de Assets/T_WorldMap.png, de Assets/MapData/pois.json e dos quatro módulos Lua no pacote. A publicação do projeto C# não instala os módulos na pasta do jogo.

O nome TrainerExpBridge_1_4_11.dll identifica a versão do bridge e é mantido nesta versão da aplicação. Consulte também o [workflow de compilação](.github/workflows/windows.yml).

## Organização do código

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

A interface delega as operações à sessão e aos editores de cada recurso. As operações de memória verificam o perfil e as condições exigidas pelo recurso. A sincronização de ataques combina a edição externa em C# com a notificação pelo UE4SS.

## Dados locais

| Caminho | Conteúdo |
| --- | --- |
| %LOCALAPPDATA%/TrainerMenu/Inventory.json | Favoritos, histórico e kits |
| %LOCALAPPDATA%/TrainerMenu/PalActiveSkillProfiles.json | Perfis de ataques por Pal |
| Assets/InventoryIcons/ID.png | Ícones de itens ao lado do executável |
| ue4ss/Mods/TrainerSkillSync/request.txt | Solicitação transitória de sincronização na pasta do jogo |

O ZIP não inclui os PNGs individuais dos itens. Na ausência de um ícone, a interface usa o símbolo da categoria.

## Compatibilidade e diagnóstico

O suporte é restrito à build indicada e a mundos solo. O reconhecimento da build e a leitura das estruturas foram conferidos nesse ambiente. A execução dos recursos nesta atualização ainda requer validação em gameplay. O estado dos recursos e os limites estão em [COMPATIBILIDADE.md](COMPATIBILIDADE.md).

Ao abrir uma issue, informe a versão do trainer, a build do jogo, o recurso utilizado, os passos para reproduzir e a mensagem apresentada. Para problemas nos ataques, inclua a espécie, os golpes selecionados e se o Pal estava invocado. Revise os logs antes de anexá-los.

## Dados e créditos

- Os pontos do mapa derivam de pal-atlas. A licença está em [PAL-ATLAS-LICENSE.txt](src/TrainerMenu/Assets/MapData/PAL-ATLAS-LICENSE.txt).
- Os nomes em português usam PalDB como referência. Dados do catálogo e das raridades derivam de PalSphere.
- Consulte os avisos dos [itens](src/TrainerMenu/Data/Catalogs/PalItemCatalog-LICENSE.md), das [espécies](src/TrainerMenu/Data/Catalogs/PalSpeciesNames-LICENSE.md) e dos [ataques](src/TrainerMenu/Data/Catalogs/PalWazaCatalog-LICENSE.md).
- Palworld, seus nomes e assets pertencem aos respectivos titulares. Este é um projeto independente, sem afiliação com a Pocketpair.

O nome público passou a ser PalTrainer. Os dados locais continuam em %LOCALAPPDATA%/TrainerMenu para preservar favoritos, kits e perfis. Os nomes internos do bridge e do módulo UE4SS foram mantidos.
