import { client } from '../../../shared/http/axiosClient'
import type { DashboardResponse, UpdateCustomerProfileRequest, UpdateMechanicProfileRequest } from './types'

// UC-01 · Hesap uç noktaları: panel (7), müşteri profili (8), usta profili (9). me (6) shared/auth/authApi içindedir.
export const accountApi = {
  dashboard: async (): Promise<DashboardResponse> => (await client.get<DashboardResponse>('/account/dashboard')).data,

  updateCustomerProfile: async (body: UpdateCustomerProfileRequest): Promise<void> => {
    await client.put('/account/customer-profile', body)
  },

  updateMechanicProfile: async (body: UpdateMechanicProfileRequest): Promise<void> => {
    await client.put('/account/mechanic-profile', body)
  },
}
