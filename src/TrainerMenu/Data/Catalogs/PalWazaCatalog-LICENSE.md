# Referência do catálogo de ataques

`PalWazaCatalog.tsv` contém valores e identificadores do enum `EPalWazaID`,
extraídos do dump UE4SS local da build Steam 27199634. A coluna legacyId preserva a associação por nome dos perfis anteriores. O trainer
usa esses dados para exibir os ataques presentes em `EquipWaza`. Palworld e os
nomes relacionados pertencem à Pocketpair, Inc.; este projeto não é oficial nem
afiliado à Pocketpair.

Os 406 IDs foram conferidos com o enum do SDK local. Na build Steam 27405241,
a coluna `availability` registra a comparação entre `DT_WazaDataTable`
e as chaves `ACTION_SKILL_` de `DT_SkillNameText` em português do Brasil.
Somente `ok` permite selecionar, salvar ou aplicar o golpe. Os demais IDs
continuam disponíveis para leitura de perfis e ataques já equipados.

| Valor | Critério | Quantidade |
| --- | --- | ---: |
| ok | Dados ativos e nome disponível | 342 |
| missing | Sem linha de combate | 8 |
| disabled | Linha com `DisabledData` ativo | 9 |
| no-key | Sem chave de nome correspondente | 45 |
| placeholder | Texto literal `pt-BR_Text` em Throw e Scratch | 2 |

Revalidar a coluna ao mudar de build. A presença do nome não garante
compatibilidade de um ataque exclusivo com outra espécie.
