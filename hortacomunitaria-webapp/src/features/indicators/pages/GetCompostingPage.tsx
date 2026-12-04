import type { AppRoute } from '../../../routes/routes'
import { linkTo, withReturn } from '../../../routes/routes'
import { useCallback } from "react"
import { IndicatorPanel } from "../../../components/IndicatorPanel"
import { Field, SelectField, Facts } from "../../../components/Fields"
import { useListFilters } from "../../../hooks/useListFilters"
import { useRemote } from "../../../hooks/useRemote"
import { enumLabels } from "../../../services/labels"
import { formatDate } from "../../../services/dates"
import { formatNumber } from "../../irrigation/formValues"
import { compostOrigins } from "../../composting/types/CompostDelivery"
import { indicatorApi } from "../services/indicatorApi"

const monthLabel = (month: string) => month.split('-').reverse().join('/')

export function GetCompostingPage({ route }: { route: AppRoute }) {
  const filters = useListFilters(route, ['from', 'to', 'origin'], true)
  const { from, to, origin } = filters.values
  const load = useCallback((signal: AbortSignal) => indicatorApi.getComposting(route.garden, { page: filters.page, pageSize: 5, from: from || undefined, to: to || undefined, origin: origin || undefined }, signal), [route.garden, filters.page, from, to, origin])
  const result = useRemote(JSON.stringify(filters.values) + "/" + filters.page + "/" + filters.revision, load), record = result.data
  const back = withReturn(new URLSearchParams({ from, to, origin }))
  const groups = record && record.count > 0 && <section className="panel"><h2>Distribuição</h2><div className="grid gap-6 md:grid-cols-2">
    <Facts items={record.byOrigin.map(item => ({ label: enumLabels[item.origin], value: `${formatNumber(item.massKg)} kg · ${item.count} destinação(ões)` }))} />
    <Facts items={record.byMonth.map(item => ({ label: monthLabel(item.month), value: `${formatNumber(item.massKg)} kg · ${item.count} destinação(ões)` }))} />
  </div></section>
  return <IndicatorPanel title="Massa destinada à compostagem" unit="kg" competence="data da destinação" apply={filters.apply} loading={result.loading} error={filters.error ?? result.error} retry={filters.retry} page={filters.changePage}
    result={record && { from: record.from, to: record.to, definition: record.definition, availability: record.availability, summary: [{ label: 'Massa total (kg)', value: record.totalMassKg === null ? "Não informado" : formatNumber(record.totalMassKg) }, { label: 'Destinações', value: formatNumber(record.count) }], origins: record.origins }}
    groups={groups}
    filters={<>
      <Field name="from" label="De" required type="date" value={filters.draft.from} change={value => filters.change("from", value)} error={filters.error} />
      <Field name="to" label="Até" required type="date" value={filters.draft.to} change={value => filters.change("to", value)} error={filters.error} />
      <SelectField name="origin" label="Origem" value={filters.draft.origin} change={value => filters.change("origin", value)} options={compostOrigins.map(id => ({ id, label: enumLabels[id] }))} />
    </>}>
    {record?.origins.items.map(item => <li key={item.id} className="border-b border-horta-line py-3"><Facts items={[{ label: 'Data da destinação', value: formatDate(item.deliveredOn) }, { label: 'Origem', value: enumLabels[item.origin] }, { label: 'Massa (kg)', value: formatNumber(item.massKg) }]} /><a className="mt-4 inline-block font-semibold underline" href={linkTo(route.garden, 'producao/compostagem', item.id, back)}>Abrir origem</a></li>)}
  </IndicatorPanel>
}
