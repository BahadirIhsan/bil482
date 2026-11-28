import { useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useRealtimeEvent } from '../../../shared/realtime'
import type { NotificationCreated } from '../../notifications/model/types'
import type { ReportStatusChangedPayload } from '../../selection/model/types'
import { mechanicJobsApi } from '../model/mechanicJobsApi'
import { jobKeys, type MechanicJobFilter } from '../model/types'

/**
 * UC-03 · Ustanın iş listesi. NEW_JOB bildirimi gelince tüm sekmeler yenilenir ve newJobAlert pop-up için dolar;
 * seçim, iptal veya süre dolumu (report.statusChanged) da listeyi sayfa yenilenmeden günceller.
 */
export function useMechanicJobs(filter: MechanicJobFilter, page: number) {
  const queryClient = useQueryClient()
  const [newJobAlert, setNewJobAlert] = useState<NotificationCreated | null>(null)
  const refresh = () => void queryClient.invalidateQueries({ queryKey: jobKeys.lists })

  useRealtimeEvent<NotificationCreated>('notification.created', (payload) => {
    if (payload.type !== 'NEW_JOB') return
    refresh()
    setNewJobAlert(payload)
  })
  useRealtimeEvent('report.statusChanged', refresh)

  const jobs = useQuery({
    queryKey: jobKeys.list(filter, page),
    queryFn: () => mechanicJobsApi.list(filter, page),
    placeholderData: keepPreviousData,
  })

  return { jobs, newJobAlert, dismissNewJobAlert: () => setNewJobAlert(null) }
}

/** UC-03 · İş detayı. Rapor durumu değişince (seçim, iptal, süre dolumu) detay yenilenir. */
export function useMechanicJob(reportId: string) {
  const queryClient = useQueryClient()

  useRealtimeEvent<ReportStatusChangedPayload>('report.statusChanged', (payload) => {
    if (payload.reportId === reportId) void queryClient.invalidateQueries({ queryKey: jobKeys.detail(reportId) })
  })

  return useQuery({
    queryKey: jobKeys.detail(reportId),
    queryFn: () => mechanicJobsApi.get(reportId),
    enabled: reportId.length > 0,
  })
}

/** FR-03 · Müsaitlik; müsait olmayan usta yeni eşleştirmelere girmez. Mevcut işler etkilenmez. */
export function useSetAvailability() {
  return useMutation({ mutationFn: (isAvailable: boolean) => mechanicJobsApi.setAvailability(isAvailable) })
}
