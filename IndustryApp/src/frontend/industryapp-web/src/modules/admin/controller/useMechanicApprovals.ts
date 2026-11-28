import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { MechanicStatus } from '../../../shared/auth'
import { adminApi } from '../model/adminApi'
import { adminKeys } from '../model/types'

/** YA-01 · Usta onay listesi; varsayılan filtre onay bekleyenler. */
export function useMechanicApprovals(status: MechanicStatus | 'All', page: number) {
  return useQuery({
    queryKey: adminKeys.mechanicList(status, page),
    queryFn: () => adminApi.listMechanics(status, page),
    placeholderData: keepPreviousData,
  })
}

/** Onay veya ret sonrası tüm onay listeleri yenilenir; usta bildirimi sunucu gönderir. */
export function useApproveMechanic() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (mechanicId: string) => adminApi.approveMechanic(mechanicId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: adminKeys.mechanics }),
  })
}

export function useRejectMechanic() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ mechanicId, reason }: { mechanicId: string; reason: string }) => adminApi.rejectMechanic(mechanicId, reason),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: adminKeys.mechanics }),
  })
}
