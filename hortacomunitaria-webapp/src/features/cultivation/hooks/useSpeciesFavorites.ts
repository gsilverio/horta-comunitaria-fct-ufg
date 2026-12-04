import { useRef, useState } from 'react'
import { apiFailure } from '../../../services/http'
import { invalidateCatalogs } from '../../../services/lookups'
import type { ApiFailure } from '../../../types/api'
import { speciesApi } from '../services/SpeciesApi'
import type { Species } from '../types/Species'

/**
 * Marca e desmarca espécies favoritas da pessoa autenticada. A lista só muda depois da confirmação do servidor:
 * `changed` recarrega a consulta, que devolve as favoritas primeiro. Os seletores em cache também são renovados.
 */
export function useSpeciesFavorites(changed: () => void) {
  const [busyId, setBusyId] = useState<string>(), [error, setError] = useState<ApiFailure>()
  const sending = useRef(false)
  async function toggle(species: Species) {
    if (sending.current) return
    sending.current = true; setBusyId(species.id); setError(undefined)
    try {
      if (species.isFavorite) await speciesApi.unfavorite(species.id)
      else await speciesApi.favorite(species.id)
      invalidateCatalogs(); changed()
    } catch (failure) { setError(apiFailure(failure)) }
    finally { sending.current = false; setBusyId(undefined) }
  }
  return { toggle, busyId, error }
}
