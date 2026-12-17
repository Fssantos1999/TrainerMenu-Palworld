# Compatibilidade — TrainerMenu 1.5.3

## Atualização 1.5.4-preview.8 — 17/12/2026

O mantenedor confirmou a validação em jogo dos recursos e da interface desta versão. As pendências históricas descritas abaixo foram consideradas validadas pelo mantenedor. Essa confirmação manual não amplia o suporte além de Palworld Steam build 27199634, Windows x64, mundo solo.

A versão inclui Ignorar sobreposição atualizado, catálogo com 406 ataques, migração dos perfis anteriores e sincronização automática da IA. Os seis slots de dois Mossandas foram conferidos diretamente. Golpes exclusivos ainda podem exigir animações específicas da espécie.

Para instalar a sincronização, copie ue4ss/TrainerSkillSync para Pal/Binaries/Win64/ue4ss/Mods/TrainerSkillSync, preservando enabled.txt e Scripts/main.lua. Reinicie o jogo ou os mods. Aplique uma combinação para registrar o Pal no acompanhamento automático. Repita após reiniciar os mods ou o mundo.

Na aba Perfis de ataques, use Aplicar ataques para equipar e Reaplicar para repetir a solicitação. Os menus ••• oferecem sugerir, desfazer, editar cópia e excluir. O módulo verifica mudanças aproximadamente a cada 600 ms e atualiza a IA quando necessário.

O código-fonte atual é 1.5.4-preview.8. O executável anteriormente publicado em Releases é 1.5.3. Compile o código atual para usar as melhorias desta atualização. Esta publicação não cria uma nova release binária.

## Referência histórica da versão 1.5.3

Perfil para Palworld Steam build **27199634**, Windows x64, em **mundo solo**. O perfil confere tamanho e timestamp PE do executável e interrompe alterações se a build não corresponder.

As confirmações em jogo abaixo vêm de testes anteriores na mesma build. Na versão 1.5.3, os testes locais cobriram as nove abas, o catálogo e a atualização da tela de EXP com o jogo desconectado.

## Estado dos recursos

| Recurso | Estado da validação |
| --- | --- |
| Stamina, invulnerabilidade, velocidade, pulo, saciedade e peso | Offsets conferidos com o SDK. Mundo solo e jogador local validados pelo perfil. |
| Pontos de tecnologia | Leitura e gravação pelo PlayerState. Confirmado pelo usuário em jogo. |
| Construção sem materiais, construção instantânea, fabricação sem ingredientes e fabricação instantânea | Atualizados com o SDK e o dump UE4SS da build. O usuário confirmou que estão funcionando. |
| Ignorar sobreposição | Bloqueado. Os pontos de código da versão antiga não aparecem na build atual. |
| Inventário: adicionar, remover e definir quantidade | A adição foi confirmada pelo usuário. Remover e definir quantidade ainda precisam de validação em jogo. |
| Catálogo e raridades | Os filtros cobrem 1.384 IDs. As raridades usam os dados do PalSphere 1.0.5 e podem diferir da build instalada. |
| Favoritos, histórico e kits | Filtros e edição de linhas testados localmente. A aplicação de um kit completo no jogo ainda precisa de validação. |
| Viagem rápida oficial | Confirmada pelo usuário em jogo. O minimapa lê a posição do objeto de destino. |
| Teleporte a pontos do catálogo | O mapa associa o ponto ao mundo da seleção. O trainer confere a posição após a chamada e tenta outra altura quando o jogo recusa o destino inicial. Pontos sem altitude ficam disponíveis para consulta. Falta confirmar o deslocamento no jogo. |
| Aptidões de trabalho dos Pals | Confirmadas pelo usuário em jogo. A busca confere a classe e o tamanho dos parâmetros. |
| Multiplicador de EXP | Taxas manuais de até 900.000× nas três opções. O modo Máximo por ganho calcula a taxa para o maior ganho que cabe no limite usado pelo bridge. O jogo aplica seus limites de nível. Falta confirmar o novo modo em jogo. |
| Chance de captura | Confirmadas por leitura as taxas do mundo e as potências dos dez níveis de esfera. O trainer aumenta esses valores temporariamente. Falta confirmar o efeito num arremesso. |
| ESP de baús | Gerenciador, modelo de baú, identificador de instância e tabela de objetos atualizados. A leitura em mundo solo encontrou baús comuns fechados. |
| Baús sem chaves | Confirmadas as três entradas de chave comum no gerenciador atual. O trainer restaura os requisitos ao desligar a opção. Falta confirmar a abertura no jogo. |
| Outros recursos dinâmicos | Usam o perfil e o registry atual quando aplicável. Cada recurso ainda precisa de confirmação individual em jogo. |

## Notas sobre EXP

Se o trainer identificar um interceptador de EXP de outra sessão, salve e reinicie o Palworld antes de usar a opção. Desconectar e reconectar na mesma instância do trainer pode reaproveitar a comunicação com o bridge já carregado.

O bridge agora identifica o banco de EXP pelo campo `PalGameInstance.ExpDatabase`, conferido no SDK e no processo do jogo. A checagem anterior apontava para o banco de personagens e podia descartar ganhos antes de aplicar a taxa. Falta confirmar o ganho de uma captura com a nova DLL.

## Evidências desta atualização

- O UE4SS identificou `GUObjectArray` em `Palworld-Win64-Shipping.exe + 0x9193D40`. A leitura ao vivo validou 328.707 objetos em seis blocos.
- Inventário e viagem rápida consultavam um RVA antigo (`0x9520980`). Agora ambos usam `GameObjectRegistry.TryGetRegistry`, que confere a build PE e valida o ponteiro, a contagem e a quantidade de blocos antes de ler objetos.
- O scanner de aptidões de trabalho também consultava o RVA antigo; agora usa o mesmo helper centralizado.
- O UE4SS `UE4SS_ObjectDump.txt` da instalação contém os índices FName atuais de 63.027 nomes base. O trainer usa essa tabela como alternativa somente quando o perfil PE 27199634 corresponde. Isso permite resolver classes e funções estáticas mesmo se a leitura do NamePool falhar.
- O inventário resolve os IDs pelo NamePool do processo. A auditoria confirmou `SFBow` e 1.371 outros IDs do catálogo na tabela do jogo. Em seguida o usuário confirmou a adição dentro do jogo.
- A leitura ao vivo confirmou as duas funções usadas pela viagem rápida e as três funções usadas pelas aptidões, incluindo seus donos e tamanhos dos parâmetros.
- O SDK atual confirma os offsets `PalItemSlot.SlotIndex +0x118`, `ContainerId +0x11C`, `ItemId +0x12C`, `StackCount +0x154`, `PalItemContainer.ItemSlotArray +0x70` e `PalContainerBase.ID +0x38`.
- O SDK confirma `CountItemNum64` (16 bytes), `AddItem_ServerInternal` (22 bytes), `TryGetContainerFromStaticItemID` (17 bytes), `RequestDispose_ToServer` (40 bytes) e `RequestFastTravel_ToServer` (16 bytes). Os buffers do trainer correspondem a esses tamanhos e campos.
- A viagem rápida usa `LocationId +0x70` e `FastTravelPointID +0x84` em `PalLocationPointFastTravel`; a leitura e a chamada usam os layouts do SDK.

## Limites

A versão 1.5.3 compilou em Release sem avisos ou erros. A navegação e os filtros foram testados localmente. A aplicação de kits e a interface com o jogo conectado ainda precisam de validação.
