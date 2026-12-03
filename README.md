# TrainerMenu 1.3.89 — teleporte para pontos do mapa

Esta versão amplia o mapa local baseado na textura `T_WorldMap.png` com camadas filtráveis no estilo WAND: locais, colecionáveis, inimigos, NPCs, outros e recursos. A busca também filtra os nomes dos pontos.

Os filtros incluem dungeons, viagem rápida, santuários, torres, baús, ovos, efígies, frutas de habilidade, Alphas, alvos de recompensa, NPCs, mercadores e minérios. Selecione um marcador catalogado e use **Teleportar para o local** para ir até suas coordenadas. O Trainer chama a função nativa de teleporte do jogo em mundo solo e posiciona o personagem um pouco acima do ponto. Viagem rápida oficial e teleporte para nós carregados validados continuam disponíveis.

O PNG do mapa acompanha o aplicativo em `Assets/T_WorldMap.png`. Os pontos e a licença MIT da base usada estão em `Assets/MapData/`; a fonte é [Nifrendil/pal-atlas](https://github.com/Nifrendil/pal-atlas). A origem dos limites usados para projetar coordenadas é `WorldMapUIData.json` da instalação local de dados do Palworld.

Inclui zoom pela roda do mouse, arraste para mover, ajuste de vista, pesquisa, contagens e filtro de recursos carregados. Pontos fora dos limites da textura ficam ocultos para evitar coordenadas deslocadas. O usuário confirmou a validação do mapa e do teleporte em gameplay.
