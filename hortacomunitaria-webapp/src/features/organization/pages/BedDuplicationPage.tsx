import { useCallback, useState } from 'react'
import { EditorFrame } from '../../../components/EditorFrame'
import { Field, SelectField } from '../../../components/Fields'
import { Failure } from '../../../components/Feedback'
import { useLookups } from '../../../hooks/useLookups'
import { useRemote } from '../../../hooks/useRemote'
import { choiceLabel } from '../../../services/lookups'
import { optionalText } from '../../../services/values'
import { FormFailure, formatNumber, today } from '../../irrigation/formValues'
import type { CultivationCycle } from '../../cultivation/types/CultivationCycle'
import { useBedDuplication } from '../hooks/useBedDuplication'
import { bedDuplicationApi } from '../services/bedDuplicationApi'
import type { Bed } from '../types/Bed'

/**
 * Duplicação de canteiro. Com `sourceId`, cria um canteiro novo igual ao de origem;
 * com `target`, copia os cultivos de outro canteiro para um canteiro já existente (ex.: desenhado no mapa).
 * Copia área, setor e cultivos em andamento (espécie, variedade e área ocupada); plantios não são copiados.
 */
export function BedDuplicationPage({ garden, sourceId: fixedSource, initialSourceId = '', target, sectorId, saved, cancel }: { garden: string; sourceId?: string; initialSourceId?: string; target?: Bed; sectorId?: string; saved: (bedId: string) => void; cancel: () => void }) {
  const [chosenSource, setChosenSource] = useState(fixedSource ?? initialSourceId)
  const sourceId = fixedSource ?? chosenSource
  const on = today()
  const loadSource = useCallback((signal: AbortSignal) => sourceId ? bedDuplicationApi.source(garden, sourceId, on, signal) : Promise.resolve(undefined), [garden, sourceId, on])
  const source = useRemote(`${garden}/${sourceId}/${on}`, loadSource)
  const loadBeds = useCallback((signal: AbortSignal) => target ? bedDuplicationApi.activeBeds(garden, signal) : Promise.resolve([]), [garden, target])
  const beds = useRemote(`${garden}/beds/${target?.id ?? ''}`, loadBeds)
  const options = useLookups(garden, ['irrigationSector', 'species', 'cultivar'])
  const original = source.data?.bed
  const [draft, setDraft] = useState<{ name?: string; location?: string; sectorId?: string; startedOn: string }>({ startedOn: on })
  const [skipped, setSkipped] = useState<{ sourceId: string; ids: string[] }>({ sourceId, ids: [] })
  const excluded = skipped.sourceId === sourceId ? skipped.ids : []
  const command = useBedDuplication(garden, saved)
  // Valores sugeridos vêm da origem confirmada; o que a pessoa digitou prevalece.
  const name = draft.name ?? (original ? `${original.name} (cópia)` : '')
  const location = draft.location ?? original?.location ?? ''
  const sector = draft.sectorId ?? (target?.sectorAssignment?.sectorId || original?.sectorAssignment?.sectorId || sectorId || '')
  const cycles = source.data?.cycles ?? []
  const selected = cycles.filter(cycle => !excluded.includes(cycle.id))
  const needsArea = !target?.configuration
  const needsSector = !target?.sectorAssignment
  const blocked = !!original && needsArea && !original.configuration
  function change<K extends keyof typeof draft>(key: K, value: string) { setDraft(current => ({ ...current, [key]: value })) }
  function toggle(cycle: CultivationCycle, include: boolean) { setSkipped({ sourceId, ids: include ? excluded.filter(id => id !== cycle.id) : [...excluded, cycle.id] }) }
  function values() {
    if (!original) throw new FormFailure({ sourceId: ['Escolha o canteiro de origem.'] })
    if (!original.configuration) throw new FormFailure({ sourceId: ['O canteiro de origem ainda não tem área informada.'] })
    if (!target && !name.trim()) throw new FormFailure({ name: ['Informe o nome do novo canteiro.'] })
    if (needsSector && !sector) throw new FormFailure({ sectorId: ['Escolha o setor.'] })
    if (!draft.startedOn) throw new FormFailure({ startedOn: ['Informe a data de início.'] })
    if (target && !selected.length) throw new FormFailure({ sourceId: ['Selecione ao menos um cultivo para copiar.'] })
    const { cultivableAreaM2, lengthMeters, widthMeters } = original.configuration
    return { newBed: target ? undefined : { name: name.trim(), location: optionalText(location) }, targetBedId: target?.id, sectorId: sector, on: draft.startedOn, configuration: { cultivableAreaM2, lengthMeters, widthMeters }, cycles: selected }
  }
  const locked = command.started
  const title = target ? `Copiar cultivos para ${target.name}` : original ? `Duplicar ${original.name}` : 'Duplicar canteiro'
  const description = target ? 'Escolha um canteiro já configurado. Os cultivos em andamento dele são criados aqui com a mesma espécie, variedade e área ocupada.' : 'O novo canteiro recebe a mesma área, o mesmo setor e os mesmos cultivos em andamento. Os plantios não são copiados: registre-os quando acontecerem.'
  return <EditorFrame title={title} description={description} submitLabel={command.started && command.error ? 'Retomar duplicação' : target ? 'Copiar cultivos' : 'Duplicar canteiro'} busy={command.busy} uncertain={command.uncertain} catalogUncertain={command.uncertain} dependenciesReady={!source.loading && !source.error && !options.loading && !blocked && (!target || !beds.loading)} error={command.error} submit={() => void command.submit(values)} cancel={cancel}>
    {command.busy && command.progress && <p role="status" className="hint">{command.progress}</p>}
    {command.started && command.error && !command.uncertain && <p role="status" className="notice">Parte da duplicação já foi salva{command.createdBedId ? ' (o novo canteiro já existe)' : ''}. Use Retomar duplicação para concluir somente o que falta, sem criar registros repetidos.</p>}
    {options.error && <Failure error={options.error} retry={options.retry} />}
    {source.error && <Failure error={source.error} />}
    {beds.error && <Failure error={beds.error} />}
    {target && <SelectField name="sourceId" label="Copiar do canteiro" required value={chosenSource} change={setChosenSource} options={(beds.data ?? []).filter(bed => bed.id !== target.id && bed.configuration).map(bed => ({ id: bed.id, label: bed.name }))} error={command.error} hint="Somente canteiros ativos com área informada." />}
    {sourceId && source.loading && <p role="status">Carregando canteiro de origem…</p>}
    {blocked && <p className="notice">O canteiro de origem ainda não tem área informada. Complete o cadastro dele antes de duplicar.</p>}
    <fieldset disabled={locked} className="grid gap-4 sm:grid-cols-2">
      {!target && <Field name="name" label="Nome do novo canteiro" required value={name} change={value => change('name', value)} error={command.error} />}
      {!target && <Field name="location" label="Localização" value={location} change={value => change('location', value)} error={command.error} />}
      {needsSector && <SelectField name="sectorId" label="Setor" required value={sector} change={value => change('sectorId', value)} options={options.data?.irrigationSector ?? []} error={command.error} />}
      <Field name="startedOn" label="Data de início" required type="date" value={draft.startedOn} change={value => change('startedOn', value)} error={command.error} hint={needsArea ? 'Início dos cultivos copiados e da vigência da área e do setor.' : 'Data de início dos cultivos copiados.'} />
    </fieldset>
    {original?.configuration && <p className="hint">{needsArea ? `Área cultivável copiada: ${formatNumber(original.configuration.cultivableAreaM2)} m²` : `Área atual de ${target?.name ?? 'destino'} é mantida`}{original.configuration.lengthMeters != null && original.configuration.widthMeters != null && needsArea ? ` (${formatNumber(original.configuration.lengthMeters)} × ${formatNumber(original.configuration.widthMeters)} m)` : ''}.</p>}
    {source.data && <fieldset disabled={locked} className="form-section">
      <legend className="font-semibold">Cultivos a copiar</legend>
      {cycles.length ? <ul className="m-0 grid list-none gap-2 p-0">{cycles.map(cycle => <li key={cycle.id}><label className="flex min-h-11 flex-row items-center gap-3"><input className="!w-5 !min-h-5 accent-horta-forest" type="checkbox" checked={!excluded.includes(cycle.id)} onChange={event => toggle(cycle, event.target.checked)} /><span>{choiceLabel(options.data?.species, cycle.speciesId) ?? 'Espécie'}{cycle.cultivarId ? ` · ${choiceLabel(options.data?.cultivar, cycle.cultivarId) ?? 'variedade'}` : ''} · {formatNumber(cycle.occupiedAreaM2)} m²</span></label></li>)}</ul>
        : <p className="hint m-0">{original?.name ?? 'O canteiro de origem'} não tem cultivos em andamento.{target ? '' : ' Somente a área e o setor serão copiados.'}</p>}
    </fieldset>}
  </EditorFrame>
}
