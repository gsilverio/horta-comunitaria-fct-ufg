import { linkTo } from '../../../routes/routes'
import { useCallback, useState } from 'react'
import { useRemote } from '../../../hooks/useRemote'
import { Failure } from '../../../components/Feedback'
import { formatDate } from '../../../services/dates'
import { formatNumber } from '../../irrigation/formValues'
import { compostDeliveryApi } from '../services/compostDeliveryApi'
import type { CompostOrigin } from '../../../types/enums'

interface Source { origin: Extract<CompostOrigin, 'HarvestLoss' | 'DryingDiscard'>; id: string }

/**
 * Bloco "Compostagem" do detalhe da colheita ou do lote de secagem: saldo confirmado pela API,
 * atalho para destinar o saldo e as destinações válidas já feitas a partir desta origem.
 */
export function CompostDestinations({ garden, source, active, available, delivered, unavailableReason }: { garden: string; source: Source; active: boolean; available: number | null; delivered: number | null; unavailableReason: string }) {
  const [revision, setRevision] = useState(0)
  const filter: Record<string, string> = source.origin === 'HarvestLoss' ? { harvestId: source.id } : { dryingLotId: source.id }
  const load = useCallback((signal: AbortSignal) => compostDeliveryApi.bySource(garden, source.origin === 'HarvestLoss' ? { harvestId: source.id } : { dryingLotId: source.id }, signal), [garden, source.origin, source.id])
  const result = useRemote(`${garden}/${source.origin}/${source.id}/${revision}`, load)
  const create = linkTo(garden, 'producao/compostagem', 'novo', new URLSearchParams({ origin: source.origin, ...filter, ...(available !== null && available > 0 ? { massKg: String(available) } : {}) }))
  return <>
    {active && <section className="next-step"><h3>Destinar à compostagem</h3>
      {available === null ? <p>{unavailableReason}</p>
        : available > 0 ? <><p>Saldo disponível: <strong>{formatNumber(available)} kg</strong>{delivered ? ` (${formatNumber(delivered)} kg já destinados)` : ''}. Informe a massa efetivamente levada à composteira.</p><a className="action-link" href={create}>Registrar destinação</a></>
        : <p>Sem saldo disponível: {formatNumber(delivered ?? 0)} kg já destinados à compostagem.</p>}
    </section>}
    {result.loading && <p role="status">Carregando destinações à compostagem…</p>}
    {result.error && <Failure error={result.error} retry={() => setRevision(x => x + 1)} />}
    {result.data && <section className="cycle-record-group" aria-label="Destinações à compostagem">
      <header><h3>Destinações à compostagem <span>({result.data.length})</span></h3></header>
      {result.data.length === 0 ? <p className="cycle-record-empty">Nenhuma destinação válida desta origem.</p> : <ul>
        {result.data.map(item => <li key={item.id}><a href={linkTo(garden, 'producao/compostagem', item.id)}>
          <strong>{formatNumber(item.massKg)} kg</strong>
          <span>{formatDate(item.deliveredOn)}{item.notes ? ` · ${item.notes}` : ''}</span>
        </a></li>)}
      </ul>}
    </section>}
  </>
}
