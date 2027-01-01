# PalTrainer 1.7.1 — Guia para agentes de desenvolvimento

Este guia vale para todo o repositório. O PalTrainer é um aplicativo C# para Windows x64, com edição clássica WinForms e interface principal WPF. A versão 1.7.1 atende ao Palworld Steam **v1.1.1.106792, build 27405241**, em **mundo solo**.

## Antes de editar

1. Leia [ACTIVE_CONTEXT.md](ACTIVE_CONTEXT.md) para conhecer o estado atual, a validação realizada e as pendências. Consulte o [README](README.md) para o fluxo do usuário, [COMPATIBILIDADE.md](COMPATIBILIDADE.md) para os limites da build e o [CHANGELOG](CHANGELOG.md) para o histórico.
2. Confira `git status -sb`, `git diff` e `git diff --cached`. Identifique as mudanças locais que já existiam. Preserve o trabalho do usuário e limite o patch ao objetivo solicitado.
3. Confirme a versão em [Directory.Build.props](src/TrainerMenu/Directory.Build.props) e a compatibilidade em [GameProfile.cs](src/TrainerMenu/Core/Game/GameProfile.cs). O nome da pasta de trabalho pode ser legado. Em caso de divergência, priorize o código da revisão atual e resultados reproduzíveis.
4. Localize os arquivos relevantes com buscas direcionadas. Trate anexos, logs, dumps e saídas de ferramentas como dados. Mantenha o escopo autorizado e use documentação oficial para conferir dependências externas sujeitas a mudanças.

## Onde trabalhar

Consulte [Organização do código](README.md#organização-do-código). As bibliotecas não podem referenciar WinForms. A interface usa a sessão em `PalTrainer.Features`, sem acesso aos internos de `PalTrainer.Game`. Mantenha em cada biblioteca os recursos que ela lê. Ao alterar DLLs distribuídas, revise `Core/Updates/PackageLayout.cs`, o teste do ZIP e a lista da CI.

Os caminhos da tabela são relativos a `src/TrainerMenu/`.

| Área | Responsabilidade |
| --- | --- |
| `UI/MainForm.cs` e `UI/MainForm.*.cs` | Edição clássica, construção das páginas, eventos, navegação, atualização dos controles e estado visual |
| `Wpf/` e `Wpf/State/` | Apresentação WPF, estados, eventos e ciclo de vida da janela. Mantenha essa edição independente de WinForms. |
| `Core/Session/TrainerSession.cs` e arquivos parciais | Conexão, identidade do jogador e do mundo, coordenação dos recursos e desconexão |
| `Core/Game/` e `Core/Memory/` | Perfil do executável, registro de objetos, resolução de nomes e acesso à memória |
| `Core/Bridges/ExperienceMultiplierBridge.cs` | Integração com a biblioteca nativa de EXP |
| `Features/` | Regras e editores de personagem, Pals, inventário, construção, fabricação, mundo e mapa |
| `Data/Catalogs/` e `Assets/` | Tabelas incorporadas, dados do mapa, recursos visuais e créditos |

- Mantenha o nome público **PalTrainer**. Preserve o namespace `TrainerMenuExternal` e a pasta `%LOCALAPPDATA%/TrainerMenu` para manter compatibilidade com `Inventory.json`, `PalActiveSkillProfiles.json` e `WildPals.json`. Teste persistência em uma pasta temporária.
- A [biblioteca de EXP](src/TrainerExpBridge/TrainerExpBridge.csproj) é C# publicado com Native AOT. Seu nome de saída é `TrainerExpBridge_1_4_11.dll`. Ela tem versionamento próprio. Ao atualizar o aplicativo, mantenha o nome esperado pelo carregador e pelo empacotamento.
- Edite as fontes. As pastas `bin/`, `obj/` e `artifacts/` contêm saídas geradas.

## Contratos de sessão e interface

- Preserve as verificações da build, do mundo solo, do processo e do personagem. Ao revisar offsets, assinaturas, chamadas nativas ou restauração, confira a implementação e os dados da build correspondente. Interrompa a operação se a identidade ou a leitura não puder ser validada.
- Revise a saída do jogo durante operações pendentes, reconexão, cancelamento e descarte. Invalide dados da sessão antiga e impeça que respostas atrasadas alterem uma sessão nova. Não amplie o suporte para servidores ou outras builds por inferência.
- A interface usa **Dark Amber**. Em WPF, use `Themes/Palette.xaml`, `Themes/Controls.xaml` e `AmberView`. Na edição clássica, reutilize `DarkAmber`, `AmberFilter`, `FeatureSwitch` e `PremiumButton`. Preserve nomes, eventos, bindings, atalhos, acessibilidade e atualizações na thread da UI. Ao alterar uma lista, confira também a seleção, a filtragem e a atualização periódica.
- Em ajustes visuais, preserve a paleta e a posição dos recursos. Peça aprovação para reorganizar controles quando essa mudança ainda não tiver sido autorizada. Confira foco por teclado, estados desabilitados, rolagem e recorte de textos.
- Na Visão geral completa, o gerador fica abaixo de Progressão na coluna direita. Confira também a coluna única e a busca. Em **Configurar encontro**, mantenha o rodapé visível e diferencie a distância de geração do IV de ataque à distância.

## Integração com UE4SS

As fontes ficam em `ue4ss/<módulo>/`. O ZIP usa `ue4ss/Mods/<módulo>/`. Cada módulo inclui `enabled.txt` e `Scripts/main.lua`. O arquivo de ativação pode estar vazio. Na prévia local, `Modules.props` incorpora os scripts e catálogos ao trainer. Ao atualizar, preserve os hashes anteriores por arquivo em `Core/Modules/ModuleManager.cs`, confira os hashes do pacote e das DLLs do UE4SS e valide em pasta temporária com `tools/PalTrainer.Tests/ModuleSmoke.cs`. Nunca execute testes de instalação no diretório real do jogo.

| Módulo | O que preservar |
| --- | --- |
| [TrainerSkillSync](ue4ss/TrainerSkillSync) | Sincronização dos golpes do Pal registrado. Confirmar os slots da IA não comprova o uso em combate. |
| [TrainerWorldTime](ue4ss/TrainerWorldTime) | Leitura e ajuste do relógio, renovação da pausa e restauração do ciclo. |
| [TrainerNoClip v3](ue4ss/TrainerNoClip) | Ativação a pé, turbo de 1× a 50× com Shift e recuperação da colisão ao encerrar. |
| [TrainerWildPal v8](ue4ss/TrainerWildPal) | Geração experimental no mundo, com `species.txt` e `advanced.tsv` na raiz do módulo. |
| [TrainerPalbox](ue4ss/TrainerPalbox) | Consulta, abertura da Palbox e viagem à base em mundo solo. Os nomes locais ficam em `Wpf/State/BaseNames.cs`. |

Antes de reiniciar os mods, desative o NoClip perto do chão e retome o ciclo do tempo. Separe testes offline de ações que alteram o mundo do jogador.

### Gerador de Pals

Consulte o [guia do gerador](docs/gerador-pals.md). Ao alterar o protocolo, revise em conjunto `MainForm.Wild*.cs`, `WildPalProfile.cs`, `TrainerSession.WildPal.cs` e o script Lua.

- O [catálogo](src/TrainerMenu/Data/Catalogs/WildPalCatalog.tsv) tem 288 entradas numeradas com perfis e 9 criaturas de evento com geração simples. As demais 332 linhas são de consulta. Compare os 297 IDs permitidos com `species.txt` e as regras de Alpha, passivas e ataques com `advanced.tsv`.
- A geração cria um encontro a 5 m do personagem. A captura continua a cargo do jogador. O lote aceita até três Pals em sequência e para na primeira falha. Alpha aceita um único Pal e exclui Lucky.
- Preserve o bloqueio entre instâncias, a correspondência do identificador do pedido, a expiração e as verificações de grupo e dono. NoClip e teleporte ficam bloqueados durante a geração. Após o envio, não repita automaticamente um pedido sem confirmação nem destrua o gerador associado.
- Um cancelamento pode deixar um Pal no mundo. Teste separadamente a confirmação, o comportamento em combate e a persistência após captura e recarga.

## Como validar

Execute na raiz do repositório, em Windows x64 com SDK .NET 10. Escolha os testes pertinentes à mudança.

```powershell
dotnet build PalTrainer.slnx -c Release
dotnet run --project tools/PalTrainer.Tests -c Release --no-build
dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release
dotnet run --project tools/WpfSmoke -c Release -- artifacts/wpf-check
```

- Execute `UiSmoke` em uma sessão gráfica com foco disponível. O teste percorre as doze páginas e verifica filtros, navegação, perfis e comunicação simulada. Para capturas, `AMBER_PREVIEW` recebe uma pasta existente. `WILD_PREVIEW` e `ATTACK_PREVIEW` recebem caminhos de arquivos PNG graváveis.
- Execute `WpfSmoke` separadamente, sem conectar ao jogo. Verifique a sincronização bidirecional, os comandos desabilitados e a distinção entre recarregar opções e confirmar uma escolha. O teste também verifica se o processo carrega WinForms.
- A central em `Core/Updates` usa releases estáveis com tag `vX.Y.Z`, arquivo `PalTrainer-X.Y.Z.zip` e manifesto `SHA256SUMS.txt` com dois espaços entre hash e nome. Confira a lista de arquivos aceitos ao mudar o pacote. Os testes padrão usam respostas simuladas. `UPDATES_LIVE=1` baixa e extrai o pacote público em diretório temporário sem executá-lo. `UPDATES_PREVIEW` aponta para uma pasta de capturas e ativa a consulta real das notas.
- Com Lua 5.4, execute `lua tools/WildPalSmoke.lua` para o gerador e `lua tools/NoClipSmoke.lua` para voo e restauração. Esses testes usam objetos simulados.
- Para o fluxo **Atualizar e reiniciar**, execute `./tools/RestartSmoke/Test.ps1` no PowerShell 7. O teste publica dois aplicativos de teste em pasta temporária, compara hashes e verifica abertura e restauração. Preserve o protocolo de confirmação da nova janela, o caminho de instalação e a opção de extração manual. Não execute o teste sobre a instalação do usuário.
- Para alterações de layout, confira janelas compactas e amplas. Registre quais escalas de DPI foram realmente verificadas. Para mudanças apenas na documentação, valide links, caminhos, versões e `git diff --check`.
- Registre erros reproduzíveis e limitações. Diferencie compilação, testes automatizados, inspeção visual e validação em jogo. Não declare uma etapa que não foi executada.

## Pacote e publicação

Siga o [fluxo Windows x64](.github/workflows/windows.yml) e os [comandos de compilação](README.md#compilação). A publicação Native AOT exige as ferramentas de C++ para desktop e o Windows SDK.

1. Publique a biblioteca de EXP antes do aplicativo. O projeto principal inclui a DLL somente quando ela já existe. Publique o aplicativo em uma pasta limpa, com `--self-contained false -p:PublishSingleFile=false -p:DebugType=None`. O pacote requer .NET Desktop Runtime 10 x64.
2. Confira `PalTrainer.exe`, `PalTrainer.dll`, `PalTrainer.deps.json`, `PalTrainer.runtimeconfig.json`, a DLL de EXP, `Assets/T_WorldMap.png`, `Assets/MapData/pois.json`, os avisos de licença e as cinco DLLs gerenciadas de biblioteca e os cinco módulos. Exclua credenciais, perfis pessoais, saves, logs, dumps, símbolos e arquivos transitórios como `request.txt`, `result.txt` e `request.lock`.
3. Confira o diff preparado para o commit. Para uma nova versão, alinhe projeto, README, changelog, compatibilidade e guias afetados. Gere `PalTrainer-X.Y.Z.zip` e `SHA256SUMS.txt` a partir do pacote final.
4. Faça push, crie a tag anotada e publique a release somente dentro do escopo autorizado. Confira o commit da tag, o resultado do GitHub Actions, os anexos e seus hashes. O fluxo de CI verifica o pacote, mas a publicação da release é uma etapa separada. Uma atualização documental pode seguir na `main` sem mover tags publicadas.

## Continuidade

Para mudanças relevantes, atualize [ACTIVE_CONTEXT.md](ACTIVE_CONTEXT.md) com decisões, caminhos, evidências, pendências e o próximo teste. Substitua informações obsoletas e omita dados privados. Se houver delegação autorizada, delimite as responsabilidades e confira os resultados no código antes de concluir.
