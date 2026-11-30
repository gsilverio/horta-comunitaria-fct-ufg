import { linkTo } from '../../../routes/routes'

/** Página do mapa em telas sem o editor (ver `useMapEditorAvailable`): orienta para a consulta e os cadastros. */
export function MobileMapNotice({ garden }: { garden: string }) {
  return <section className="panel" aria-labelledby="mobile-map-title">
    <h1 id="mobile-map-title">Mapa da horta</h1>
    <p className="notice" role="status">O editor do mapa está disponível em telas maiores, como tablet ou computador. No celular, o mapa pode ser consultado na visão panorâmica.</p>
    <p>Setores e canteiros podem ser cadastrados e mantidos pelas telas de cadastro, mesmo antes de o terreno ser desenhado.</p>
    <div className="page-actions sm:justify-start">
      <a className="action-link" href={linkTo(garden, 'visao-geral')}>Ver visão panorâmica</a>
      <a className="action-link secondary" href={linkTo(garden, 'horta/setores')}>Setores</a>
      <a className="action-link secondary" href={linkTo(garden, 'horta/canteiros')}>Canteiros</a>
    </div>
  </section>
}
