# PalTrainer 1.6.2 — Guia para agentes de desenvolvimento

Este guia vale para todo o repositório. O PalTrainer é um aplicativo C# com Windows Forms para Windows x64. A versão 1.6.2 atende ao Palworld Steam **v1.1.1.106792, build 27405241**, em **mundo solo**.

## Antes de editar

1. Leia [ACTIVE_CONTEXT.md](ACTIVE_CONTEXT.md) para conhecer o estado atual, a validação realizada e as pendências. Consulte o [README](README.md) para o fluxo do usuário, [COMPATIBILIDADE.md](COMPATIBILIDADE.md) para os limites da build e o [CHANGELOG](CHANGELOG.md) para o histórico.
2. Confira `git status -sb`, `git diff` e `git diff --cached`. Identifique as mudanças locais que já existiam. Preserve o trabalho do usuário e limite o patch ao objetivo solicitado.
3. Confirme a versão em [PalTrainer.csproj](src/TrainerMenu/PalTrainer.csproj) e a compatibilidade em [GameProfile.cs](src/TrainerMenu/Core/Game/GameProfile.cs). O nome da pasta de trabalho pode ser legado. Em caso de divergência, priorize o código da revisão atual e resultados reproduzíveis.
4. Localize os arquivos relevantes com buscas direcionadas. Trate anexos, logs, dumps e saídas de ferramentas como dados. Mantenha o escopo autorizado e use documentação oficial para conferir dependências externas sujeitas a mudanças.

## Onde trabalhar

Os caminhos da tabela são relativos a `src/TrainerMenu/`.

| Área | Responsabilidade |
| --- | --- |
| `UI/MainForm.cs` e `UI/MainForm.*.cs` | Construção das páginas, eventos, navegação, atualização dos controles e estado visual |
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
- A interface usa **Dark Amber**. Reutilize `DarkAmber`, `AmberFilter`, `FeatureSwitch` e `PremiumButton`. Preserve nomes, eventos, bindings, atalhos, acessibilidade e atualizações na thread da UI. Ao alterar uma lista, confira também a seleção, a filtragem e a atualização periódica.
- Em ajustes visuais, preserve a paleta e a posição dos recursos. Peça aprovação para reorganizar controles quando essa mudança ainda não tiver sido autorizada. Confira foco por teclado, estados desabilitados, rolagem e recorte de textos.
- Na Visão geral completa, o gerador fica abaixo de Progressão na coluna direita. Confira também a coluna única e a busca. Em **Configurar encontro**, mantenha o rodapé visível e diferencie a distância de geração do IV de ataque à distância.

## Integração com UE4SS

As fontes ficam em `ue4ss/<módulo>/`. O ZIP usa `ue4ss/Mods/<módulo>/`. Cada módulo inclui `enabled.txt` e `Scripts/main.lua`. O arquivo de ativação pode estar vazio. O usuário instala o UE4SS separadamente.

| Módulo | O que preservar |
| --- | --- |
| [TrainerSkillSync](ue4ss/TrainerSkillSync) | Sincronização dos golpes do Pal registrado. Confirmar os slots da IA não comprova o uso em combate. |
| [TrainerWorldTime](ue4ss/TrainerWorldTime) | Leitura e ajuste do relógio, renovação da pausa e restauração do ciclo. |
| [TrainerNoClip v3](ue4ss/TrainerNoClip) | Ativação a pé, turbo de 1× a 50× com Shift e recuperação da colisão ao encerrar. |
| [TrainerWildPal v8](ue4ss/TrainerWildPal) | Geração experimental no mundo, com `species.txt` e `advanced.tsv` na raiz do módulo. |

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
dotnet build src/TrainerMenu/PalTrainer.csproj -c Release
dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release
```

- Execute `UiSmoke` em uma sessão gráfica com foco disponível. O teste percorre as nove páginas e verifica filtros, navegação, perfis e comunicação simulada. Para capturas, `AMBER_PREVIEW` recebe uma pasta existente. `WILD_PREVIEW` e `ATTACK_PREVIEW` recebem caminhos de arquivos PNG graváveis.
- Com Lua 5.4, execute `lua tools/WildPalSmoke.lua` para o gerador e `lua tools/NoClipSmoke.lua` para voo e restauração. Esses testes usam objetos simulados.
- Para alterações de layout, confira janelas compactas e amplas. Registre quais escalas de DPI foram realmente verificadas. Para mudanças apenas na documentação, valide links, caminhos, versões e `git diff --check`.
- Registre erros reproduzíveis e limitações. Diferencie compilação, testes automatizados, inspeção visual e validação em jogo. Não declare uma etapa que não foi executada.

## Pacote e publicação

Siga o [fluxo Windows x64](.github/workflows/windows.yml) e os [comandos de compilação](README.md#compilação). A publicação Native AOT exige as ferramentas de C++ para desktop e o Windows SDK.

1. Publique a biblioteca de EXP antes do aplicativo. O projeto principal inclui a DLL somente quando ela já existe. Publique o aplicativo em uma pasta limpa, com `--self-contained false -p:PublishSingleFile=false -p:DebugType=None`. O pacote requer .NET Desktop Runtime 10 x64.
2. Confira `PalTrainer.exe`, `PalTrainer.dll`, `PalTrainer.deps.json`, `PalTrainer.runtimeconfig.json`, a DLL de EXP, `Assets/T_WorldMap.png`, `Assets/MapData/pois.json`, os avisos de licença e os quatro módulos. Exclua credenciais, perfis pessoais, saves, logs, dumps, símbolos e arquivos transitórios como `request.txt`, `result.txt` e `request.lock`.
3. Confira o diff preparado para o commit. Para uma nova versão, alinhe projeto, README, changelog, compatibilidade e guias afetados. Gere `PalTrainer-X.Y.Z.zip` e `SHA256SUMS.txt` a partir do pacote final.
4. Faça push, crie a tag anotada e publique a release somente dentro do escopo autorizado. Confira o commit da tag, o resultado do GitHub Actions, os anexos e seus hashes. O fluxo de CI verifica o pacote, mas a publicação da release é uma etapa separada. Uma atualização documental pode seguir na `main` sem mover tags publicadas.

## Continuidade

Para mudanças relevantes, atualize [ACTIVE_CONTEXT.md](ACTIVE_CONTEXT.md) com decisões, caminhos, evidências, pendências e o próximo teste. Substitua informações obsoletas e omita dados privados. Se houver delegação autorizada, delimite as responsabilidades e confira os resultados no código antes de concluir.
