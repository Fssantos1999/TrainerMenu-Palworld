# TrainerMenu — contexto ativo

## 1.3.89 — teleporte para pontos catalogados

### Objetivo

- Ao selecionar um ponto estático do mapa, habilitar a ação “Teleportar para o local”, como o usuário pediu.

### Implementado

- `Source/PalTravelEditor.cs` adiciona `TeleportToMapPoint`, que usa a função `Actor.K2_TeleportTo` localizada no registry do jogo e chama a rotina existente de `ProcessEvent`.
- Antes de teletransportar, exige o executável suportado em mundo solo, posição dentro dos limites do mapa, personagem/root component válido e rotação válida. Confere novamente se o mundo não mudou durante a resolução da função. O jogo também precisa confirmar o resultado da chamada.
- O destino recebe offset vertical de 180 unidades para reduzir a chance de surgir dentro do terreno.
- `Source/TrainerSession.cs` conecta a chamada da tela ao editor de teleporte. `Source/MainForm.cs` habilita o botão para pontos catalogados e mantém as rotas já existentes para fast travel e recursos carregados.
- Pontos do catálogo continuam sem Actor associado; o método teleporta para a posição armazenada e não escreve diretamente na memória de coordenadas do personagem.

### Validação

- `dotnet build Source/TrainerMenuPrivate.csproj -c Release` concluiu com zero avisos e zero erros.
- O usuário confirmou que tudo foi validado em gameplay, incluindo o teleporte para pontos do mapa.

### Limitações

- Requer conexão do Trainer ao personagem e mundo solo suportado.
- Fast travel ativo continua usando a solicitação oficial do jogo. Recursos carregados continuam usando validação do Actor. Pontos estáticos usam a função nativa de teleporte para coordenadas.
- Coordenadas fora dos limites da textura não aparecem no catálogo.

### Arquivos principais

- `Source/PalTravelEditor.cs`
- `Source/TrainerSession.cs`
- `Source/MainForm.cs`
- `Source/MinimapPoiCatalog.cs`
- `Source/MinimapSurface.cs`
