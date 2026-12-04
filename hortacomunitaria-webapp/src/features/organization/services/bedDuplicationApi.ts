import { allPages } from '../../../services/pagination'
import type { CultivationCycle } from '../../cultivation/types/CultivationCycle'
import type { Bed } from '../types/Bed'
import { bedContextApi } from './bedContextApi'

export interface BedCopySource { bed: Bed; cycles: CultivationCycle[] }

/** Leituras da duplicação: o canteiro de origem na data escolhida e todos os seus cultivos em andamento. */
export const bedDuplicationApi = {
  async source(garden: string, bedId: string, on: string, signal: AbortSignal): Promise<BedCopySource> {
    const [bed, cycles] = await Promise.all([
      bedContextApi.on(garden, bedId, on, signal),
      allPages<CultivationCycle>(`/gardens/${encodeURIComponent(garden)}/cultivation-cycles`, signal, { bedId, status: 'InProgress', validity: 'Valid', from: '0001-01-01', to: '9998-12-31' }),
    ])
    return { bed, cycles }
  },
  activeBeds: (garden: string, signal: AbortSignal) => allPages<Bed>(`/gardens/${encodeURIComponent(garden)}/beds/catalog`, signal, { isActive: true }),
}
