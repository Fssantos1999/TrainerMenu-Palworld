# Compatibilidade — PalTrainer 1.6.0

Windows x64, Palworld v1.1.1.106792, Steam build 27405241, mundo solo.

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

A correção da 1.6.0-preview.9 é visual. Não altera os IDs, os perfis salvos ou os módulos do jogo. Na atualização da prévia .8, substitua os arquivos do aplicativo com o trainer fechado. Os módulos da .8 podem ser mantidos.

Os testes de interface cobrem navegação nas nove abas, filtros, seletores editáveis e migração de perfis. O relógio foi testado no mundo solo com pausa, retomada e liberação por perda de conexão. A execução de SeaGush e FlareArrow foi observada no Surfent Terra. Isso não confirma todas as combinações de espécie e golpe. A prévia visual não passou por regressão completa em jogo.

## Instalação

Extraia o ZIP completo. A distribuição exige .NET Desktop Runtime 10 x64. Mantenha a DLL de EXP e os assets junto de PalTrainer.exe.

Para os controles de horário, instale ue4ss/Mods/TrainerWorldTime. Para sincronizar ataques, instale ue4ss/Mods/TrainerSkillSync na pasta de mods do UE4SS do jogo. Reinicie os mods ou o jogo e aplique a combinação para registrar o Pal. Golpes exclusivos podem depender da espécie.

Favoritos, kits e perfis permanecem em %LOCALAPPDATA%/TrainerMenu.

## Módulos da versão 1.6.0

- TrainerNoClip v3 controla o voo. A interface e a renovação de sessão foram verificadas offline. O limite de 50× não foi validado em todos os terrenos.
- TrainerWildPal v6 exige o novo formato de pedido. Atualize o aplicativo e o módulo juntos. O teste do v5 confirmou um Lamball selvagem nível 10, mas o painel indicou tempo esgotado. O v6 passou em simulação com grupo válido e inválido. A confirmação no jogo, a distância inicial do Pal e o descarregamento do encontro seguem pendentes.
- Os perfis antigos continuam legíveis. Golpes indisponíveis precisam ser substituídos para aplicar o perfil. A passiva Sorte usa o ID Rare.
