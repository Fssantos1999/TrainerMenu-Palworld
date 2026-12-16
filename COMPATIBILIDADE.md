# Compatibilidade — TrainerMenu 1.4.12-preview

Perfil para Palworld Steam build **27199634**, Windows x64, em **mundo solo**. O perfil confere tamanho e timestamp PE do executável e interrompe alterações se a build não corresponder.

## Estado dos recursos

| Recurso | Estado nesta prévia |
| --- | --- |
| Stamina, invulnerabilidade, velocidade, pulo, saciedade e peso | Offsets conferidos com o SDK; mundo solo e jogador local validados pelo perfil. |
| Pontos de tecnologia | Leitura e gravação pelo PlayerState; confirmado pelo usuário em jogo. |
| Construção sem materiais, construção instantânea, fabricação sem ingredientes e fabricação instantânea | Atualizados com o SDK e o dump UE4SS da build; usuário confirmou que estão funcionando. |
| Ignorar sobreposição | Bloqueado. Os pontos de código da versão antiga não aparecem na build atual. |
| Inventário: adicionar, remover e definir quantidade | A adição foi confirmada pelo usuário. Remover e definir quantidade ainda precisam de validação em jogo. |
| Viagem rápida oficial | Confirmada pelo usuário em jogo. O minimapa lê a posição do objeto de destino. |
| Teleporte a pontos do catálogo | O mapa associa o ponto ao mundo da seleção. O trainer confere a posição após a chamada e tenta outra altura quando o jogo recusa o destino inicial. Pontos sem altitude ficam disponíveis para consulta. Falta confirmar o deslocamento no jogo. |
| Aptidões de trabalho dos Pals | Confirmadas pelo usuário em jogo. A busca confere a classe e o tamanho dos parâmetros. |
| Multiplicador de EXP | Taxas manuais de até 900.000× nas três opções. O modo Máximo por ganho calcula a taxa para o maior ganho que cabe no limite usado pelo bridge. O jogo aplica seus limites de nível. Falta confirmar o novo modo em jogo. |
| Chance de captura | Confirmadas por leitura as taxas do mundo e as potências dos dez níveis de esfera. O trainer aumenta esses valores temporariamente. Falta confirmar o efeito num arremesso. |
| ESP de baús | Gerenciador, modelo de baú, identificador de instância e tabela de objetos atualizados. A leitura em mundo solo encontrou baús comuns fechados. |
| Baús sem chaves | Confirmadas as três entradas de chave comum no gerenciador atual. O trainer restaura os requisitos ao desligar a opção. Falta confirmar a abertura no jogo. |
| Outros recursos dinâmicos | Usam o perfil e o registry atual quando aplicável; cada recurso ainda precisa de confirmação individual em jogo. |

## Notas sobre EXP

Se o trainer identificar um interceptador de EXP de outra sessão, salve e reinicie o Palworld antes de usar a opção. Desconectar e reconectar na mesma instância do trainer pode reaproveitar a comunicação com o bridge já carregado.

O bridge agora identifica o banco de EXP pelo campo `PalGameInstance.ExpDatabase`, conferido no SDK e no processo do jogo. A checagem anterior apontava para o banco de personagens e podia descartar ganhos antes de aplicar a taxa. Falta confirmar o ganho de uma captura com a nova DLL.
## Evidências desta atualização

- O UE4SS identificou `GUObjectArray` em `Palworld-Win64-Shipping.exe + 0x9193D40`; a leitura ao vivo validou 328.707 objetos em seis blocos.
- Inventário e viagem rápida consultavam um RVA antigo (`0x9520980`). Agora ambos usam `GameObjectRegistry.TryGetRegistry`, que confere a build PE e valida o ponteiro, a contagem e a quantidade de blocos antes de ler objetos.
- O scanner de aptidões de trabalho também consultava o RVA antigo; agora usa o mesmo helper centralizado.
- O UE4SS `UE4SS_ObjectDump.txt` da instalação contém os índices FName atuais de 63.027 nomes base. A prévia usa essa tabela como fallback somente quando o perfil PE 27199634 corresponde; isso permite resolver classes e funções estáticas mesmo se a leitura do NamePool falhar.
- O inventário resolve os IDs pelo NamePool do processo. A auditoria confirmou `SFBow` e 1.371 outros IDs do catálogo na tabela do jogo. Em seguida o usuário confirmou a adição dentro do jogo.
- A leitura ao vivo confirmou as duas funções usadas pela viagem rápida e as três funções usadas pelas aptidões, incluindo seus donos e tamanhos dos parâmetros.
- O SDK atual confirma os offsets `PalItemSlot.SlotIndex +0x118`, `ContainerId +0x11C`, `ItemId +0x12C`, `StackCount +0x154`, `PalItemContainer.ItemSlotArray +0x70` e `PalContainerBase.ID +0x38`.
- O SDK confirma `CountItemNum64` (16 bytes), `AddItem_ServerInternal` (22 bytes), `TryGetContainerFromStaticItemID` (17 bytes), `RequestDispose_ToServer` (40 bytes) e `RequestFastTravel_ToServer` (16 bytes). Os buffers do trainer correspondem a esses tamanhos e campos.
- A viagem rápida usa `LocationId +0x70` e `FastTravelPointID +0x84` em `PalLocationPointFastTravel`; a leitura e a chamada usam os layouts do SDK.

## Limites

A versão foi compilada em Release sem avisos nem erros. O usuário já confirmou em gameplay construção/fabricação e pontos de tecnologia; inventário e viagem rápida ainda precisam ser testados em mundo solo. Ignorar sobreposição continua bloqueado até ser encontrado e validado o ponto de código correto.
