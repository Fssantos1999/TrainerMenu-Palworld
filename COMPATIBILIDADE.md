# Compatibilidade — PalTrainer 1.5.4-preview.10

Windows x64, Palworld Steam build 27199634, mundo solo.

Esta versão adota o nome PalTrainer no projeto, na interface e no executável. Inclui o refinamento visual da aba de ataques. Os caminhos dos dados locais continuam em %LOCALAPPDATA%/TrainerMenu, preservando favoritos, kits e perfis.

## Recursos e dependências

- Construção com sobreposição, catálogo com 406 ataques e perfis com migração dos IDs anteriores.
- Sincronização automática pelo módulo UE4SS TrainerSkillSync. Copie a pasta incluída em ue4ss/Mods para a pasta de mods do jogo e reinicie o jogo ou os mods.
- Aplique uma combinação para registrar o Pal no acompanhamento. Repita após reiniciar os mods ou o mundo.
- Golpes exclusivos podem depender da espécie e de suas animações.
- EXP usa TrainerExpBridge_1_4_11.dll, cujo nome foi preservado.
- Esta distribuição exige .NET Desktop Runtime 10 x64.

## Verificações

Os recursos da versão 1.5.4-preview.8 foram validados manualmente em jogo. A revisão visual posterior foi inspecionada com o jogo desconectado. A renomeação foi compilada sem erros e os catálogos incorporados foram conferidos. Esta versão renomeada ainda não foi testada em gameplay.

A compilação local apresentou NU1900 por indisponibilidade da consulta de auditoria ao NuGet. A publicação não amplia o suporte para outras builds ou multiplayer.
