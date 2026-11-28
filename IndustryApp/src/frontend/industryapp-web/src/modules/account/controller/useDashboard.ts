import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useRealtimeEvent } from '../../../shared/realtime'
import { accountApi } from '../model/accountApi'
import { accountKeys } from '../model/types'

/**
 * UC-01 · Rol paneli (Abstract Factory, PAT-01.2): menü, özet kartları ve hızlı işlemler. Bir bildirim geldiğinde
 * (yeni iş, yeni teklif, onay…) özet sayıları değişmiş olabilir; panel sayfa yenilenmeden güncellenir.
 */
export function useDashboard(enabled = true) {
  const queryClient = useQueryClient()
  useRealtimeEvent('notification.created', () => void queryClient.invalidateQueries({ queryKey: accountKeys.dashboard }))

  return useQuery({
    queryKey: accountKeys.dashboard,
    queryFn: accountApi.dashboard,
    enabled,
    staleTime: 30_000,
  })
}
