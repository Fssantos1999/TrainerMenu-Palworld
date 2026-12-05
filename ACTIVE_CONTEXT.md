# TrainerMenu — contexto ativo

## 1.3.90 — validar posição do minério selecionado

### Objetivo

- Evitar que um marcador antigo do minimapa teletransporte para outro nó após o ator original descarregar do mundo.

### Implementado

- `Source/PalTravelEditor.cs` compara nome e posição do recurso vivo com o snapshot do marcador antes de resolver o teleporte e repete a comparação imediatamente antes da chamada nativa. Diferenças acima de 300 unidades ou mudança de tipo invalidam a seleção e pedem atualização do minimapa.
- `Source/MinimapSurface.cs` limpa a seleção se o mesmo identificador de ator reaparecer com posição distante, em vez de reapontar silenciosamente para o novo destino.
- `Source/TrainerMenuPrivate.csproj` avança o aplicativo para 1.3.90; o bridge Native AOT continua na versão 1.3.67.
- `README.md` identifica a nova versão.

### Diagnóstico

- O minimapa guardava o endereço do ator e o destino do snapshot. No teleporte, o código revalidava classe e mundo, mas usava a posição atual do endereço sem compará-la ao marcador selecionado. Se um nó descarregado fosse substituído no mesmo endereço por outro nó do mesmo tipo, a validação anterior podia aceitar uma posição distante. A validação do snapshot fecha esse caso provável; ainda requer confirmação em gameplay.

### Validação

- Revisão estática do fluxo de leitura, seleção e teleporte.
- `git diff --check` concluído sem erros.
- Build e validação em gameplay não executados para esta correção.

### Próxima ação

- Compilar e validar no mundo solo selecionando um minério conhecido, viajando para outra região e tentando usar um marcador que tenha ficado desatualizado. O Trainer deve impedir o teleporte distante e pedir atualização; após atualizar, o teleporte deve permanecer próximo do nó selecionado.

### Arquivos principais

- `Source/PalTravelEditor.cs`
- `Source/MinimapSurface.cs`
- `Source/WorldEspLocator.cs`
- `Source/MainForm.cs`
