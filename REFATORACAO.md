# Refatoração — PalTrainer 1.5.5-preview.5

Esta versão consolida a refatoração estrutural iniciada após a preview.2. O inventário em REVISAO-ESTRUTURAL.md cobre os 62 arquivos C# e 509 métodos de src por análise sintática. Isso não equivale a uma auditoria manual linha a linha nem a uma validação de gameplay.

## Alterações

- MainForm dividido em parciais de atributos, experiência, inventário, mapa, tema, viagem e aptidões. Os 46 métodos movidos tiveram seus tokens preservados.
- Controles FeatureSwitch, PremiumButton, RoundedPanel e GraphicsExtensions em arquivos próprios. Campos e ordem de inicialização preservados.
- TrainerSession dividido em coordenação de inventário, Pals e viagem, mantendo ciclo de conexão e restauração no arquivo principal.
- Validação de mundo solo e identificação dos Pals compartilhadas, preservando as verificações específicas dos chamadores.
- Resolução idêntica das funções de vida, saciedade e stamina centralizada em OwnedFunctionResolver. Mantidos os critérios de classe proprietária, leitura, índices e rejeição de funções ambíguas.
- Apresentação dos snapshots e resultados dos ataques consolidada.

Não foram alterados o perfil de compatibilidade, offsets, assinaturas, operações de memória, protocolos de EXP, catálogos nem scripts de sincronização. As demais implementações foram mantidas onde não havia uma simplificação com equivalência demonstrável. Redução de linhas não foi usada como justificativa para remover validações.

## Validação executada

- Análise sintática de todos os arquivos C# de src.
- Compilação Release do aplicativo: sem erros.
- Publicação Native AOT da DLL de EXP: concluída.
- Teste reproduzível de construção e navegação das nove abas.
- Migração dos IDs legados de habilidades, idempotência da migração, seleção válida e rejeição de habilidades duplicadas ou inválidas.
- Publicação do aplicativo e conferência dos arquivos obrigatórios do pacote.

Execute o teste da interface no Windows com:

    dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release

O teste não conecta ao jogo nem aplica alterações em memória. Não verifica visualmente todos os estados, assets ou escalas de DPI. A compilação exibiu NU1900 porque a consulta de vulnerabilidades do NuGet estava indisponível.

## Pacote para teste

PalTrainer-1.5.5-preview.5 é uma distribuição dependente do .NET Desktop Runtime 10 x64. Inclui executável, DLL de EXP, assets e ue4ss/Mods/TrainerSkillSync.

Ainda requer regressão no jogo: conexão/desconexão e restauração, personagem, construção, captura, baús, EXP, inventário, Pals e teleporte. Teste também favoritos, histórico, kits e perfis já salvos. O pacote anterior foi preservado. Não foi publicada uma release no GitHub nesta etapa.
