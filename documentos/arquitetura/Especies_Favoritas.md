# Espécies favoritas

Pedido do responsável em 04/12/2026: cada pessoa pode favoritar espécies, e as favoritas passam a aparecer no topo das listas.

## Comportamento

- A estrela fica ao lado de cada espécie ativa em **Cultivo → Espécies** e no seletor de espécies do mapa interativo. Clicar de novo desfaz a marcação.
- Cada pessoa tem suas próprias favoritas. Adm e Operador podem favoritar, porque a marcação não altera o catálogo.
- `GET /api/v1/species` passa a ordenar as favoritas da pessoa autenticada primeiro e, dentro de cada grupo, por nome comum e ID. Cada item traz `isFavorite`. Como a ordenação é feita no servidor, as favoritas ficam no topo mesmo com paginação. Os seletores que carregam todas as espécies herdam a mesma ordem.
- A interface só muda depois da confirmação do servidor: a lista é recarregada e os seletores em cache são renovados. Uma falha aparece junto da lista, sem simular a marcação.

## API

- `PUT /api/v1/species/{id}/favorite`: favorita a espécie (204). Espécie inexistente ou inativa: 404. Repetir não muda nada, e marcações simultâneas da mesma pessoa resultam em uma só.
- `DELETE /api/v1/species/{id}/favorite`: remove a marcação (204). Remover uma espécie que não está marcada não muda nada.

## Persistência

A tabela `species_favorites` foi criada pela migration `AddSpeciesFavorites`, gerada pelo EF CLI. Ela tem as colunas `UserId`, `SpeciesId` e `CreatedAt`, com chave primária composta (`UserId`, `SpeciesId`), índice em `SpeciesId` e FKs `Restrict` para `users` e `species`. Usuários e espécies são inativados, nunca excluídos fisicamente.

Por ser uma preferência pessoal, e não fato de campo nem cadastro, a marcação não tem versão nem entrada em `audit_entries`.

Uma espécie favorita que for inativada só continua no topo quando a lista inclui inativas. A marcação é preservada.
