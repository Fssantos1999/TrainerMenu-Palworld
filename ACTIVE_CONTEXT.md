# TrainerMenu — contexto ativo

## 1.3.91 — alinhamento e carregamento do minimapa

### Diagnóstico e correções

- A textura de Palpagos usa Y do mundo na horizontal e X invertido na vertical. A projeção anterior usava X na horizontal, Y invertido na vertical e uma área menor que a textura. `MinimapSurface` usa os limites calibrados para `T_WorldMap.png` pelo PalMap. As coordenadas de mundo permanecem intactas ao enviar o destino ao jogo.
- A imagem e o catálogo carregam em segundo plano na primeira abertura do minimapa. A pintura usa uma versão reduzida no zoom normal e recorta a textura ampliada. A aba oculta não reconstrói marcadores. A atualização do jogador não reconstrói a lista se os alvos permanecerem iguais.
- A seleção de um nó preserva a posição original como referência. Mudanças de mundo, de nome ou de posição acima da tolerância cancelam a seleção. A viagem rápida oficial valida o mundo de origem e o GUID. O teleporte de um ponto estático valida o mundo da seleção e usa os dados do catálogo.
- Todos os 271 registros da camada histórica `soralite` têm identificador `NightStone`, agora exibido como Areia estelar. Soralita foi adicionada à lista de recursos carregados pelo identificador `SkyIslandOre`.

### Validação e escopo

- Auditoria do JSON local: 10.943 registros de Palpagos dentro da caixa corrigida, contra 9.623 na caixa anterior. As âncoras Plateau of Beginnings e Azure Covenant Tower projetam em (0,685; 0,489) e (0,475; 0,778) da textura, respectivamente.
- Publicação Windows x64 autocontida concluída. O NuGet emitiu NU1900 porque não conseguiu consultar a base online. ZIP local conferido com executável 1.3.91, ponte de EXP, textura e catálogo.
- A Árvore do Mundo tem 154 registros identificados separadamente e não usa a textura nem a transformação de Palpagos.
- A posição de cada objeto, a altitude de chegada e o tempo de abertura ainda precisam ser medidos no jogo. Pontos catalogados são referências e podem representar spawns ou entradas, não a posição atual de um ator.
- Alterações locais, sem commit ou push.
