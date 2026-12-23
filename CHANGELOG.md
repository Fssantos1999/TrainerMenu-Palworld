# Changelog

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
