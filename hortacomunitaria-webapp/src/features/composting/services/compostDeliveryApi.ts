import { http } from "../../../services/http"
import { allPages } from "../../../services/pagination"
import type { Page } from "../../../types/api"
import type { AuditEntry } from "../../../types/records"
import type { CompostDelivery, CompostDeliveryValues } from "../types/CompostDelivery"
export interface CompostDeliveryFilters { from?: string; to?: string; page?: number; pageSize?: number; validity?: string; origin?: string; harvestId?: string; dryingLotId?: string }
const path = (garden: string) => `/gardens/${encodeURIComponent(garden)}/compost-deliveries`
export const compostDeliveryApi = {
  list: async (garden: string, filters: CompostDeliveryFilters, signal: AbortSignal) => (await http.get<Page<CompostDelivery>>(path(garden), { signal, params: filters })).data,
  /** Destinações válidas de uma origem (colheita ou lote), em todas as páginas. */
  bySource: (garden: string, source: { harvestId?: string; dryingLotId?: string }, signal: AbortSignal) => allPages<CompostDelivery>(path(garden), signal, { from: '0001-01-01', to: '9998-12-31', validity: 'Valid', ...source }),
  get: async (garden: string, id: string, signal?: AbortSignal) => (await http.get<CompostDelivery>(`${path(garden)}/${encodeURIComponent(id)}`, { signal })).data,
  create: async (garden: string, values: CompostDeliveryValues, operationId: string) => (await http.post<CompostDelivery>(path(garden), { operationId, ...values })).data,
  correct: async (garden: string, id: string, values: CompostDeliveryValues, expectedVersion: number, reason: string) => (await http.put<CompostDelivery>(`${path(garden)}/${encodeURIComponent(id)}`, { ...values, expectedVersion, reason })).data,
  deactivate: async (garden: string, id: string, expectedVersion: number, reason: string) => (await http.post<CompostDelivery>(`${path(garden)}/${encodeURIComponent(id)}/invalidation`, { expectedVersion, reason })).data,
  history: async (garden: string, id: string, page: number, signal: AbortSignal) => (await http.get<Page<AuditEntry>>(`${path(garden)}/${encodeURIComponent(id)}/history`, { signal, params: { page, pageSize: 5 } })).data,
}
