# TrainerMenu — Palworld

**Código-fonte 1.5.3 · Palworld Steam build 27199634 · Windows x64 · Mundo solo**

[Baixar o executável anterior (1.4.12-preview)](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.4.12-preview) · [Compatibilidade por recurso](COMPATIBILIDADE.md) · [Compilar localmente](#compilar-e-publicar)

Trainer externo para **Palworld no Windows**, com interface Windows Forms e ferramentas para o personagem, inventário, Pals, exploração e mapa. O repositório contém o código-fonte e os assets necessários para compilar o aplicativo.

A versão 1.5.3 padroniza as telas do trainer e inclui filtros de raridade, favoritos, histórico e kits personalizados. Use Ctrl+F para buscar no inventário ou no mapa. Para executar a 1.5.3, compile os projetos conforme as instruções abaixo.

> **Escopo:** o perfil incluído é para Palworld **Steam build 27199634** e uso em **mundo solo**. As funções dependem de estruturas internas dessa versão. Não há suporte declarado para multiplayer, outras versões, outras plataformas ou servidores dedicados.

O projeto é um trabalho de fãs, não oficial e sem afiliação ou endosso da Pocketpair.

## O que o Trainer oferece

### Personagem e progressão

- Stamina infinita, invulnerabilidade, velocidade, pulo alto, saciedade e limite de peso.
- Recuperação de vida e fome do personagem.
- Multiplicadores de EXP separados para o personagem e para os Pals da equipe.
- Edição dos saldos de pontos de tecnologia e tecnologia antiga.

### Construção, fabricação e inventário

- Construção sem materiais, construção instantânea e opção **Ignorar sobreposição** para o posicionamento de peças.
- Fabricação sem ingredientes e fabricação instantânea.
- Captura garantida em alvos válidos.
- Busca e seleção de itens por categoria para adicionar ou remover do inventário.

### Exploração e ESP

- Revelar o mapa e mostrar baús, incluindo a opção para ignorar chaves em baús comuns do mundo aberto.
- ESP de recursos com filtro por tipo: carvão, minério de cobre, quartzo, pedra, enxofre, madeira, frutas vermelhas, cogumelos e frutas de habilidade.
- Pal ESP para Pals selvagens, Lucky Pal e Pal Alpha.

### Pals

- Recuperar fome e sanidade dos Pals da equipe e reviver Pals caídos.
- Editar aptidões de trabalho e atributos do Pal, incluindo nível, EXP, potenciais e estrelas do condensador.
- Consultar e substituir habilidades passivas.
- Editar os três ataques ativos e salvar, aplicar ou excluir perfis por Pal. Os perfis ficam em `%LOCALAPPDATA%\TrainerMenu\PalActiveSkillProfiles.json`; alguns ataques podem não ser compatíveis com todas as espécies.

### Mapa e viagem

- Mapa local com zoom, arraste, busca e camadas para locais, colecionáveis, inimigos, NPCs, outros pontos e recursos.
- Filtros para dungeons, viagem rápida, santuários selados, torres, baús, ovos, efígies, frutas de habilidade, cogumelos, anotações, Alphas, alvos de recompensa, mercadores, NPCs, petróleo e recursos.
- Viagem pelos pontos oficiais ativos no jogo.
- Teleporte para pontos do catálogo local e para nós de recursos carregados que passam pela validação do jogo.

O minimapa cobre Palpagos. Destinos oficiais usam a viagem rápida do jogo. Nós carregados são conferidos antes do teleporte. Os pontos do catálogo usam coordenadas de referência, que não confirmam a presença de um objeto dinâmico nem a segurança do terreno.

## Requisitos

### Para executar

- Windows x64.
- Palworld instalado pela Steam, na versão indicada acima.
- Um mundo solo carregado. Abra o jogo antes de conectar o Trainer.
- Permissão para abrir o processo do jogo. Execute o Trainer com o mesmo nível de privilégio do Palworld.

### Para compilar

- .NET 10 SDK para Windows.
- Visual Studio 2022 ou posterior com a carga de trabalho **Desenvolvimento para desktop com C++** para compilar o bridge Native AOT de EXP. [Pré-requisitos do Native AOT para Windows](https://learn.microsoft.com/dotnet/core/deploying/native-aot/).

## Compilar e publicar

Abra o PowerShell na raiz do repositório.

### Aplicativo

```powershell
dotnet restore .\src\TrainerMenu\TrainerMenuPrivate.csproj
dotnet build .\src\TrainerMenu\TrainerMenuPrivate.csproj -c Release
```

Para gerar uma publicação Windows x64 autocontida:

```powershell
dotnet publish .\src\TrainerMenu\TrainerMenuPrivate.csproj -c Release -r win-x64 --self-contained true
```

O resultado fica em `src\TrainerMenu\bin\Release\net10.0-windows\win-x64\publish`. Execute `TrainerMenuPrivate.exe` a partir dessa pasta e mantenha junto dele os arquivos publicados, em especial `Assets\T_WorldMap.png` e `Assets\MapData\pois.json`, usados pelo mapa local.

### Bridge nativo de EXP

O bridge é necessário para a função de multiplicador de EXP. Compile-o antes de publicar o aplicativo para que o projeto principal possa incluí-lo:

```powershell
dotnet publish .\src\TrainerExpBridge\TrainerExpBridge.csproj -c Release
dotnet publish .\src\TrainerMenu\TrainerMenuPrivate.csproj -c Release -r win-x64 --self-contained true
```

O projeto Native AOT grava `TrainerExpBridge_1_4_11.dll` em `src\TrainerExpBridge\bin\x64\Release`. O projeto principal copia esse arquivo para a saída quando ele está disponível. Mantenha a DLL ao lado do executável. O trainer carrega o módulo ao ativar uma taxa acima de 1× ou **Máximo por ganho** em mundo solo.

## Usar

1. Inicie o Palworld pela Steam e carregue um mundo solo.
2. Execute `TrainerMenuPrivate.exe`.
3. Clique em **Conectar ao jogo** e aguarde o Trainer localizar o personagem.
4. Ative os recursos desejados. Leia o estado exibido na tela: o Trainer informa quando o jogo, o personagem ou um destino ainda não estão prontos.
5. Para usar o mapa, abra a seção do minimapa, atualize os destinos do jogo, ajuste as camadas e selecione um marcador. A ação disponível depende do tipo de marcador.

Desconecte o Trainer ou feche-o antes de encerrar ou trocar de mundo. Ao perder a conexão, o aplicativo tenta restaurar valores temporários que acompanhou durante a sessão; isso não substitui um backup do save.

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
| `artifacts/releases` | Pacotes locais de versões anteriores, separados do código-fonte |

## Dados, créditos e licenças

- `Assets/MapData/pois.json` deriva de [Nifrendil/pal-atlas](https://github.com/Nifrendil/pal-atlas), sob a licença MIT incluída em `src/TrainerMenu/Assets/MapData/PAL-ATLAS-LICENSE.txt`. A calibração de `T_WorldMap.png` usa os limites e a orientação de eixos documentados pelo [PalMap](https://github.com/voidpossum/PalMap/blob/main/docs/TECHNICAL.md#coordinates).
- Os nomes de espécies e o catálogo de itens derivados de PalSphere têm condições próprias documentadas em `src/TrainerMenu/Data/Catalogs/PalSpeciesNames-LICENSE.md` e `src/TrainerMenu/Data/Catalogs/PalItemCatalog-LICENSE.md`.
- `src/TrainerMenu/Data/Catalogs/PalWazaCatalog-LICENSE.md` descreve a origem do catálogo de ataques.
- `src/TrainerMenu/Assets/T_WorldMap.png` é uma textura de Palworld. A inclusão no repositório não transfere direitos sobre o jogo ou seus assets; Palworld e seus assets pertencem aos respectivos titulares.
- Os avisos de cada catálogo e asset acompanham o respectivo arquivo. Eles não concedem licença sobre Palworld nem substituem as condições originais dos dados.

## Limitações e suporte

O Trainer usa nomes de processo, estruturas e offsets internos do perfil de jogo. Uma atualização do Palworld pode invalidar esses dados; não force recursos quando o jogo não for reconhecido. Funções de teleporte verificam o destino antes de agir, mas podem falhar se o mundo mudar, o ator descarregar ou o jogo rejeitar a solicitação. Teleporte para coordenadas do catálogo não garante caminho livre nem posição segura em todo o terreno.

Use somente em mundo solo e faça cópia de segurança dos saves antes de usar ferramentas externas que alteram estado do jogo. O projeto não promete compatibilidade futura nem recuperação de save corrompido.

Ao relatar um problema, informe a versão/build do Palworld, a versão do Trainer, a função usada e a mensagem de status ou erro. Não anexe saves ou logs com dados pessoais sem revisar seu conteúdo.

Os nomes em português usam o [PalDB](https://paldb.cc/pt/Items) como referência, com traduções complementares. As raridades seguem os IDs das variantes do [PalSphere](https://palsphere.app), [dados da versão 1.0.5](https://github.com/palsphere/palsphere-data/tree/78033d70029edb10ec4c17f89d55d8c7f79819f4). Para usar ícones locais, coloque arquivos PNG em `Assets/InventoryIcons` com o ID do item como nome, por exemplo `Wood.png`.
