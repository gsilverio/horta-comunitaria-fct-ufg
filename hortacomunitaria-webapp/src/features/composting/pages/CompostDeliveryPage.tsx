import type { AppRoute } from '../../../routes/routes'
import { goToSame } from '../../../routes/navigation'
import { linkTo, samePage } from '../../../routes/routes'
import { useCallback } from "react"
import { RecordList } from "../../../components/RecordList"
import { RecordDetail } from "../../../components/RecordDetail"
import { RecordRow } from '../../../components/RecordRow'
import { Facts, Field, SelectField } from "../../../components/Fields"
import { Failure } from "../../../components/Feedback"
import { useRecord } from "../../../hooks/useRecord"
import { useRemote } from "../../../hooks/useRemote"
import { useLookups } from "../../../hooks/useLookups"
import { useListFilters } from "../../../hooks/useListFilters"
import { enumLabels } from "../../../services/labels"
import { choiceLabel } from '../../../services/lookups'
import { formatDate } from "../../../services/dates"
import { formatNumber, formatInstant } from "../../irrigation/formValues"
import { compostDeliveryApi } from "../services/compostDeliveryApi"
import { compostOrigins } from "../types/CompostDelivery"
import type { CompostDelivery } from "../types/CompostDelivery"
import { CompostDeliveryForm } from "../components/CompostDeliveryForm"

export function CompostDeliveryPage({ route, saved }: { route: AppRoute; saved: (message: string) => void }) {
  if (route.id === "novo") return <CompostDeliveryForm garden={route.garden} saved={record => { saved("Registro salvo. Recarregando dados confirmados."); goToSame(route, record.id, route.search) }} cancel={() => goToSame(route, '', route.search)} />
  if (route.id) return <CompostDeliveryDetail route={route} saved={saved} />
  return <CompostDeliveryList route={route} />
}

function CompostDeliveryList({ route }: { route: AppRoute }) {
  const filters = useListFilters(route, ['from', 'to', 'validity', 'origin'], true)
  const { from, to, validity, origin } = filters.values
  const load = useCallback((signal: AbortSignal) => compostDeliveryApi.list(route.garden, { page: filters.page, pageSize: 10, from: from || undefined, to: to || undefined, validity: validity || undefined, origin: origin || undefined }, signal), [filters.page, from, to, validity, origin, route.garden])
  const result = useRemote(JSON.stringify({ page: filters.page, from, to, validity, origin }) + "/" + filters.revision, load)
  return <RecordList title="Compostagem" hint="Material levado à composteira, pela data da destinação. Corrija com motivo e preserve o histórico." create={() => goToSame(route, "novo", route.search)} apply={filters.apply} loading={result.loading} error={filters.error ?? result.error} retry={filters.retry} data={result.data} page={filters.changePage} filters={<>
    <Field name="from" label="De" required type="date" value={filters.draft.from} change={value => filters.change("from", value)} error={filters.error} />
    <Field name="to" label="Até" required type="date" value={filters.draft.to} change={value => filters.change("to", value)} error={filters.error} />
    <SelectField name="validity" label="Validade" value={filters.draft.validity} change={value => filters.change("validity", value)} options={[{ id: 'Valid', label: enumLabels['Valid'] }, { id: 'Invalid', label: enumLabels['Invalid'] }]} />
    <SelectField name="origin" label="Origem" value={filters.draft.origin} change={value => filters.change("origin", value)} options={compostOrigins.map(id => ({ id, label: enumLabels[id] }))} />
  </>}>
    {result.data?.items.map(item => <RecordRow key={item.id} href={samePage(route, item.id, route.search)} title={enumLabels[item.origin]} description={[formatDate(item.deliveredOn), item.notes].filter(Boolean).join(' · ')} meta={<strong className="text-sm">{formatNumber(item.massKg)} kg</strong>} status={item.validity === "Invalid" ? enumLabels[item.validity] : undefined} statusTone="invalid" />)}
  </RecordList>
}

function CompostDeliveryDetail({ route, saved }: { route: AppRoute; saved: (message: string) => void }) {
  const get = useCallback((signal: AbortSignal) => compostDeliveryApi.get(route.garden, route.id, signal), [route.id, route.garden])
  const audit = useCallback((page: number, signal: AbortSignal) => compostDeliveryApi.history(route.garden, route.id, page, signal), [route.id, route.garden])
  const state = useRecord<CompostDelivery>(route.id, get, audit, (version, reason) => compostDeliveryApi.deactivate(route.garden, route.id, version, reason), () => saved("Alteração confirmada."))
  const record = state.detail.data
  const options = useLookups(route.garden, ['harvest', 'dryingLot', 'participant'])
  const back = () => goToSame(route, route.id, new URLSearchParams(route.search))
  if (route.action === 'editar' && record) return <CompostDeliveryForm garden={route.garden} original={record} saved={next => { saved("Registro salvo. Dados e indicadores serão recarregados."); goToSame(route, next.id, new URLSearchParams(route.search)); state.refresh() }} cancel={back} />
  const description = record && [formatDate(record.deliveredOn), `${formatNumber(record.massKg)} kg`].join(' · ')
  const facts = record && <>{options.error && <Failure error={options.error} retry={options.retry} />}<Facts items={[
    { label: 'Origem', value: enumLabels[record.origin] },
    ...(record.harvestId ? [{ label: 'Colheita de origem', value: <a className="underline" href={linkTo(route.garden, 'producao/colheitas', record.harvestId)}>{choiceLabel(options.data?.harvest, record.harvestId) ?? 'Colheita'}</a> }] : []),
    ...(record.dryingLotId ? [{ label: 'Lote de secagem', value: <a className="underline" href={linkTo(route.garden, 'producao/secagens', record.dryingLotId)}>{choiceLabel(options.data?.dryingLot, record.dryingLotId) ?? 'Lote de secagem'}</a> }] : []),
    { label: 'Data da destinação', value: formatDate(record.deliveredOn) },
    { label: 'Massa levada à composteira', value: `${formatNumber(record.massKg)} kg` },
    { label: 'Responsável pelo trabalho', value: record.responsibleParticipantId ? <a className="underline" href={linkTo(route.garden, 'participantes', record.responsibleParticipantId)}>{choiceLabel(options.data?.participant, record.responsibleParticipantId) ?? 'Participante'}</a> : 'Não informado' },
    { label: 'Observações', value: record.notes || 'Não informado' },
    { label: 'Incluído em', value: formatInstant(record.recordedAt) },
  ]} /></>
  return <RecordDetail state={state} eyebrow="Compostagem" title={record ? enumLabels[record.origin] : 'Destinação à compostagem'} description={description} version={record?.version ?? 0} active={record?.validity === "Valid"} catalog={false}
    back={() => goToSame(route, '', new URLSearchParams(route.search))} edit={() => goToSame(route, route.id, new URLSearchParams(route.search), 'editar')}
    items={facts ? [{ label: 'Dados da destinação', value: facts }] : []} />
}
