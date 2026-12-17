# TrainerMenu — Palworld

## Atualização 1.5.4-preview.8 — 17/12/2026

O mantenedor confirmou a validação em jogo dos recursos e da interface desta versão. As pendências históricas descritas abaixo foram consideradas validadas pelo mantenedor. Essa confirmação manual não amplia o suporte além de Palworld Steam build 27199634, Windows x64, mundo solo.

A versão inclui Ignorar sobreposição atualizado, catálogo com 406 ataques, migração dos perfis anteriores e sincronização automática da IA. Os seis slots de dois Mossandas foram conferidos diretamente. Golpes exclusivos ainda podem exigir animações específicas da espécie.

Para instalar a sincronização, copie ue4ss/TrainerSkillSync para Pal/Binaries/Win64/ue4ss/Mods/TrainerSkillSync, preservando enabled.txt e Scripts/main.lua. Reinicie o jogo ou os mods. Aplique uma combinação para registrar o Pal no acompanhamento automático. Repita após reiniciar os mods ou o mundo.

Na aba Perfis de ataques, use Aplicar ataques para equipar e Reaplicar para repetir a solicitação. Os menus ••• oferecem sugerir, desfazer, editar cópia e excluir. O módulo verifica mudanças aproximadamente a cada 600 ms e atualiza a IA quando necessário.

O código-fonte atual é 1.5.4-preview.8. O executável anteriormente publicado em Releases é 1.5.3. Compile o código atual para usar as melhorias desta atualização. Esta publicação não cria uma nova release binária.

## Referência histórica da versão 1.5.3

**Versão 1.5.3 · Palworld Steam build 27199634 · Windows x64 · Mundo solo**

[Baixar TrainerMenu 1.5.3](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.5.3) · [Compatibilidade por recurso](COMPATIBILIDADE.md) · [Compilar localmente](#compilar-e-publicar)

O TrainerMenu é um aplicativo Windows Forms para gerenciar o personagem, os Pals e o inventário em mundos solo de Palworld. É um projeto de fãs sem afiliação com a Pocketpair.

> **Baixe a versão 1.5.3 em Releases**, extraia o ZIP inteiro e execute o trainer. O pacote exige o .NET Desktop Runtime 10 x64. A publicação está marcada como prévia enquanto as validações em jogo indicadas em COMPATIBILIDADE.md estão pendentes.

## Primeiros passos

1. Faça uma cópia do save e carregue um mundo solo na build Steam 27199634.
2. Abra `TrainerMenuPrivate.exe` na pasta de publicação. Mantenha a pasta `Assets` e a DLL de EXP junto ao executável.
3. Clique em **Conectar ao jogo** e aguarde o indicador **Conectado**. Se o perfil recusar a build, consulte a [tabela de compatibilidade](COMPATIBILIDADE.md).
4. Desconecte o trainer antes de sair do mundo ou trocar de personagem.

## Inventário e kits

O catálogo reúne 1.384 itens. Use **Ctrl+F** para pesquisar pelo nome em português, pelo nome em inglês ou pelo ID interno. A busca aceita palavras sem acentos. **Limpar filtros** restaura a lista completa.

| Controle | Como usar |
| --- | --- |
| Favoritar | Marque a estrela no item e selecione **Favoritos** na lista de filtros. |
| Histórico | Consulte os 20 últimos itens distintos adicionados com sucesso, em ordem do mais recente. |
| Raridade | Filtre pela raridade do ID catalogado. O filtro só altera a lista exibida. |
| Quantidades rápidas | Escolha 1, 10, 50, 100 ou 999 para preencher a quantidade. Confira a operação antes de aplicar. |
| Definir total | Informe a quantidade final desejada. Por exemplo, para passar de 8 para 10, use **Definir total** com 10 ou **Adicionar** com 2. |

### Criar e aplicar um kit

1. Abra **Meus kits**, selecione **Novo kit** e dê um nome à combinação.
2. Escolha um item, ajuste a quantidade e clique em **Incluir / atualizar**. Repetir o mesmo item substitui a quantidade daquela linha.
3. Use **Retirar do kit** para excluir uma linha da lista. Clique em **Salvar kit** para reutilizar a combinação.
4. Com o personagem conectado, confira a lista e clique em **Adicionar ao inventário**. Confirme o total.

**Se uma adição falhar**, a aplicação para. Os itens já adicionados permanecem na mochila. A lista de trabalho mostra o que ficou pendente. Confira o inventário antes de tentar novamente, pois reabrir o kit salvo recupera a lista completa.

### Arquivos locais

| Caminho | Conteúdo |
| --- | --- |
| `%LOCALAPPDATA%\TrainerMenu\Inventory.json` | Favoritos, histórico e kits |
| `%LOCALAPPDATA%\TrainerMenu\PalActiveSkillProfiles.json` | Perfis de ataques por Pal |
| `Assets\InventoryIcons\<ID>.png` | Ícone opcional ao lado do executável. Por exemplo, use `Assets\InventoryIcons\Wood.png` e reinicie o trainer. Na ausência da imagem, aparece o símbolo da categoria. |

## Recursos por área

### Personagem e progressão

- Stamina infinita, invulnerabilidade, velocidade, pulo alto, saciedade e limite de peso.
- Recuperação de vida e fome do personagem.
- A taxa individual de EXP do personagem ou da equipe tem prioridade sobre a geral. **Máximo por ganho** respeita os limites do jogo.
- Edição dos saldos de pontos de tecnologia e tecnologia antiga.

### Construção e fabricação

- Construção sem materiais e construção instantânea. **Ignorar sobreposição** está bloqueado nesta build.
- Fabricação sem ingredientes e fabricação instantânea.

### Exploração e ESP

- Revelar o mapa e mostrar baús, incluindo a opção para ignorar chaves em baús comuns do mundo aberto.
- ESP com filtros para carvão, minério de cobre, quartzo, pedra, enxofre, madeira, frutas vermelhas, cogumelos e frutas de habilidade.
- Pal ESP para Pals selvagens, Lucky Pal e Pal Alpha.

### Pals

- Ajuste temporário da chance de captura. O efeito em um arremesso ainda precisa de validação.
- Recuperar fome e sanidade dos Pals da equipe e reviver Pals caídos.
- Editar aptidões de trabalho e atributos do Pal, incluindo nível, EXP, potenciais e estrelas do condensador.
- Consultar e substituir habilidades passivas.
- Editar os três ataques ativos e salvar, aplicar ou excluir perfis por Pal. Alguns ataques podem não ser compatíveis com todas as espécies.

### Mapa e viagem

| Ação | Controle |
| --- | --- |
| Pesquisar no mapa | **Ctrl+F** e nome do ponto, recurso ou Pal |
| Aproximar ou mover | Roda do mouse ou arraste com o botão esquerdo |
| Alternar entre pontos próximos | Clique novamente no mesmo local |
| Limpar a seleção | Botão direito |
| Localizar o jogador ou o ponto selecionado | **Meu local** ou **Ver destino** |
| Recuperar a visão geral | **Ajustar mapa** |

Em **Viagem rápida**, atualize a lista para consultar destinos oficiais. No **Mapa do mundo**, ative uma camada e selecione um marcador. Os pontos do catálogo representam coordenadas de referência e podem estar distantes de objetos dinâmicos. Pontos sem altitude ficam disponíveis apenas para consulta. A distância exibida é horizontal.

## Compilar e publicar

Use Windows x64, o SDK do .NET 10 e o Visual Studio com a carga de trabalho **Desenvolvimento para desktop com C++** para compilar o módulo Native AOT. [Pré-requisitos do Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)

Abra o PowerShell na raiz do repositório. Publique primeiro o módulo de EXP para que a aplicação inclua a DLL. Estes comandos seguem o [workflow de Windows x64](.github/workflows/windows.yml).

```powershell
dotnet publish .\src\TrainerExpBridge\TrainerExpBridge.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o módulo de EXP." }
dotnet publish .\src\TrainerMenu\TrainerMenuPrivate.csproj -c Release -r win-x64 --self-contained true -o .\artifacts\windows-x64
```

A publicação autocontida fica em `artifacts\windows-x64`. Confirme a presença de `TrainerMenuPrivate.exe`, `TrainerExpBridge_1_4_11.dll`, `Assets\T_WorldMap.png` e `Assets\MapData\pois.json`. A versão 1.5.3 usa o módulo de EXP 1.4.11.

## Estrutura do código

| Caminho | Responsabilidade |
| --- | --- |
| `src/TrainerMenu/UI` | Janela principal, telas, controles e inicialização |
| `src/TrainerMenu/Core` | Sessão, memória do processo, perfil do jogo e bridges |
| `src/TrainerMenu/Features` | Recursos agrupados por construção, fabricação, inventário, mapa, Pals, personagem e mundo |
| `src/TrainerMenu/Data/Catalogs` | Catálogos TSV, carregadores e licenças dos dados |
| `src/TrainerMenu/Assets` | Textura do mapa, pontos locais e avisos de licença |
| `src/TrainerMenu/TrainerMenuPrivate.csproj` | Projeto Windows Forms principal |
| `src/TrainerExpBridge` | Projeto e código do bridge Native AOT de EXP |
| `artifacts/windows-x64` | Saída local dos comandos de publicação acima |

## Dados, créditos e licenças

- `Assets/MapData/pois.json` deriva de [Nifrendil/pal-atlas](https://github.com/Nifrendil/pal-atlas), sob a licença MIT incluída em `src/TrainerMenu/Assets/MapData/PAL-ATLAS-LICENSE.txt`. A calibração de `T_WorldMap.png` usa os limites e a orientação de eixos documentados pelo [PalMap](https://github.com/voidpossum/PalMap/blob/main/docs/TECHNICAL.md#coordinates).
- Os nomes em português usam o [PalDB](https://paldb.cc/pt/Items) como referência, com traduções complementares. As raridades seguem os IDs das variantes do [PalSphere](https://palsphere.app), [dados da versão 1.0.5](https://github.com/palsphere/palsphere-data/tree/78033d70029edb10ec4c17f89d55d8c7f79819f4).
- Os nomes de espécies e o catálogo de itens derivados de PalSphere têm condições próprias documentadas em `src/TrainerMenu/Data/Catalogs/PalSpeciesNames-LICENSE.md` e `src/TrainerMenu/Data/Catalogs/PalItemCatalog-LICENSE.md`.
- `src/TrainerMenu/Data/Catalogs/PalWazaCatalog-LICENSE.md` descreve a origem do catálogo de ataques.
- `src/TrainerMenu/Assets/T_WorldMap.png` é uma textura de Palworld. A inclusão no repositório não transfere direitos sobre o jogo ou seus assets; Palworld e seus assets pertencem aos respectivos titulares.
- Os avisos de cada catálogo e asset acompanham o respectivo arquivo. Eles não concedem licença sobre Palworld nem substituem as condições originais dos dados.

## Limitações e suporte

O trainer depende das estruturas internas da build indicada. Se uma atualização impedir o reconhecimento do jogo, aguarde um perfil compatível. Funções de teleporte verificam o destino antes de agir, mas podem falhar se o mundo mudar, o ator descarregar ou o jogo rejeitar a solicitação. Teleporte para coordenadas do catálogo não garante caminho livre nem posição segura em todo o terreno.

Use somente em mundo solo e faça cópia de segurança dos saves antes de usar ferramentas externas que alteram estado do jogo. O projeto não promete compatibilidade futura nem recuperação de save corrompido.

Ao relatar um problema, informe a versão/build do Palworld, a versão do Trainer, a função usada e a mensagem de status ou erro. Não anexe saves ou logs com dados pessoais sem revisar seu conteúdo.
