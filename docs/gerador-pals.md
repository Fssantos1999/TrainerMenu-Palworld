# Gerador de Pals selvagens · 1.6.2

## Como usar

Abra **Visão geral → Gerador de Pals**. A lista começa em Lamball, nível 10. O campo aceita nomes, IDs internos, elementos com ou sem acento e números da Paldeck. Digitar `005` inclui a variante. Digitar `#005B` seleciona Fuack Ignis. O filtro de elemento considera os dois tipos do Pal. O botão **×** limpa a busca e os filtros.

Com o personagem a pé, NoClip desligado e espaço livre à frente, escolha o nível e clique uma vez em **Gerar Pal**. O encontro é selvagem, a 5 m do personagem. Em caso de demora, confira o local antes de repetir o pedido. Um encontro pode continuar carregado a distância.

Mantenha o personagem parado até a confirmação. Durante a geração, o trainer bloqueia o NoClip e o teleporte. Se você montar ou se afastar antes do envio ao jogo, o módulo interrompe o pedido. Se aparecer a mensagem de intervalo, aguarde dois segundos. O módulo não repete o pedido automaticamente.

Use uma instância do PalTrainer por vez. O arquivo temporário `request.lock` evita que duas instâncias atualizadas sobrescrevam o mesmo pedido. Ao desconectar, o trainer tenta cancelar o pedido pendente. Um Pal já criado pode continuar no mundo, inclusive sem o perfil completo. Em um lote interrompido, confira quantos encontros foram confirmados antes de gerar outros.

## Perfis avançados

![Editor de encontro com o destino ao lado da quantidade e os quatro IVs separados](configurar-encontro.png)

**Local de geração** indica a distância do personagem até o alvo do encontro. O valor de 5 m é fixo. **Ataque à distância** é um potencial individual do Pal, de 0 a 100. Esse campo não altera a posição de geração.

**Aplicar perfil** atualiza a seleção do gerador. Para guardar a combinação, preencha o **Modelo opcional** e escolha **Salvar e aplicar**. Confirme a geração no painel principal.

Com o NoClip desligado e o ciclo do tempo ativo, reinicie os mods após instalar a atualização. Confira `[TrainerWildPal] v8 ready` no console. Na raiz de TrainerWildPal mantenha `species.txt`, `advanced.tsv` e `enabled.txt` ao lado de Scripts.

- **Configurar** permite escolher sexo, 0 a 4 estrelas e quatro IVs de 0 a 100. Natural mantém o valor do jogo. Lucky solicita a marca IsRarePal, independente da passiva Sorte. Alpha usa a forma de campo da espécie selecionada. Escolha apenas um dos dois modos.
- Cada lista preenchida substitui a lista correspondente no Pal recém-gerado. Uma lista vazia mantém as habilidades naturais. O aplicativo filtra ataques exclusivos e bloqueia duplicatas. O módulo confere a identidade, o dono e o grupo antes da alteração e verifica os valores após aplicá-los. Em caso de recusa imediata, tenta restaurar os valores anteriores. Uma falha pode deixar o Pal no mundo. Confira antes de repetir.
- Para dois ou três Pals, o aplicativo aguarda cada confirmação antes do próximo pedido. O primeiro alvo fica à frente e os demais a 36 graus de cada lado. Permaneça parado. Alpha aceita apenas uma unidade. Os encontros podem permanecer carregados a distância.
- A estrela marca um favorito. **Sortear** troca a espécie dentro dos filtros, sem gerar. Trocar a espécie restaura o perfil natural. Para reutilizar um perfil, dê um nome ao aplicar e abra **Biblioteca**. O histórico guarda até 30 pedidos totalmente confirmados. Os dados ficam em `%LOCALAPPDATA%/TrainerMenu/WildPals.json`.
- Os testes de regressão do v8 são offline. A leitura dos campos não confirma efeitos visuais, uso em combate, captura ou persistência. Nenhum recurso de raid ou torre foi liberado.

## Origem e critérios

A conferência da build Steam 27405241 usou o SDK do UE4SS (`EPalTribeID`, `EPalElementType` e `FPalCharacterParameterDatabaseRow`) e as tabelas locais `DT_PalMonsterParameter`, `DT_PalMonsterParameter_Common` e `pt-BR/DT_PalNameText_Common`. As duas tabelas de parâmetros coincidiram nas 773 linhas. A enumeração de tribos por si só não determina se há um personagem utilizável.

O [catálogo](../src/TrainerMenu/Data/Catalogs/WildPalCatalog.tsv) pertence ao gerador. Os outros editores continuam usando seus catálogos. Nomes e dados de Palworld pertencem à Pocketpair.

| Grupo | Critério |
| --- | --- |
| Disponíveis | 288 entradas numeradas e 9 criaturas de evento com registro próprio. Todas têm nome, classe e espécie correspondentes e estão fora das formas de chefe. |
| Variantes | 84 entradas com o sufixo B na Paldeck. |
| Lendários | 6 entradas com a passiva nativa Legend. Frostallion Noct também aparece em Variantes. |
| Chefes | Consulta de 288 formas Alfa, 9 de torre, 5 de raid e 4 encontros especiais. Quando há espécie base, o número exibido é o dela. Não inclui partes de corpo nem cópias de dificuldade. |
| Indisponíveis | 26 entradas sem confirmação suficiente para gerar. |

Os filtros se sobrepõem. As formas comuns de espécies com chefes continuam disponíveis. Os nomes de linha do jogo são preservados nos pedidos. A comparação com o FName retornado pelo motor ignora diferenças de caixa, como `BluePlatypus` e `Blueplatypus`.

## Investigação dos 19 identificadores ausentes

| Situação na build | Identificadores |
| --- | --- |
| Sem linha de personagem nem referência de tribo na tabela | Owl, ZENITH_01 |
| Nome provisório en_text, ZukanIndex −1 e CombiRank 9999 | BeardedDragon, PinkKangaroo, WaterLizard, GrassDragon, DarkMutant |
| Sem nome em português, ZukanIndex −1 e CombiRank 9999 | KingCrab, IceVeilDragon, FrozenBear, BlueWoolRabbit, MonochromeMushroom, MedjedBird, RockCheetah, ArmorWoodlouse, MexicanSalamander, LeafBird, CuteOrca, SnakeQueen |

Outros sete IDs estavam liberados na 1.6.0 apesar de ZukanIndex −1 e CombiRank 9999. StrawHatCat, CandleWitch e VolcanicTurtle tinham o mesmo nome genérico. Monkey_Ice e ElecSnail_Fire não tinham nome localizado. BlackFurDragon e ElecLion têm os nomes Dragostrophe e Boltmane, mas não têm número na Paldeck. Esses registros ficam em **Indisponíveis**. Onde falta o nome, a interface mostra o ID técnico.

## Validação

Execute `dotnet run --project tools/UiSmoke/UiSmoke.csproj -c Release` e `lua tools/WildPalSmoke.lua` na raiz do projeto. O segundo teste usa Lua 5.4 e objetos simulados. Os testes verificam a concordância entre catálogo e módulo, filtros, exclusões e confirmações simuladas. Não comprovam a geração de cada espécie no jogo. Ao trocar de build, confira novamente as tabelas antes de liberar novos IDs.
