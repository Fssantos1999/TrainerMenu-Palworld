# Diagnóstico UE4SS para construção e fabricação

O mod lê nomes, endereços e propriedades refletidas. Não altera o jogo.

O log recente mostra que o probe foi reiniciado depois de o mundo já estar aberto. Esta versão executa uma coleta ao carregar e registra também hooks para a próxima carga de mundo e reinício do jogador. Você pode pressionar F8 para gerar outra coleta.

Instalação esperada:
`ue4ss\Mods\TrainerAddressProbe\Scripts\main.lua`

Confirme `TrainerAddressProbe : 1` em `ue4ss\Mods\mods.txt`. Depois use Restart All Mods no debugger, ou reinicie o jogo. Na aba Console, procure as linhas `[TrainerAddressProbe]`. Pressione F8 e envie o bloco entre `runtime probe` e `probe complete`.
