import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { authApi } from '../../../shared/auth/authApi'
import { refreshAccessToken } from '../../../shared/http/axiosClient'
import { accountApi } from '../model/accountApi'
import { accountKeys, type UpdateCustomerProfileRequest, type UpdateMechanicProfileRequest } from '../model/types'

/** GET /api/account/me (endpoint 6): kimlik, rol profili ve sözleşme onay geçmişi. */
export function useMe() {
  return useQuery({ queryKey: accountKeys.me, queryFn: authApi.me })
}

/** Kayıttan sonra me ve panel yeniden okunur; ad değiştiyse token yenilenir ve üst çubuktaki ad güncellenir. */
function useAfterProfileSave() {
  const queryClient = useQueryClient()
  return async () => {
    await queryClient.invalidateQueries({ queryKey: accountKeys.me })
    await queryClient.invalidateQueries({ queryKey: accountKeys.dashboard })
    await refreshAccessToken()
  }
}

export function useUpdateCustomerProfile() {
  const after = useAfterProfileSave()
  return useMutation({
    mutationFn: (body: UpdateCustomerProfileRequest) => accountApi.updateCustomerProfile(body),
    onSuccess: after,
  })
}

export function useUpdateMechanicProfile() {
  const after = useAfterProfileSave()
  return useMutation({
    mutationFn: (body: UpdateMechanicProfileRequest) => accountApi.updateMechanicProfile(body),
    onSuccess: after,
  })
}
