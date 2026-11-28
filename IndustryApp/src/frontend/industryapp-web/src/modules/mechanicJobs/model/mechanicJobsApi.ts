import { client } from '../../../shared/http/axiosClient'
import type { PagedResult } from '../../reports/model/types'
import type { MechanicJobDetail, MechanicJobFilter, MechanicJobListItem } from './types'

// UC-03 · Ustanın iş listesi ve detayı (endpoint 21, 22) ve müsaitlik (endpoint 10).
export const mechanicJobsApi = {
  list: async (filter: MechanicJobFilter, page: number, pageSize = 10): Promise<PagedResult<MechanicJobListItem>> =>
    (await client.get<PagedResult<MechanicJobListItem>>('/mechanic/jobs', { params: { filter, page, pageSize } })).data,

  get: async (reportId: string): Promise<MechanicJobDetail> =>
    (await client.get<MechanicJobDetail>(`/mechanic/jobs/${reportId}`)).data,

  setAvailability: async (isAvailable: boolean): Promise<void> => {
    await client.put('/account/availability', { isAvailable })
  },
}
