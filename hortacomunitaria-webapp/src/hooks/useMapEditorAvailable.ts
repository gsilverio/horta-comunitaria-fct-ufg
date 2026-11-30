import { useSyncExternalStore } from 'react'

/**
 * Telas sem o editor do mapa: estreitas, ou baixas e de toque (celular deitado). Decisão de 30/11/2026: o mapa
 * interativo é configurado só no computador/tablet; no celular, a horta é mantida pelas telas de cadastro.
 */
export const compactMapQuery = '(max-width: 767.98px), (pointer: coarse) and (max-height: 500px)'

export const isMapEditorAvailable = () => !window.matchMedia(compactMapQuery).matches

function subscribe(change: () => void) {
  const media = window.matchMedia(compactMapQuery)
  media.addEventListener('change', change)
  return () => media.removeEventListener('change', change)
}

/** Acompanha a tela atual (ex.: ao girar o aparelho). */
export function useMapEditorAvailable() {
  return useSyncExternalStore(subscribe, isMapEditorAvailable)
}
