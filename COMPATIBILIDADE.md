# Compatibilidade — PalTrainer 1.6.2

Windows x64, Palworld v1.1.1.106792, Steam build 27405241, mundo solo.

## Gerador de Pals

| Recurso | Suporte na 1.6.2 |
| --- | --- |
| Geração simples | 288 entradas numeradas e 9 criaturas de evento |
| Perfis personalizados | 288 entradas numeradas. Requerem TrainerWildPal v8 com `advanced.tsv` |
| Alpha | Uma unidade, usando a forma de campo da espécie base |
| Torres, raids e registros incompletos | Apenas consulta |
| Distância | Alvo de 5 m. A confirmação aceita de 4,75 a 5,25 m no plano horizontal |

Ao atualizar da 1.6.0, substitua o módulo do gerador pelo do ZIP e confira `[TrainerWildPal] v8 ready` no log do UE4SS. A verificação de arquivos do pacote inclui `species.txt` e `advanced.tsv`.

A suíte Lua simula a seleção de 297 IDs disponíveis, a recusa de 332 registros de consulta e a interrupção de pedidos. Esses testes não comprovam os efeitos visuais de Lucky, o uso das habilidades em combate, a captura ou a persistência após recarregar o mundo. Consulte o [guia do gerador](docs/gerador-pals.md).

## Perfil do executável

O aplicativo e o bridge de EXP usam o timestamp PE 0x6B20E3DB e SizeOfImage 0x9C95000. A seleção do perfil permanece restrita ao executável correspondente.

## Minimap e teleporte

Marcadores do catálogo com Z igual a zero são tratados como pontos sem altitude cadastrada. O botão de teleporte permanece disponível quando o jogador, o mundo e a sessão atendem às verificações existentes.

Nesses pontos, o editor usa a altura atual do personagem como referência e mantém as tentativas de ajuste de altura. A operação continua verificando mundo solo, identidade do personagem e posição após a chamada.

Não há consulta automática ao terreno. Uma chamada confirmada não garante chegada sobre o solo, e o personagem pode aparecer acima ou abaixo dele. Coordenadas com altitude cadastrada mantêm o tratamento anterior.

## Verificações realizadas

- Reconhecimento do executável e resolução de GWorld na nova build.
- Leitura de 333.586 objetos no registro durante a sessão analisada.
- Comparação dos dumps sem mudanças nos offsets das propriedades compartilhadas.
- Conferência dos quatro pontos de código de sobreposição e de tabelas virtuais utilizadas pelo projeto.
- Recompilação do bridge nativo de EXP.
- Compilação da aplicação sem erros.

A aplicação local apresentou NU1900 por indisponibilidade da auditoria NuGet. A execução dos recursos e o teleporte sem altitude ainda precisam de validação em gameplay nesta build. As verificações estruturais não substituem esses testes.

## Dark Amber

A suíte WinForms percorre as nove abas e verifica os filtros de inventário, a migração de perfis e a ordem de foco no editor de encontros. O editor foi conferido a 96 DPI, com larguras de 470 a 696 px. As escalas nativas de 125% e 150% e a regressão completa em jogo permanecem pendentes.

## Instalação

Extraia o ZIP completo. A distribuição exige .NET Desktop Runtime 10 x64. Mantenha a DLL de EXP e os assets junto de PalTrainer.exe.

Com o jogo fechado, copie as quatro pastas de `ue4ss/Mods` do pacote para `Pal/Binaries/Win64/ue4ss/Mods` na instalação do jogo. Preserve os demais mods. O UE4SS é instalado separadamente.

Favoritos, kits e perfis permanecem em %LOCALAPPDATA%/TrainerMenu.

## Módulos da versão 1.6.0

- TrainerNoClip v3 controla o voo. A interface e a renovação de sessão foram verificadas offline. O limite de 50× não foi validado em todos os terrenos.
- TrainerWildPal v6 exige o novo formato de pedido. Atualize o aplicativo e o módulo juntos. O teste do v5 confirmou um Lamball selvagem nível 10, mas o painel indicou tempo esgotado. O v6 passou em simulação com grupo válido e inválido. A confirmação no jogo, a distância inicial do Pal e o descarregamento do encontro seguem pendentes.
- Os perfis antigos continuam legíveis. Golpes indisponíveis precisam ser substituídos para aplicar o perfil. A passiva Sorte usa o ID Rare.
