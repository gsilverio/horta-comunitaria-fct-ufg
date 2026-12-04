import { useRef, useState } from 'react'
import { apiFailure } from '../../../services/http'
import { releaseNavigationGuard } from '../../../services/navigationGuard'
import type { ApiFailure } from '../../../types/api'
import { FormFailure } from '../../irrigation/formValues'
import { cultivationCycleApi } from '../../cultivation/services/CultivationCycleApi'
import type { CultivationCycle } from '../../cultivation/types/CultivationCycle'
import { bedApi } from '../services/BedApi'
import { bedContextApi } from '../services/bedContextApi'
import type { BedConfiguration } from '../types/Bed'

export interface BedDuplicationValues {
  /** Canteiro novo a criar; ausente quando os cultivos são copiados para um canteiro já existente. */
  newBed?: { name: string; location: string | null }
  targetBedId?: string
  sectorId: string
  on: string
  configuration: Pick<BedConfiguration, 'cultivableAreaM2' | 'lengthMeters' | 'widthMeters'>
  cycles: CultivationCycle[]
}
interface Attempt { values: BedDuplicationValues; bedId?: string; prepared: boolean; operations: Map<string, string>; done: Set<string> }

/**
 * Duplica a área, o setor e os cultivos em andamento de um canteiro. Plantios não são copiados.
 * Cada etapa confirmada fica registrada na tentativa; repetir retoma só o que falta, com as mesmas chaves.
 */
export function useBedDuplication(garden: string, saved: (bedId: string) => void) {
  const attempt = useRef<Attempt | undefined>(undefined), sending = useRef(false)
  const [busy, setBusy] = useState(false), [error, setError] = useState<ApiFailure>()
  const [progress, setProgress] = useState(''), [started, setStarted] = useState(false), [uncertain, setUncertain] = useState(false)
  const [createdBedId, setCreatedBedId] = useState<string>()
  async function submit(values: () => BedDuplicationValues) {
    if (sending.current || uncertain) return
    sending.current = true; setBusy(true); setError(undefined)
    let creatingBed = false
    try {
      attempt.current ??= { values: values(), bedId: undefined, prepared: false, operations: new Map(), done: new Set() }
      const current = attempt.current, v = current.values
      current.bedId ??= v.targetBedId
      if (!current.bedId) {
        if (!v.newBed) throw new Error('Informe o canteiro que receberá a cópia.')
        setProgress('Cadastrando o novo canteiro…'); setStarted(true); creatingBed = true
        current.bedId = (await bedApi.create(garden, { name: v.newBed.name, location: v.newBed.location })).id
        setCreatedBedId(current.bedId)
        creatingBed = false
      }
      const bedId = current.bedId
      if (!current.prepared) {
        setProgress('Conferindo área e setor…')
        const bed = await bedContextApi.on(garden, bedId, v.on, new AbortController().signal)
        if (!bed.isActive) throw new Error('O canteiro que receberia a cópia está inativo.')
        let version = bed.version
        if (!bed.configuration) {
          setProgress('Salvando a área do canteiro…'); setStarted(true)
          version = (await bedContextApi.configure(garden, bedId, { ...v.configuration, validFrom: v.on, expectedBedVersion: version, reason: null })).bedVersion
        }
        if (!bed.sectorAssignment) {
          setProgress('Associando o canteiro ao setor…'); setStarted(true)
          await bedContextApi.assign(garden, bedId, { sectorId: v.sectorId, validFrom: v.on, expectedBedVersion: version, reason: null })
        }
        current.prepared = true
      }
      for (const [index, cycle] of v.cycles.entries()) {
        if (current.done.has(cycle.id)) continue
        setProgress(`Copiando cultivo ${index + 1} de ${v.cycles.length}…`); setStarted(true)
        const operationId = current.operations.get(cycle.id) ?? crypto.randomUUID()
        current.operations.set(cycle.id, operationId)
        await cultivationCycleApi.create(garden, { bedId, speciesId: cycle.speciesId, cultivarId: cycle.cultivarId, startedOn: v.on, occupiedAreaM2: cycle.occupiedAreaM2, endedOn: null, responsibleParticipantId: null }, operationId)
        current.done.add(cycle.id)
      }
      attempt.current = undefined; setProgress(''); releaseNavigationGuard(); saved(bedId)
    } catch (failure) {
      const normalized: ApiFailure = failure instanceof FormFailure ? { message: failure.message, fields: failure.fields } : apiFailure(failure)
      const definitive = failure instanceof FormFailure || normalized.status !== undefined && normalized.status >= 400 && normalized.status < 500
      // O cadastro de canteiro não tem chave de operação: sem resposta, repetir poderia criar outro canteiro.
      if (creatingBed && !definitive) { setUncertain(true); attempt.current = undefined }
      if (definitive && attempt.current && !attempt.current.bedId) { attempt.current = undefined; setStarted(false) }
      setError(normalized)
    } finally { sending.current = false; setBusy(false) }
  }
  return { submit, busy, error, progress, started, uncertain, createdBedId }
}
