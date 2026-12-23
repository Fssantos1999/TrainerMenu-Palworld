# Changelog

## 1.5.5-preview.2

- Atualiza o perfil para Palworld v1.1.1.106792, Steam build 27405241.
- Atualiza a identificação do executável no aplicativo e no bridge de EXP.
- Libera o teleporte a marcadores sem altitude cadastrada.
- Usa a altura atual do personagem como referência quando Z é zero, preservando as verificações de mundo, jogador e confirmação de chegada.
- Mantém o módulo de sincronização de ataques no pacote.

O teleporte sem altitude não detecta o solo automaticamente. A validação desta atualização cobre reconhecimento e leitura das estruturas; os recursos ainda precisam de testes em gameplay.
