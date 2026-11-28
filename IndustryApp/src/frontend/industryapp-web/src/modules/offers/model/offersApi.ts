import { client } from '../../../shared/http/axiosClient'
import type { PagedResult } from '../../reports/model/types'
import type {
  MyOffer,
  MyOfferListItem,
  OfferListItem,
  OfferSortKey,
  OfferStatus,
  SubmitOfferRequest,
  UpdateOfferRequest,
} from './types'

// UC-04 · Rapordaki teklifler; sıralama sunucuda (SQL ORDER BY) yapılır.
// UC-03 · Ustanın teklif verme, güncelleme, geri çekme ve "Tekliflerim" uçları (endpoint 23–26).
export const offersApi = {
  listForReport: async (reportId: string, sort: OfferSortKey): Promise<OfferListItem[]> =>
    (await client.get<OfferListItem[]>(`/reports/${reportId}/offers`, { params: { sort } })).data,

  submit: async (request: SubmitOfferRequest): Promise<MyOffer> => (await client.post<MyOffer>('/offers', request)).data,

  update: async (offerId: string, request: UpdateOfferRequest): Promise<MyOffer> =>
    (await client.put<MyOffer>(`/offers/${offerId}`, request)).data,

  withdraw: async (offerId: string): Promise<void> => {
    await client.post(`/offers/${offerId}/withdraw`)
  },

  listMine: async (status: OfferStatus | 'All', page: number, pageSize = 10): Promise<PagedResult<MyOfferListItem>> =>
    (
      await client.get<PagedResult<MyOfferListItem>>('/offers/mine', {
        params: { status: status === 'All' ? undefined : status, page, pageSize },
      })
    ).data,
}
