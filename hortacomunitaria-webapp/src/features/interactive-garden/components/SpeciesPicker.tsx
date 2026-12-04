import { Failure } from '../../../components/Feedback'
import { PageNavigator } from '../../../components/PageNavigator'
import type { Species } from '../../cultivation/types/Species'
import { useSpeciesCatalog, useSpeciesImage } from '../hooks/useSpeciesCatalog'
import { FavoriteButton } from '../../cultivation/components/FavoriteButton'
import { useSpeciesFavorites } from '../../cultivation/hooks/useSpeciesFavorites'

const externalUrl = (url: string) => /^https?:\/\//i.test(url) ? url : undefined

function SpeciesSlot({ species, selected, choose, favorite }: { species: Species; selected: boolean; choose: () => void; favorite: React.ReactNode }) {
  const image = useSpeciesImage(species.id, !!species.imageUrl)
  return <li className="relative min-w-0">
    <button type="button" aria-label={`Selecionar ${species.commonName}`} aria-pressed={selected} onClick={choose} className={`group relative !block w-full !border-2 !p-1 !text-left ${selected ? '!border-[#1c4939] !bg-[#dce9bf] !text-horta-forest' : '!border-[#bdcaaa] !bg-[#f9faf3] !text-horta-ink hover:!border-[#78944f]'}`}>
      <span className="relative flex aspect-square items-center justify-center overflow-hidden bg-[#e4ead6]">
        {image.data ? <img className="h-full w-full object-cover" src={`data:${image.data.mimeType};base64,${image.data.base64}`} alt={`Foto ilustrativa de ${species.commonName}`} /> : <span className="text-center font-mono text-[10px] text-horta-muted">{image.loading && species.imageUrl ? 'Carregando…' : image.error ? 'Foto indisponível' : 'Sem foto'}</span>}
        {selected && <span className="absolute right-1 bottom-1 bg-horta-forest px-1.5 py-0.5 text-xs text-white" aria-hidden="true">✓</span>}
      </span>
      <span className="mt-1 block min-h-9 break-words px-1 text-[11px] leading-tight font-semibold">{species.commonName}</span>
    </button>
    <span className="absolute top-2 left-2 z-10">{favorite}</span>
    {image.error && <button type="button" className="secondary mt-1 !min-h-6 !px-1 !py-1 !text-[10px]" onClick={image.retry}>Recarregar foto de {species.commonName}</button>}
    {image.data && <details className="!my-1 text-[10px]"><summary className="!min-h-5 !py-0.5 !text-[10px]">Créditos da foto</summary><p className="mb-1 text-[10px]">Foto ilustrativa da espécie ou do grupo; não identifica a cultivar.</p><p className="mb-1 text-[10px]">{image.data.author} · <a className="underline" href={externalUrl(image.data.licenseUrl)} target="_blank" rel="noreferrer">{image.data.license}</a> · <a className="underline" href={externalUrl(image.data.sourceUrl)} target="_blank" rel="noreferrer">Origem</a></p><p className="mb-1 text-[10px]">{image.data.attribution}</p><p className="mb-1 text-[10px]">{image.data.changes}</p></details>}
  </li>
}

/** Clicar numa espécie já a escolhe e avança; não há botão de confirmação separado. */
export function SpeciesPicker({ selected, choose }: { selected?: Species; choose: (species: Species) => void }) {
  const catalog = useSpeciesCatalog()
  const favorites = useSpeciesFavorites(catalog.retry)
  return <section aria-label="Seleção de espécies do catálogo">
    <span className="font-mono text-[10px] uppercase tracking-widest text-horta-muted">Catálogo de espécies · Embrapa e condimentares da horta</span>
    <h3 className="mt-1 mb-2">Escolha o que plantar</h3>
    <p className="text-xs text-horta-muted">Clique numa espécie para seguir. A variedade e os dados do plantio vêm na próxima etapa. A estrela favorita a espécie: suas favoritas aparecem primeiro.</p>
    {favorites.error && <Failure error={favorites.error} />}
    {catalog.loading && <p role="status">Carregando catálogo…</p>}
    {catalog.error && <Failure error={catalog.error} retry={catalog.retry} />}
    {catalog.data?.items.length === 0 && <p className="notice">Nenhuma espécie ativa no catálogo. Confira a importação dos catálogos nos cadastros da aplicação.</p>}
    {catalog.data && <><ul className="m-0 grid list-none grid-cols-3 gap-2 p-0" aria-label="Espécies disponíveis">{catalog.data.items.map(species => <SpeciesSlot key={species.id} species={species} selected={selected?.id === species.id} choose={() => choose(species)} favorite={<FavoriteButton className="!min-h-7 !w-7" name={species.commonName} favorite={!!species.isFavorite} busy={favorites.busyId === species.id} toggle={() => void favorites.toggle(species)} />} />)}</ul><PageNavigator className="mt-2 border-t border-[#c8d3b6]" data={catalog.data} change={catalog.changePage} label="Páginas do catálogo de espécies" /></>}
    {selected && <div className="mt-4 border-l-4 border-[#78944f] pl-3" role="status"><span className="font-mono text-[10px] uppercase text-horta-muted">Espécie selecionada</span><strong className="block text-sm">{selected.commonName}</strong>{selected.scientificName && <span className="block text-xs italic text-horta-muted">{selected.scientificName}</span>}</div>}
  </section>
}
