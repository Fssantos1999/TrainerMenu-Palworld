# PalTrainer — Palworld

Trainer externo para Palworld, desenvolvido em C# com Windows Forms e .NET 10. Reúne edição de personagem, inventário, construção, exploração e gerenciamento dos Pals em mundos solo.

**Código-fonte 1.5.5-preview.5 · Windows x64 · Palworld Steam build 27405241**

[Compatibilidade](COMPATIBILIDADE.md) · [Releases](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases) · [Reportar problema](https://github.com/Fssantos1999/TrainerMenu-Palworld/issues)

[Baixar PalTrainer 1.5.5-preview.2](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/download/v1.5.5-preview.2/PalTrainer-1.5.5-preview.2.zip). O pacote inclui o executável Windows x64, a DLL de EXP, os assets e o módulo TrainerSkillSync. Consulte as instruções de instalação abaixo.

## Refatoração 1.5.5-preview.5

A interface e a coordenação da sessão foram separadas por recurso. Validações compartilhadas e a resolução das funções de vida e stamina foram centralizadas, preservando os critérios existentes. O perfil do jogo, os offsets e os protocolos de sincronização não foram alterados.

A compilação Release e o teste de navegação das nove abas passaram. A regressão no jogo permanece pendente. Consulte [o relatório de refatoração](REFATORACAO.md) e [o inventário estrutural](REVISAO-ESTRUTURAL.md).

Para executar o teste da interface no Windows:

    dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release

O download acima corresponde à release anterior; esta atualização publica os fontes da preview.5.

## Requisitos

- Windows x64.
- Palworld Steam na build 27405241, com um mundo solo carregado.
- .NET Desktop Runtime 10 x64 para distribuições dependentes do runtime. Publicações autocontidas incluem o runtime.
- UE4SS com o módulo TrainerSkillSync para sincronização automática dos ataques.
- TrainerExpBridge_1_4_11.dll junto ao executável para os recursos de EXP.

O perfil valida o executável antes de habilitar as operações. Atualizações do jogo podem alterar estruturas, funções e assinaturas utilizadas pelo trainer.

## Uso

1. Faça uma cópia do save e carregue o mundo solo.
2. Extraia o pacote completo. Preserve a pasta Assets e a DLL de EXP junto de PalTrainer.exe.
3. Abra o trainer e clique em **Conectar ao jogo**.
4. Aplique o recurso desejado e confira a mensagem de resultado.
5. Desconecte antes de sair do mundo ou trocar de personagem.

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

Use **Ctrl+F** para buscar por nome ou ID. **Adicionar**, **Remover** e **Definir total** são operações distintas. Confira a operação antes de confirmar a quantidade.

Em **Meus kits**, monte uma lista de itens e salve a combinação. Se a aplicação parar por falha, os itens já adicionados permanecem no inventário. Consulte o resultado antes de executar o kit novamente.

### Perfis de ataques

Selecione um Pal, escolha até três golpes distintos e clique em **Aplicar ataques**. **Salvar perfil** guarda a combinação localmente. Os perfis pertencem ao indivíduo selecionado.

Os menus **•••** reúnem sugestão de golpes, desfazer edição, editar cópia e excluir perfil. **Reaplicar** repete a solicitação de atualização da IA com a combinação atual.

O catálogo contém 406 ataques. Os IDs foram alinhados ao dump UE4SS da build suportada. Perfis antigos são convertidos pelo nome original do golpe ao serem carregados. Golpes exclusivos podem depender de animações e comportamentos da espécie, mesmo quando o ID é válido.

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

### Mapa

Use a roda do mouse para zoom, arraste para mover e pressione **Ctrl+F** para pesquisar. O botão direito limpa a seleção. **Ajustar mapa** recupera a visão geral.

Destinos oficiais são consultados no jogo. Marcadores do catálogo são referências de coordenadas e podem não corresponder a objetos carregados naquele momento. Pontos sem altitude permitem teleporte usando a altura atual do personagem como referência. O jogo recebe tentativas de chegada com os ajustes de altura previstos no editor. Não há detecção automática do solo; a chegada pode ficar acima ou abaixo do terreno.

## Compilação

Execute os comandos na raiz do repositório, em Windows x64 com o SDK do .NET 10 instalado.

Para compilar a aplicação:

```powershell
dotnet restore .\src\TrainerMenu\PalTrainer.csproj
dotnet build .\src\TrainerMenu\PalTrainer.csproj -c Release --no-restore
```

O módulo de EXP também é escrito em C# e publicado como biblioteca nativa por Native AOT. Para compilá-lo, instale o Visual Studio com a carga de trabalho **Desenvolvimento para desktop com C++**, incluindo o toolchain e o Windows SDK.

Publique o bridge antes da aplicação. O projeto principal inclui a DLL quando ela existe no diretório de saída esperado.

```powershell
dotnet publish .\src\TrainerExpBridge\TrainerExpBridge.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do bridge de EXP." }

dotnet publish .\src\TrainerMenu\PalTrainer.csproj -c Release -r win-x64 --self-contained true -o .\artifacts\windows-x64
if ($LASTEXITCODE -ne 0) { throw "Falha na publicação do trainer." }

New-Item -ItemType Directory -Force .\artifacts\windows-x64\ue4ss\Mods | Out-Null
Copy-Item .\ue4ss\TrainerSkillSync .\artifacts\windows-x64\ue4ss\Mods -Recurse -Force
```

Confira a presença do executável, da DLL de EXP, de Assets/T_WorldMap.png, de Assets/MapData/pois.json e do módulo Lua no pacote. A publicação do projeto C# não instala o módulo na pasta do jogo.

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
| ue4ss/TrainerSkillSync | Sincronização dos ataques na thread do jogo |

A interface delega as operações à sessão e aos editores de cada recurso. As operações de memória verificam o perfil e as condições exigidas pelo recurso. A sincronização de ataques combina a edição externa em C# com a notificação pelo UE4SS.

## Dados locais

| Caminho | Conteúdo |
| --- | --- |
| %LOCALAPPDATA%/TrainerMenu/Inventory.json | Favoritos, histórico e kits |
| %LOCALAPPDATA%/TrainerMenu/PalActiveSkillProfiles.json | Perfis de ataques por Pal |
| Assets/InventoryIcons/ID.png | Ícones de itens ao lado do executável |
| ue4ss/Mods/TrainerSkillSync/request.txt | Solicitação transitória de sincronização na pasta do jogo |

Na ausência de um ícone, a interface usa o símbolo da categoria.

## Compatibilidade e diagnóstico

O suporte é restrito à build indicada e a mundos solo. O reconhecimento da build e a leitura das estruturas foram conferidos nesse ambiente. A execução dos recursos nesta atualização ainda requer validação em gameplay. O estado dos recursos e os limites estão em [COMPATIBILIDADE.md](COMPATIBILIDADE.md).

Ao abrir uma issue, informe a versão do trainer, a build do jogo, o recurso utilizado, os passos para reproduzir e a mensagem apresentada. Para problemas nos ataques, inclua a espécie, os golpes selecionados e se o Pal estava invocado. Revise os logs antes de anexá-los.

## Dados e créditos

- Os pontos do mapa derivam de pal-atlas. A licença está em [PAL-ATLAS-LICENSE.txt](src/TrainerMenu/Assets/MapData/PAL-ATLAS-LICENSE.txt).
- Os nomes em português usam PalDB como referência. Dados do catálogo e das raridades derivam de PalSphere.
- Consulte os avisos dos [itens](src/TrainerMenu/Data/Catalogs/PalItemCatalog-LICENSE.md), das [espécies](src/TrainerMenu/Data/Catalogs/PalSpeciesNames-LICENSE.md) e dos [ataques](src/TrainerMenu/Data/Catalogs/PalWazaCatalog-LICENSE.md).
- Palworld, seus nomes e assets pertencem aos respectivos titulares. Este é um projeto independente, sem afiliação com a Pocketpair.

O nome público passou a ser PalTrainer. Os dados locais continuam em %LOCALAPPDATA%/TrainerMenu para preservar favoritos, kits e perfis. Os nomes internos do bridge e do módulo UE4SS foram mantidos.



<img width="1306" height="873" alt="image" src="https://github.com/user-attachments/assets/9299dc3a-ec61-435c-8a75-7fbf4d922524" />


<img width="1318" height="871" alt="image" src="https://github.com/user-attachments/assets/353481f2-a9c1-4ab4-b56a-ebc291d7a136" />


<img width="1321" height="866" alt="image" src="https://github.com/user-attachments/assets/aea9a96c-1f59-4e57-a71e-d9e8d50e31b8" />
