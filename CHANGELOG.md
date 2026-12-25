# Changelog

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
