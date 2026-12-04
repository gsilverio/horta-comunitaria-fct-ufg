import { Star } from 'lucide-react'

/** Estrela de favorito: botão próprio, fora do link/botão da espécie, com estado anunciado por aria-pressed. */
export function FavoriteButton({ name, favorite, busy, toggle, className = '' }: { name: string; favorite: boolean; busy: boolean; toggle: () => void; className?: string }) {
  return <button type="button" className={`favorite-toggle ${className}`} aria-pressed={favorite} aria-label={favorite ? `Remover ${name} dos favoritos` : `Favoritar ${name}`} title={favorite ? 'Remover dos favoritos' : 'Favoritar'} disabled={busy} aria-busy={busy} onClick={toggle}>
    <Star aria-hidden="true" className="size-4" fill={favorite ? 'currentColor' : 'none'} />
  </button>
}
