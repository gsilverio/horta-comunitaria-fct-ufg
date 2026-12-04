# Catálogo de espécies condimentares da horta

Decisão do responsável em 04/12/2026: incluir no catálogo as cinco espécies do levantamento *Sobre as espécies* (manjericão, salsa, orégano, alecrim e alho-social), que serão as principais usadas neste primeiro momento, com todos os recursos visuais das espécies do catálogo Embrapa: foto ilustrativa com créditos, sprites das três fases na panorâmica e prazos visuais quando houver fonte técnica.

## Conteúdo

| Chave (`fct-condimentares:`) | Nome comum | Nome científico | Família | Propagação |
| --- | --- | --- | --- | --- |
| `manjericao` | Manjericão | *Ocimum basilicum* L. | Lamiaceae | Sementes e estaquia de ramos |
| `salsa` | Salsa | *Petroselinum crispum* (Mill.) Fuss | Apiaceae | Sementes, no canteiro ou para mudas |
| `oregano` | Orégano | *Origanum vulgare* L. | Lamiaceae | Sementes ou estaquia |
| `alecrim` | Alecrim | *Salvia rosmarinus* Spenn. (sin. *Rosmarinus officinalis* L.) | Lamiaceae | Sementes ou estaquia de ramos |
| `alho-social` | Alho-social | *Tulbaghia violacea* Harv. | Amaryllidaceae | Sementes e divisão de touceiras |

A descrição de cada espécie resume a evidência regional do levantamento, sem afirmar adaptação ao Cerrado ou desempenho na FCT. **Nenhuma cultivar foi cadastrada**: o levantamento orienta registrar a cultivar só depois de confirmada pelo material adquirido ou recebido. Isso inclui 'Maria Bonita', que é documentada para o Nordeste, e 'Graúda Portuguesa', que é apenas candidata. A origem do material permanece a definir.

Manifesto: [`condimentares-catalog.json`](../../HortaComunitaria.Api/Infrastructure/Persistence/Seeds/Data/condimentares-catalog.json).

## Prazos visuais

Seguem os critérios de [Cultivos no panorama](Cultivos_no_Panorama.md). O crescimento intermediário é metade do prazo de colheita, arredondada. A contagem parte sempre da data de plantio registrada e é uma estimativa, não maturidade confirmada.

| Espécie | Colheita (dias) | Crescimento (dias) | Fonte |
| --- | ---: | ---: | --- |
| Manjericão | 45 | 23 | Jannuzzi et al., *Manejo de corte de manjericão em três épocas de colheitas no Distrito Federal*, Embrapa Recursos Genéticos e Biotecnologia, Boletim de Pesquisa 352, 2019. Ensaio em Brazlândia/DF com colheitas aos 45, 90 e 135 dias após o plantio no campo; foi usado o primeiro corte. |
| Salsa | 65 | 33 | *Catálogo Brasileiro de Hortaliças*, Embrapa Hortaliças/Sebrae, 2010, p. 54: início da colheita entre 60 e 70 dias após o plantio (ponto médio). |
| Orégano | 80 | 40 | Pereira; Santos, *Plantas condimentares: cultivo e utilização*, Embrapa Agroindústria Tropical, Documentos 161, 2013, Tabela 3 (p. 40–41): ciclo de 80 dias no horto da unidade. |
| Alecrim | — | — | A mesma Tabela 3 classifica o ciclo como perene, sem prazo de colheita. |
| Alho-social | — | — | Nenhuma fonte técnica com prazo foi localizada. |

O manjericão usa a fonte do DF por ser a mais próxima das condições da FCT. A Tabela 3 do Documentos 161 indica 60 dias, medidos em Fortaleza. Espécies sem prazo podem ser configuradas depois em **Cultivo → Espécies → Configurar fases visuais**. Cada prazo gravado leva a fonte no motivo da auditoria.

## Imagens

São fotos do Wikimedia Commons obtidas com `tools/catalog/fetch_commons_images.py --catalog condimentares`, que gera o pacote [`condimentares-images.json`](../../HortaComunitaria.Api/Infrastructure/Persistence/Seeds/Data/condimentares-images.json). Valem os mesmos limites, licenças admitidas, metadados e revisão do [Catálogo Embrapa](Catalogo_Embrapa.md). As primeiras escolhas automáticas de manjericão (cultivar roxa 'Cinnamon') e alecrim (sementes de herbário) foram descartadas, e as buscas foram refinadas no manifesto. A revisão visual foi feita em 04/12/2026.

| Espécie | Arquivo Commons | Autor | Licença |
| --- | --- | --- | --- |
| Manjericão | File:Ocimum Basilicum leaf lighted by the left.jpg | BernaBotto | CC BY-SA 4.0 |
| Salsa | File:Petroselinum crispum 003.JPG | H. Zell | CC BY-SA 3.0 |
| Orégano | File:Origanum vulgare - harilik pune.jpg | Ivar Leidus | CC BY-SA 3.0 |
| Alecrim | File:Rosmarinus officinalis in Vieussan.jpg | Christian Ferrer | CC BY 4.0 |
| Alho-social | File:Tulbaghia violacea kz01.jpg | Krzysztof Ziarnek, Kenraiz | CC BY-SA 4.0 |

As fotos são ilustrativas da espécie e não identificam o material plantado.

## Sprites

`tools/catalog/generate_crop_sprites.py` ganhou cinco perfis próprios:

- manjericão: folhas largas opostas e espigas brancas;
- salsa: touceira de folíolos recortados;
- orégano: moita baixa com panículas rosadas;
- alecrim: ramos lenhosos com folhas aciculares e flores azul-claras;
- alho-social: folhas em fita com umbelas lilases.

São três fases por espécie, totalizando 15 SVGs. A fase inicial continua igual à das demais espécies. O manifesto `crop-assets.json` associa as chaves `fct-condimentares:*`, e `cropVisuals.ts` também reconhece os nomes científicos (inclusive o sinônimo *Rosmarinus officinalis*) em cadastros manuais.

## Execução

O comando é explícito, offline e idempotente. Ele não roda no startup nem em migrations, não altera o esquema e exige um Adm ativo, a quem atribui a autoria:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project HortaComunitaria.Api --no-launch-profile -- --seed-condimentares
```

Ao reexecutar, o comando inclui apenas as espécies ausentes. Em 04/12/2026, a pedido do responsável, a carga foi aplicada ao banco local `horta_demo`: foram criadas 5 espécies, e a reexecução não criou nenhuma.

### Cadastros manuais equivalentes

Decisão do responsável em 04/12/2026, depois que a carga em produção encontrou Orégano e Alho-social cadastrados à mão, cada um com um ciclo de cultivo: o cadastro manual equivalente é **incorporado** ao catálogo, em vez de duplicado.

A incorporação só acontece quando o cadastro é único e ativo, tem o mesmo nome comum e tem o mesmo binômio científico ou nenhum nome científico. Na comparação do binômio, a autoria é ignorada: *Origanum vulgare* L. equivale a *Origanum vulgare*.

Quando isso acontece, o cadastro mantém o ID e os vínculos (ciclos, cultivares e favoritas). Ele recebe:

- a chave `fct-condimentares:*`;
- a imagem e a descrição editorial;
- o nome científico do manifesto, se não tinha um;
- os prazos visuais com fonte, só se ainda não tinha prazos configurados.

A versão do cadastro avança, e a mudança entra em `audit_entries` como correção (`Corrected`). O registro guarda os valores anteriores e o motivo da incorporação, atribuído ao primeiro Adm ativo.

A carga inteira continua sendo desfeita até a conciliação manual nestes casos:

- homônimos;
- nome científico divergente;
- cadastro inativo.

O comando informa quantas espécies criou e quantas incorporou.
