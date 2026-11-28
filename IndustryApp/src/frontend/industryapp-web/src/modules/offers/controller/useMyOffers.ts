import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useRealtimeEvent } from '../../../shared/realtime'
import { jobKeys } from '../../mechanicJobs/model/types'
import { offersApi } from '../model/offersApi'
import { myOfferKeys, type OfferStatus, type SubmitOfferRequest, type UpdateOfferRequest } from '../model/types'

/** UC-03 · "Tekliflerim". Seçim, geri alma veya raporun kapanması gelince liste sayfa yenilenmeden güncellenir. */
export function useMyOffers(status: OfferStatus | 'All', page: number) {
  const queryClient = useQueryClient()
  useRealtimeEvent('report.statusChanged', () => void queryClient.invalidateQueries({ queryKey: myOfferKeys.all }))

  return useQuery({
    queryKey: myOfferKeys.list(status, page),
    queryFn: () => offersApi.listMine(status, page),
    placeholderData: keepPreviousData,
  })
}

/** Teklif değişince iş detayı, iş listesi ve "Tekliflerim" birlikte yenilenir. */
function useInvalidateMechanicViews(reportId: string) {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: jobKeys.detail(reportId) }),
      queryClient.invalidateQueries({ queryKey: jobKeys.lists }),
      queryClient.invalidateQueries({ queryKey: myOfferKeys.all }),
    ])
}

/** FR-03.3 · Teklif ver (endpoint 23). */
export function useSubmitOffer(reportId: string) {
  const invalidate = useInvalidateMechanicViews(reportId)
  return useMutation({
    mutationFn: (request: SubmitOfferRequest) => offersApi.submit(request),
    onSuccess: invalidate,
  })
}

/** FR-03.3 · Bekleyen teklifi güncelle (endpoint 24). */
export function useUpdateOffer(reportId: string) {
  const invalidate = useInvalidateMechanicViews(reportId)
  return useMutation({
    mutationFn: ({ offerId, request }: { offerId: string; request: UpdateOfferRequest }) => offersApi.update(offerId, request),
    onSuccess: invalidate,
  })
}

/** FR-03.3 · Bekleyen teklifi geri çek (endpoint 25). */
export function useWithdrawOffer(reportId: string) {
  const invalidate = useInvalidateMechanicViews(reportId)
  return useMutation({
    mutationFn: (offerId: string) => offersApi.withdraw(offerId),
    onSuccess: invalidate,
  })
}
