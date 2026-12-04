import { readRoute } from '../../../routes/navigation'
import { linkTo } from '../../../routes/routes'
import { useState } from "react"
import { EditorFrame } from "../../../components/EditorFrame"
import { Field, SelectField, Group, Facts } from "../../../components/Fields"
import { Failure } from "../../../components/Feedback"
import { useEditor } from "../../../hooks/useEditor"
import { useLookups } from "../../../hooks/useLookups"
import { enumLabels } from "../../../services/labels"
import { choiceLabel } from "../../../services/lookups"
import { formatDate } from "../../../services/dates"
import { enumValue } from "../../../types/enums"
import type { CompostOrigin } from "../../../types/enums"
import { numberDraft, requiredNumber, optionalText } from "../../../services/values"
import { today, formatNumber } from "../../irrigation/formValues"
import { compostDeliveryApi } from "../services/compostDeliveryApi"
import { compostOrigins } from "../types/CompostDelivery"
import type { CompostDelivery, CompostDeliveryValues } from "../types/CompostDelivery"

const originHints: Record<CompostOrigin, string> = {
  HarvestLoss: 'Parte da colheita que não foi aproveitada. O saldo é a massa fresca menos a aproveitável.',
  DryingDiscard: 'Material separado de um lote de secagem concluído. O saldo é a massa seca pesada.',
  GardenResidue: 'Poda, limpeza de canteiro ou plantas retiradas no fim do ciclo, sem vínculo com colheita.',
  Other: 'Outro material orgânico identificado pela equipe.',
}

export function CompostDeliveryForm({ garden, original, saved, cancel }: { garden: string; original?: CompostDelivery; saved: (record: CompostDelivery) => void; cancel: () => void }) {
  const editor = useEditor<CompostDelivery, CompostDeliveryValues>(original, (values, key) => compostDeliveryApi.create(garden, values, key), (values, version, reason) => { if (!original) throw new Error("Registro indisponível"); return compostDeliveryApi.correct(garden, original.id, values, version, reason) }, () => { if (!original) throw new Error("Registro indisponível"); return compostDeliveryApi.get(garden, original.id) }, saved, true)
  const [draft, setDraft] = useState(() => {
    const search = readRoute().search
    const origin = original?.origin ?? (compostOrigins.find(item => item === search.get('origin')) ?? 'HarvestLoss')
    return {
      deliveredOn: original ? original.deliveredOn : today(),
      massKg: original ? numberDraft(original.massKg) : search.get('massKg')?.replace('.', ',') ?? '',
      origin,
      harvestId: original ? original.harvestId ?? '' : search.get('harvestId') ?? '',
      dryingLotId: original ? original.dryingLotId ?? '' : search.get('dryingLotId') ?? '',
      responsibleParticipantId: original ? original.responsibleParticipantId ?? '' : '',
      notes: original ? original.notes ?? '' : '',
    }
  })
  const options = useLookups(garden, ['harvest', 'dryingLot', 'participant'])
  function change<K extends keyof typeof draft>(key: K, value: typeof draft[K]) { setDraft(current => ({ ...current, [key]: value })) }
  // Trocar a origem descarta o vínculo que deixou de valer, para não enviar uma referência escondida.
  function changeOrigin(value: string) {
    const origin = enumValue(value, compostOrigins)
    setDraft(current => ({ ...current, origin, harvestId: origin === 'HarvestLoss' ? current.harvestId : '', dryingLotId: origin === 'DryingDiscard' ? current.dryingLotId : '' }))
  }
  function values(): CompostDeliveryValues {
    if (options.loading || options.error) throw new Error("Aguarde ou recarregue os cadastros de apoio.")
    return {
      deliveredOn: draft.deliveredOn,
      massKg: requiredNumber(draft.massKg, 'massKg'),
      origin: draft.origin,
      harvestId: draft.origin === 'HarvestLoss' ? optionalText(draft.harvestId) : null,
      dryingLotId: draft.origin === 'DryingDiscard' ? optionalText(draft.dryingLotId) : null,
      responsibleParticipantId: optionalText(draft.responsibleParticipantId),
      notes: optionalText(draft.notes),
    }
  }
  const harvests = options.data?.harvest?.map(item => ({ ...item, disabled: item.usableMassKg === null || item.usableMassKg === undefined, label: item.label + (item.usableMassKg === null ? ' · pese a massa aproveitável antes' : '') })) ?? []
  const lots = options.data?.dryingLot?.map(item => ({ ...item, disabled: item.status !== 'Completed', label: item.label + (item.status !== 'Completed' ? ' · conclua a secagem antes' : '') })) ?? []
  return <EditorFrame dependenciesReady={!options.loading && !options.error} title={original ? "Corrigir destinação à compostagem" : "Nova destinação à compostagem"} busy={editor.busy} uncertain={!!editor.attempt || editor.catalogUncertain} catalogUncertain={editor.catalogUncertain} error={editor.error} reason={original ? editor.reason : undefined} changeReason={original ? editor.setReason : undefined} submit={() => void editor.submit(values)} cancel={cancel} conflict={original ? () => void editor.reloadConflict() : undefined} review={editor.review && <Facts items={[{ label: "Versão", value: editor.review.version }, { label: "Valores atuais", value: <CompostDeliveryReview record={editor.review} /> }]} />} acceptReview={editor.acceptReview}>
    {options.loading && <p role="status">Carregando cadastros de apoio…</p>}{options.error && <Failure error={options.error} retry={options.retry} />}
    <div className="form-stack">
      <Group title="Origem do material" hint={originHints[draft.origin]}>
        <SelectField name="origin" label="Origem" required value={draft.origin} change={changeOrigin} options={compostOrigins.map(id => ({ id, label: enumLabels[id] }))} error={editor.error} />
        {draft.origin === 'HarvestLoss' && <SelectField name="harvestId" label="Colheita de origem" required value={draft.harvestId} change={value => change('harvestId', value)} options={harvests} error={editor.error} />}
        {draft.origin === 'DryingDiscard' && <SelectField name="dryingLotId" label="Lote de secagem" required value={draft.dryingLotId} change={value => change('dryingLotId', value)} options={lots} error={editor.error} />}
      </Group>
      <Group title="Destinação" hint="O saldo disponível da origem é confirmado pelo servidor.">
        <Field name="deliveredOn" label="Data da destinação" required type="date" value={draft.deliveredOn} change={value => change('deliveredOn', value)} error={editor.error} />
        <Field name="massKg" label="Massa levada à composteira" required type="decimal" value={draft.massKg} change={value => change('massKg', value)} error={editor.error} unit="kg" />
        <SelectField name="responsibleParticipantId" label="Responsável pelo trabalho" value={draft.responsibleParticipantId} change={value => change('responsibleParticipantId', value)} options={options.data?.participant ?? []} error={editor.error} />
        <Field name="notes" label="Observações" type="textarea" value={draft.notes} change={value => change('notes', value)} error={editor.error} wide />
      </Group>
    </div>
  </EditorFrame>
}

export function CompostDeliveryReview({ record }: { record: CompostDelivery }) {
  const options = useLookups(record.gardenId, ['harvest', 'dryingLot', 'participant'])
  const garden = readRoute().garden
  return <>{options.error && <Failure error={options.error} retry={options.retry} />}<Facts items={[
    { label: 'Origem', value: enumLabels[record.origin] },
    ...(record.harvestId ? [{ label: 'Colheita de origem', value: <a className="underline" href={linkTo(garden, 'producao/colheitas', record.harvestId)}>{choiceLabel(options.data?.harvest, record.harvestId) ?? 'Colheita'}</a> }] : []),
    ...(record.dryingLotId ? [{ label: 'Lote de secagem', value: <a className="underline" href={linkTo(garden, 'producao/secagens', record.dryingLotId)}>{choiceLabel(options.data?.dryingLot, record.dryingLotId) ?? 'Lote de secagem'}</a> }] : []),
    { label: 'Data da destinação', value: formatDate(record.deliveredOn) },
    { label: 'Massa (kg)', value: formatNumber(record.massKg) },
    { label: 'Responsável pelo trabalho', value: choiceLabel(options.data?.participant, record.responsibleParticipantId) ?? 'Não informado' },
    { label: 'Observações', value: record.notes || 'Não informado' },
  ]} /></>
}
