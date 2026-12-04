import type { AppRoute } from '../../../routes/routes'
import { go, goTo } from '../../../routes/navigation'
import { backTarget, linkTo } from '../../../routes/routes'
import { EvidenceSection } from "../../evidence/pages/EvidenceSection"
import { BedCultivation } from '../../cultivation/pages/BedCultivation'
import { CultivationCycleForm } from '../../cultivation/components/CultivationCycleForm'
import { BedPlantingPage } from '../../cultivation/pages/BedPlantingPage'
import { useCallback, useState } from 'react'
import { Copy } from 'lucide-react'
import { RecordDetail } from '../../../components/RecordDetail'
import { Failure } from '../../../components/Feedback'
import { useGardenState } from '../../../hooks/useGardenState'
import { useLookups } from '../../../hooks/useLookups'
import { useRecord } from '../../../hooks/useRecord'
import { useRemote } from '../../../hooks/useRemote'

import type { Bed } from '../types/Bed'
import { bedApi } from '../services/BedApi'
import { bedContextApi } from '../services/bedContextApi'
import { irrigationSectorApi } from '../services/IrrigationSectorApi'
import { organizationBrowseApi } from '../services/organizationBrowseApi'
import { BedForm } from '../components/BedForm'
import { BedContext } from '../components/BedContext'
import { BedSetupForm } from '../components/BedSetupForm'
import { BedDuplicationPage } from './BedDuplicationPage'
import { bedDuplicationApi } from '../services/bedDuplicationApi'
import { SelectField } from '../../../components/Fields'
import { BedRowAction } from '../components/BedRowAction'
import { CatalogStatusFilter } from '../components/CatalogStatusFilter'
import { OrganizationCollection, OrganizationHeading, OrganizationRow, OrganizationTrail } from '../components/OrganizationLayout'
import { useOrganizationList } from '../hooks/useOrganizationList'
import { formatDate } from '../../../services/dates'
import { formatNumber, today } from '../../irrigation/formValues'
import { useCanManage } from '../../auth/hooks/useAuth'

export function BedPage({ route, saved }: { route: AppRoute; saved: (message: string) => void }) {
  if (route.id === 'novo') return <NewBed route={route} saved={saved} />
  if (route.id) return <BedDetail route={route} saved={saved} />
  return <BedList route={route} />
}
function NewBed({ route, saved }: { route: AppRoute; saved: (message: string) => void }) {
  const sectorId = route.search.get('sectorId') ?? ''
  const load = useCallback((signal: AbortSignal) => sectorId ? irrigationSectorApi.get(route.garden, sectorId, signal) : Promise.resolve(undefined), [route.garden, sectorId])
  const sector = useRemote(`${route.garden}/${sectorId}`, load)
  if (!sectorId) return <><OrganizationTrail current="Novo canteiro" /><section className="panel"><h1 tabIndex={-1}>Escolha o setor do canteiro</h1><p>Abra um setor e use Novo canteiro. Assim, o cadastro permanece no lugar certo.</p><a className="action-link" href={linkTo(route.garden, 'horta/setores')}>Escolher setor</a></section></>
  if (sector.loading) return <p role="status">Carregando setor…</p>
  if (sector.error) return <><OrganizationTrail current="Setor indisponível" /><Failure error={sector.error} /><a href={linkTo(route.garden, 'horta/setores')}>Voltar aos setores</a></>
  if (!sector.data?.isActive) return <p className="notice">Este setor está inativo. <a href={linkTo(route.garden, 'horta/setores')}>Escolher outro setor</a></p>
  return <><OrganizationTrail sector={sector.data} current="Novo canteiro" /><ol className="organization-path" aria-label="Etapas do cadastro"><li aria-current="step" className="font-semibold text-horta-forest">1. Identificação</li><li>2. Área e setor</li></ol>
    <DuplicateChooser garden={route.garden} sectorId={sectorId} />
    <BedForm garden={route.garden} saved={record => { saved('Identificação salva. Complete a área e o setor.'); goTo(route.garden, 'horta/canteiros', record.id, new URLSearchParams({ sectorId }), 'configurar') }} cancel={() => goTo(route.garden, 'horta/setores', sectorId)} />
  </>
}
/** Atalho do cadastro: em vez de configurar do zero, começar de um canteiro já configurado com seus cultivos. */
function DuplicateChooser({ garden, sectorId }: { garden: string; sectorId: string }) {
  const load = useCallback((signal: AbortSignal) => bedDuplicationApi.activeBeds(garden, signal), [garden])
  const beds = useRemote(`${garden}/active-beds`, load)
  const [source, setSource] = useState('')
  const choices = (beds.data ?? []).filter(bed => bed.configuration).map(bed => ({ id: bed.id, label: bed.name }))
  if (beds.error) return <Failure error={beds.error} />
  if (!beds.data || !choices.length) return null
  return <section className="panel" aria-labelledby="duplicate-bed-title"><h2 id="duplicate-bed-title" className="mt-0">Duplicar um canteiro existente</h2><p className="muted">O novo canteiro recebe a mesma área, setor e cultivos em andamento do canteiro escolhido. Plantios não são copiados.</p>
    <div className="flex flex-wrap items-end gap-3"><div className="min-w-60 flex-1"><SelectField name="duplicateSource" label="Canteiro de origem" value={source} change={setSource} options={choices} /></div>
      <button type="button" className="secondary" disabled={!source} onClick={() => goTo(garden, 'horta/canteiros', source, new URLSearchParams({ sectorId }), 'duplicar')}><Copy aria-hidden="true" className="size-4" />Duplicar</button></div>
  </section>
}
function BedList({ route }: { route: AppRoute }) {
  const garden = useGardenState()
  const { page, isActive, status, revision, retry, changePage, changeStatus } = useOrganizationList(route)
  const on = today()
  const load = useCallback((signal: AbortSignal) => organizationBrowseApi.beds(route.garden, page, isActive, on, signal), [route.garden, page, isActive, on])
  const result = useRemote(`${route.garden}/${page}/${status}/${revision}`, load)
  const options = useLookups(route.garden, ['irrigationSector'])
  return <><OrganizationTrail current="Todos os canteiros" /><OrganizationHeading eyebrow={garden.name} title="Todos os canteiros" description="Consulte os canteiros da horta, inclusive os cadastros que ainda precisam de área ou setor." />
    {options.error && <Failure error={options.error} retry={options.retry} />}
    <OrganizationCollection title="Canteiros da horta" {...result} retry={retry} changePage={changePage} emptyTitle="Nenhum canteiro nesta seleção" emptyText="Para cadastrar, volte aos setores e escolha onde o canteiro ficará." filter={<CatalogStatusFilter value={status} change={changeStatus} />}>
      {result.data?.items.map(bed => { const sector = options.data?.irrigationSector?.find(item => item.id === bed.sectorAssignment?.sectorId); return <OrganizationRow key={bed.id} title={bed.name} kind="bed" meta={[bed.sectorAssignment ? sector?.label ?? 'Setor associado' : 'Sem setor', bed.configuration ? `${formatNumber(bed.configuration.cultivableAreaM2)} m²` : 'Área pendente']} status={!bed.isActive ? 'Inativo' : !bed.configuration || !bed.sectorAssignment ? 'Cadastro pendente' : undefined} statusTone={bed.isActive ? 'warning' : 'invalid'} actions={<BedRowAction garden={route.garden} bed={bed} sectorId={bed.sectorAssignment?.sectorId} writable={garden.isActive} />} href={linkTo(route.garden, 'horta/canteiros', bed.id)} action="Ver canteiro" /> })}
    </OrganizationCollection>
  </>
}
/** Resumo do canteiro no cabeçalho: setor, área e medidas reais, sem repetir o nome do setor. */
function bedSummary(bed: Bed, sectorName?: string) {
  const config = bed.configuration
  const parts = [bed.sectorAssignment ? sectorName ?? 'Setor associado' : 'Sem setor associado', config ? `${formatNumber(config.cultivableAreaM2)} m² cultiváveis` : 'Área ainda não informada']
  if (config?.lengthMeters != null && config.widthMeters != null) parts.push(`${formatNumber(config.lengthMeters)} × ${formatNumber(config.widthMeters)} m`)
  // Código gerado (igual ao identificador) não informa nada à pessoa; só mostra códigos definidos no cadastro.
  if (bed.code && bed.code !== bed.id) parts.push(`código ${bed.code}`)
  return parts.join(' · ')
}
function BedDetail({ route, saved }: { route: AppRoute; saved: (message: string) => void }) {
  const on = today(), garden = useGardenState(), canManage = useCanManage()
  const back = backTarget(route)
  const get = useCallback((signal: AbortSignal) => bedContextApi.on(route.garden, route.id, on, signal), [route.garden, route.id, on])
  const audit = useCallback((page: number, signal: AbortSignal) => bedApi.history(route.garden, route.id, page, signal), [route.garden, route.id])
  const state = useRecord<Bed>(route.id, get, audit, (version, reason) => bedApi.deactivate(route.garden, route.id, version, reason), () => saved('Canteiro atualizado.'))
  const record = state.detail.data
  const sectorId = record?.sectorAssignment?.sectorId ?? route.search.get('sectorId') ?? ''
  const loadSector = useCallback((signal: AbortSignal) => sectorId ? irrigationSectorApi.get(route.garden, sectorId, signal) : Promise.resolve(undefined), [route.garden, sectorId])
  const sector = useRemote(`${route.garden}/${sectorId}`, loadSector)
  const context = () => { const query = new URLSearchParams(); if (sectorId) query.set('sectorId', sectorId); if (back) query.set('voltar', back); return query }
  const detail = () => goTo(route.garden, 'horta/canteiros', route.id, context())
  if (route.action === 'cultivar' && record && record.isActive && garden.isActive) return <><OrganizationTrail sector={sector.data} current={record.name} /><CultivationCycleForm garden={route.garden} fixedBed={record} saved={cycle => { saved('Cultivo cadastrado. Registre o plantio agora ou volte ao canteiro para fazer isso depois.'); goTo(route.garden, 'horta/canteiros', route.id, new URLSearchParams({ ...Object.fromEntries(context()), cycleId: cycle.id }), 'plantar') }} cancel={detail} /></>
  const plantingCycle = route.action === 'plantar' ? route.search.get('cycleId') : null
  if (plantingCycle && record && record.isActive && garden.isActive) return <><OrganizationTrail sector={sector.data} current={record.name} /><BedPlantingPage key={plantingCycle} garden={route.garden} bedId={record.id} cycleId={plantingCycle} saved={() => { saved('Plantio registrado neste canteiro.'); state.refresh(); detail() }} cancel={detail} /></>
  if (route.action === 'editar' && record) return <><OrganizationTrail sector={sector.data} current="Editar canteiro" /><BedForm garden={route.garden} original={record} saved={() => { saved('Canteiro atualizado.'); state.refresh(); detail() }} cancel={detail} /></>
  if (route.action === 'duplicar' && record && record.isActive && garden.isActive) return <><OrganizationTrail sector={sector.data} current={`Duplicar ${record.name}`} /><BedDuplicationPage garden={route.garden} sourceId={record.id} sectorId={route.search.get('sectorId') ?? sectorId} saved={bedId => { saved('Canteiro duplicado com seus cultivos.'); goTo(route.garden, 'horta/canteiros', bedId) }} cancel={detail} /></>
  if (route.action === 'copiar-cultivos' && record && record.isActive && garden.isActive) return <><OrganizationTrail sector={sector.data} current={record.name} /><BedDuplicationPage key={record.id} garden={route.garden} target={record} initialSourceId={route.search.get('origem') ?? ''} sectorId={sectorId} saved={() => { saved('Cultivos copiados para este canteiro.'); state.refresh(); detail() }} cancel={detail} /></>
  if (route.action === 'configurar' && record && record.isActive && garden.isActive) return <><OrganizationTrail sector={sector.data} current={record.name} /><BedSetupForm garden={route.garden} bed={record} sectorId={sectorId} saved={confirmed => { saved('Canteiro cadastrado.'); state.refresh(); goTo(route.garden, 'horta/canteiros', confirmed.id, new URLSearchParams({ sectorId: confirmed.sectorAssignment?.sectorId ?? sectorId })) }} cancel={detail} /></>
  return <><OrganizationTrail sector={sector.data} current={record?.name ?? 'Canteiro'} />
    {sector.error && <Failure error={sector.error} />}
    <RecordDetail attachments={record && <EvidenceSection garden={route.garden} targetType="Bed" targetId={record.id} active={record.isActive} />} compact hideBack state={state} title={record?.name ?? 'Canteiro'} description={record ? bedSummary(record, sector.data?.name) : undefined} banner={record && canManage && record.isActive && garden.isActive && (!record.configuration || !record.sectorAssignment) ? <div className="next-step"><h3>Falta completar o cadastro</h3><p>Confirme a área e o setor para deixar este canteiro organizado.</p><a className="action-link" href={linkTo(route.garden, 'horta/canteiros', route.id, context(), 'configurar')}>Completar cadastro</a></div> : undefined} sections={record ? [{ id: 'cultivos', label: 'Cultivos', content: <BedCultivation garden={route.garden} bed={record} /> }, { id: 'vigencia', label: 'Área e setor', content: <BedContext garden={route.garden} bed={record} changed={state.refresh} /> }] : []} actions={record && canManage && record.isActive && garden.isActive && <>{record.configuration && <a className="action-link secondary" href={linkTo(route.garden, 'horta/canteiros', route.id, context(), 'duplicar')}><Copy aria-hidden="true" className="size-4" />Duplicar canteiro</a>}<a className="action-link secondary" href={linkTo(route.garden, 'horta/canteiros', route.id, context(), 'copiar-cultivos')}>Copiar cultivos de outro canteiro</a></>} version={record?.version ?? 0} active={record?.isActive === true} catalog back={() => back ? go(back) : sectorId ? goTo(route.garden, 'horta/setores', sectorId) : goTo(route.garden, 'horta/canteiros')} edit={() => goTo(route.garden, 'horta/canteiros', route.id, context(), 'editar')} items={record ? [
      { label: 'Código do canteiro', value: record.code },
      { label: 'Setor atual', value: record.sectorAssignment ? sector.data?.name ?? 'Carregando setor…' : 'Ainda não associado' },
      { label: 'Área cultivável', value: record.configuration ? `${formatNumber(record.configuration.cultivableAreaM2)} m²` : 'Ainda não informada' },
      { label: 'Comprimento real', value: record.configuration?.lengthMeters == null ? 'Não informado' : `${formatNumber(record.configuration.lengthMeters)} m` },
      { label: 'Largura real', value: record.configuration?.widthMeters == null ? 'Não informada' : `${formatNumber(record.configuration.widthMeters)} m` },
      ...(record.configuration ? [{ label: 'Área válida desde', value: formatDate(record.configuration.validFrom) }] : []),
      ...(record.sectorAssignment ? [{ label: 'Setor associado desde', value: formatDate(record.sectorAssignment.validFrom) }] : []),
      ...(record.location ? [{ label: 'Localização', value: record.location }] : []),
    ] : []} />
  </>
}
