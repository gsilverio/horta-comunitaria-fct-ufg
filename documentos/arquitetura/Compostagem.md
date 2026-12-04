# Compostagem — fase 1

Decisão do responsável em 04/12/2026: registrar o material orgânico levado à composteira, com controle de saldo pela origem. É uma hipótese do protótipo; o aceite da PO e a revisão dos requisitos ainda estão pendentes. O [documento de requisitos](../Documento_Tecnico_Requisitos_Horta.md) continua registrando a compostagem como fora da revisão atual.

## Contexto

A água perdida na secagem evapora e não é material. Por isso, a conta "massa fresca menos massa seca" não pode ser lançada como composto, porque inflaria o controle. O material que de fato vai para a composteira vem de três fontes:

1. A perda conhecida da colheita: massa fresca menos massa aproveitável.
2. O descarte de um lote de secagem concluído, como talos e folhas ruins separados depois da pesagem seca.
3. Resíduos da horta sem fato de origem: poda, limpeza de canteiro e plantas retiradas no fim do ciclo.

## Decisão

Fato manual `CompostDelivery` (tabela `compost_deliveries`, ENUM `compost_origin`), no mesmo padrão dos outros fatos de campo. Tem autoria definida pelo servidor, chave de operação, versão, correção com motivo, invalidação e histórico. Pode ser registrado por Adm e por Operador.

| Origem (`Origin`) | Vínculo obrigatório | Saldo máximo |
|---|---|---|
| `HarvestLoss` | `HarvestId` | fresca − aproveitável da colheita válida; sem aproveitável medida, não há saldo |
| `DryingDiscard` | `DryingLotId` | massa seca do lote válido e concluído; a data não pode ser anterior ao fim da secagem |
| `GardenResidue`, `Other` | nenhum | sem saldo |

- Para criar ou corrigir uma destinação, o sistema bloqueia a horta e a linha da origem (`WriteLocks`) e soma as destinações válidas que já existem. A própria destinação fica fora da soma quando é corrigida. O código de conflito é `composting.insufficient_balance`.
- Uma colheita ou um lote com destinações válidas não pode ser invalidado. A correção também é recusada quando reduz a perda ou a massa seca abaixo do total já destinado, ou quando muda a data de forma a contradizer uma destinação (`record.has_dependents`).
- Os detalhes de colheita e de lote trazem o total destinado e o saldo: `compostedMassKg`/`remainingLossMassKg` e `discardedMassKg`/`remainingDryMassKg`.
- A exclusão física de horta considera as destinações como fatos de campo.

## Rotas

- `/api/v1/gardens/{gardenId}/compost-deliveries`: registrar (POST), listar (GET, com período obrigatório e filtros `validity`, `origin`, `harvestId` e `dryingLotId`), consultar, corrigir (PUT), invalidar (`/invalidation`) e consultar o histórico (`/history`).
- `/api/v1/gardens/{gardenId}/indicators/composting`: soma em kg das destinações válidas pela data da destinação, por origem e por mês. Toda destinação tem massa, então o indicador fica `NoData` ou `Available`.

## Interface

- Produção › Compostagem: lista, detalhe, formulário, correção, invalidação e histórico.
- Detalhes da colheita e do lote de secagem: aba Compostagem com o saldo, um atalho que abre o formulário já preenchido com o saldo e a lista das destinações daquela origem.
- Visão geral › Compostagem: o indicador.

## Fora desta fase

Ficam para depois:

- Pilhas ou lotes da composteira, com revolvimentos e maturação.
- Saída de composto pronto como insumo agrícola.
- Rateio por espécie.
