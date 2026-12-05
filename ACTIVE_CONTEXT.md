# TrainerMenu — contexto ativo

## 1.3.98 — sobreposição na confirmação

- O usuário mostrou a prévia azul acompanhada de recusa após clicar. A leitura do processo confirmou os dois ajustes de prévia da 1.3.97 ativos.
- O fluxo de confirmação chama diretamente a mesma consulta de sobreposição (RVA `0x306B060`) em `0x305ADDD`. Um resultado positivo devolve `FailOverlap` (`0x1C`). A terceira alteração deixa o fluxo seguir para as verificações após a colisão em `0x305AE27`.
- O mesmo controle valida e restaura os três pontos. O usuário confirmou que a opção está funcionando em gameplay.

## 1.3.97 — sobreposição na validação compartilhada

- A tabela de funções refletidas leva de `UPalBuilderComponent::IsEnableBuild` ao verificador de instalação (RVA `0x2DF2280`). A prévia e a tentativa de colocar uma peça chamam esse verificador. Sua validação compartilhada (RVA `0x3061470`) retorna `FailOverlap` (`0x1C`) no RVA `0x3061587` após dois testes da mesma consulta.
- `BuildOverlap` valida o executável Steam 1.0.5.102999, o mundo solo e o contexto de instruções nos dois pontos. Troca um byte de cada teste para seguir a continuação sem sobreposição. Estão preservados o resultado das demais regras e as etapas de validação seguintes.
- A comparação dos contextos com o executável local e a publicação x64 foram concluídas. Ainda falta confirmar a prévia, a colocação e a restauração durante gameplay.

## 1.3.96 — retirada do patch incorreto

- A desmontagem do executável revelou que o endereço da 1.3.95 pertence à rotina TLS do OpenSSL. A leitura do processo em execução confirmou os bytes alterados naquele endereço.
- O recurso de sobreposição e seu código de escrita em páginas executáveis foram removidos. Quem ativou a opção da 1.3.95 deve fechar o Trainer e reiniciar o Palworld para recarregar o código original.
- A opção deve cobrir a sobreposição de todos os tipos de construção em mundo solo. O Telhado de Pedra é um caso de reprodução. No SDK, `UPalBuilderComponent::IsEnableBuild` retorna `EPalMapObjectOperationResult`, que distingue `FailOverlap` dos demais resultados. Ainda falta identificar onde o executável produz esse resultado e confirmar o efeito no posicionamento.
- Publicação autocontida x64 1.3.96 compilada. O aviso NU1900 foi emitido porque o NuGet não conseguiu consultar seu índice online.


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
