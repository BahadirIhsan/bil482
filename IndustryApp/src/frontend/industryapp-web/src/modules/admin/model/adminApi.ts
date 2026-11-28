import { client } from '../../../shared/http/axiosClient'
import type { MechanicStatus } from '../../../shared/auth'
import type { PagedResult } from '../../reports/model/types'
import type { AdminCategoryNode, CreateCategoryRequest, PendingMechanic, UpdateCategoryRequest } from './types'

// YA-01 · Admin uç noktaları (endpoint 37–41). Yalnızca Admin rolü erişir.
export const adminApi = {
  listMechanics: async (status: MechanicStatus | 'All', page: number, pageSize = 20): Promise<PagedResult<PendingMechanic>> =>
    (
      await client.get<PagedResult<PendingMechanic>>('/admin/mechanics', {
        params: { status: status === 'All' ? undefined : status, page, pageSize },
      })
    ).data,

  approveMechanic: async (mechanicId: string): Promise<void> => {
    await client.post(`/admin/mechanics/${mechanicId}/approve`)
  },

  rejectMechanic: async (mechanicId: string, reason: string): Promise<void> => {
    await client.post(`/admin/mechanics/${mechanicId}/reject`, { reason })
  },

  categoryTree: async (): Promise<AdminCategoryNode[]> => (await client.get<AdminCategoryNode[]>('/admin/damage-categories')).data,

  createCategory: async (request: CreateCategoryRequest): Promise<AdminCategoryNode> =>
    (await client.post<AdminCategoryNode>('/admin/damage-categories', request)).data,

  updateCategory: async (id: number, request: UpdateCategoryRequest): Promise<void> => {
    await client.put(`/admin/damage-categories/${id}`, request)
  },

  setCategoryActive: async (id: number, isActive: boolean): Promise<void> => {
    await client.post(`/admin/damage-categories/${id}/active`, { isActive })
  },
}
