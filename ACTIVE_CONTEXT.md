# TrainerMenu — contexto ativo

## Estado atual

- Versão do Trainer: 1.3.98. O usuário confirmou em gameplay que “Ignorar sobreposição” está funcionando.
- A reorganização foi concluída e o projeto principal compilou após a mudança. O build em Release terminou com 0 erros; NU1900 apareceu porque o ambiente não acessou o índice do NuGet.

## Estrutura do repositório

- `src/TrainerMenu/UI`: janela principal, controles e inicialização.
- `src/TrainerMenu/Core`: sessão, acesso à memória, perfil/registro do jogo e integração com bridges.
- `src/TrainerMenu/Features`: recursos agrupados por domínio (`Building`, `Crafting`, `Inventory`, `Map`, `Pals`, `Player`, `World`).
- `src/TrainerMenu/Data/Catalogs`: catálogos, carregadores e licenças.
- `src/TrainerMenu/Assets`: textura e dados do mapa.
- `src/TrainerExpBridge`: projeto Native AOT para o bridge de EXP.
- `artifacts/releases`: pacotes locais antigos, ignorados pelo Git.

O projeto principal mantém nomes explícitos para os recursos embutidos dos catálogos, para que os carregadores não dependam do novo caminho físico.

## Validação

- As pastas e arquivos foram movidos e as referências do projeto e da documentação foram atualizadas.
- `dotnet build .\src\TrainerMenu\TrainerMenuPrivate.csproj -c Release --no-restore`: sucesso, 0 erros; NU1900 por indisponibilidade de `api.nuget.org`.
- Os caminhos de projeto, bridge e publicação foram atualizados para a nova estrutura.
- Não houve alteração intencional na lógica das funções do Trainer.
