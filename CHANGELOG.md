# Changelog

## [1.7.1](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.7.1) — Nomes das bases na Palbox

- O nome provisório em japonês agora aparece como **Base 1**, **Base 2** e assim por diante. Os nomes personalizados do jogo são preservados.
- Use **Listar bases**, selecione uma base e clique em **Renomear**. O nome local aceita até 40 caracteres. Para restaurar o padrão, apague o texto e clique em **Salvar**.
- O PalTrainer guarda o nome pelo identificador da base em `%LOCALAPPDATA%/TrainerMenu/BaseNames`. A edição vale apenas para o trainer.

## [1.7.0](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.7.0) — PalTrainer em WPF

- Interface Dark Amber em WPF nas 12 abas, incluindo o minimapa, a sobreposição e os diálogos. O NoClip ganhou um cartão próprio.
- Gerenciador dos cinco módulos UE4SS, Palbox Manager, viagens às bases e atalhos configuráveis.
- A aba Segurança mostra informações do pacote. A central de atualizações verifica o SHA-256, cria um backup e oferece a opção **Atualizar e reiniciar**.
- Correções de saciedade, peso ilimitado, seleção de ataques e atualização de listas. A aba Árvore do Mundo mostra os destinos internos.

**Instalação** — Windows x64, .NET Desktop Runtime 10 x64 e Palworld Steam build 27405241 em mundo solo. Para migrar do ZIP público 1.6.2, extraia o pacote completo em uma nova pasta e abra PalTrainer.exe. As preferências ficam em `%LOCALAPPDATA%/TrainerMenu`. Com o jogo fechado, confira os módulos em **Módulos**.

**Integridade** — Compare o SHA-256 do ZIP com o arquivo SHA256SUMS.txt. O trainer acessa a memória do jogo e usa módulos UE4SS. Essas operações podem gerar alertas de antivírus.

## [1.6.2](https://github.com/Fssantos1999/TrainerMenu-Palworld/releases/tag/v1.6.2) — Gerador de Pals e interface Dark Amber

Esta versão reúne as alterações desde a [1.6.0](https://github.com/Fssantos1999/TrainerMenu-Palworld/compare/v1.6.0...v1.6.2), incluindo a revisão de catálogo da 1.6.1, que não teve pacote público separado.

### Novidades

- Perfis com sexo, estrelas, IVs, até quatro passivas e três ataques. Lucky e Alpha são experimentais.
- Até três encontros por pedido, com confirmação individual e interrupção na primeira falha. Alpha é limitado a um Pal.
- Pesquisa por nome, ID, elemento ou número da Paldeck. Favoritos, sorteio filtrado, modelos locais e histórico dos últimos 30 pedidos confirmados.

### Melhorias

- A Visão geral usa colunas independentes. Com dois painéis por linha e sem filtros, o gerador fica abaixo de Progressão.
- O editor agrupa atributos, destino, IVs e habilidades. A indicação de 5 m fica junto da quantidade. Os rótulos distinguem o ataque à distância do ataque corpo a corpo.
- Rodapé fixo, ícones nos títulos, navegação por teclado e ajustes de espaçamento no inventário, na equipe, no horário e no mapa.

### Correções

- Anubis, Sekhmet e Suzaku voltam a exibir o nome. A confirmação do jogo aceita diferenças de maiúsculas e minúsculas no identificador da espécie.
- O módulo verifica o personagem, o mundo solo e a condição de movimento antes do envio. Durante o pedido, o trainer bloqueia o NoClip e o teleporte.
- O gerador descarta respostas antigas, avisa sobre o intervalo entre pedidos e impede que duas instâncias atualizadas gravem ao mesmo tempo.

### Atualização da 1.6.0

Instale o **TrainerWildPal v8** do ZIP com `species.txt` e `advanced.tsv`. O catálogo passou de 304 para 297 opções. Sete registros incompletos agora ficam apenas para consulta. O [guia do gerador](docs/gerador-pals.md) detalha a análise desses registros e dos outros 19 identificadores investigados.

## 1.6.0 — NoClip e encontros selvagens

### Novidades

- NoClip em mundo solo. Use PgUp e PgDn para mudar de altura e segure Shift para ativar o turbo de 1× a 50×. O padrão é 2×.
- Gerador experimental de Pals selvagens com 304 espécies no catálogo, nível configurável e alvo a 5 m à frente. Gera um encontro no mundo, sem inserir o Pal na Palbox.

### Melhorias

- O catálogo mantém 406 IDs para leitura e oferece 342 ataques selecionáveis. Use **Editar cópia** para substituir golpes indisponíveis em perfis antigos.
- O mapa suspende a atualização durante viagens. A sessão trata a perda do personagem e o encerramento do processo.

### Correções

- A edição de passivas valida os identificadores na tabela do jogo. A passiva Sorte mantém o ID interno Rare.
- Os seletores de golpes excluem entradas sem nome válido, incluindo os textos provisórios pt-BR_Text.
- O gerador aguarda um grupo válido antes de solicitar o encontro.

### Compatibilidade

O módulo TrainerWildPal v6 exige o aplicativo atualizado. O encontro ainda pode permanecer carregado longe do jogador.

## 1.6.0-preview.9 — Correção dos seletores editáveis

- Corrige o fundo branco e o texto sobreposto nos campos de ataques e passivas do Dark Amber.
- Preserva a edição nativa do Windows, a seleção pelo teclado e o preenchimento automático.
- Adiciona ao UiSmoke uma verificação visual de contraste após alternar os golpes dos três campos. Defina ATTACK_PREVIEW com o caminho de um PNG para executar essa verificação.
- Mantém o bridge de EXP, o TrainerSkillSync e o TrainerWorldTime da versão anterior.

## 1.6.0-preview.8 — Dark Amber

- Aplica o tema grafite e âmbar às nove abas, com seletores uniformes e suporte a busca nos campos editáveis.
- Adiciona consulta de horário, ajuste por hora, dia e noite conforme o mundo, pausa e retomada do ciclo.
- Atualiza o TrainerSkillSync para solicitar golpes equipados após o ataque comum, respeitando alvo e recarga. Golpes exclusivos continuam sujeitos às restrições da espécie.
- Inclui testes dos seletores, dos filtros de 1.384 itens e da edição de perfis.

## 1.6.0-preview.2

- Remove o gerador experimental e sua dependência de instalação.
- Permite reaplicar o perfil equipado e acompanha o retorno da IA sem bloquear a janela.
- Preserva o perfil selecionado na atualização da mesma equipe e corrige o desfazer após edição inválida.
- Resolve IDs antigos antes de validar o catálogo atual e evita redesenhar a aba quando a conexão não mudou.

## 1.5.5-preview.5

- Separa MainForm e TrainerSession em arquivos parciais por recurso.
- Extrai os controles visuais para arquivos próprios.
- Compartilha as validações de mundo solo, identificação dos Pals e resolução das funções de vida e stamina.
- Consolida a apresentação e o tratamento de resultados dos ataques.
- Adiciona teste reproduzível de navegação das nove abas, migração de perfis e validação da seleção de habilidades.

Compilação Release e teste de interface aprovados. Sem alterações no perfil de compatibilidade, offsets, protocolos de EXP ou módulo Lua. Regressão em gameplay pendente. NU1900 indica indisponibilidade da consulta de vulnerabilidades do NuGet.

## 1.5.5-preview.2

- Atualiza o perfil para Palworld v1.1.1.106792, Steam build 27405241.
- Atualiza a identificação do executável no aplicativo e no bridge de EXP.
- Libera o teleporte a marcadores sem altitude cadastrada.
- Usa a altura atual do personagem como referência quando Z é zero, preservando as verificações de mundo, jogador e confirmação de chegada.
- Mantém o módulo de sincronização de ataques no pacote.

O teleporte sem altitude não detecta o solo automaticamente. A validação desta atualização cobre reconhecimento e leitura das estruturas; os recursos ainda precisam de testes em gameplay.
