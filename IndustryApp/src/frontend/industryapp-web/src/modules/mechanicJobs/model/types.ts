// UC-03 · Ustanın iş ekranları (GET /api/mechanic/jobs, /api/mechanic/jobs/{id} — endpoint 21, 22; müsaitlik — endpoint 10).
// Kapalı teklif kuralı (K-06): bu tiplerde başka ustaların teklifleri hiç yoktur, yalnızca ustanın kendi teklifi (myOffer) vardır.
import type { MyOffer, OfferStatus } from '../../offers/model/types'
import type { ReportDamageItem, ReportStatus } from '../../reports/model/types'

/** İş listesi sekmeleri; değerler backend'deki MechanicJobFilter ile aynıdır. */
export type MechanicJobFilter = 'New' | 'Offered' | 'Won' | 'Lost'

export interface MechanicJobListItem {
  reportId: string
  reportStatus: ReportStatus
  city: string
  district: string | null
  vehicleTypeName: string
  damageCount: number
  notifiedAt: string
  viewedAt: string | null
  expiresAt: string
  myOfferStatus: OfferStatus | null
  myOfferTotalPrice: number | null
}

export interface MechanicJobDetail {
  reportId: string
  status: ReportStatus
  city: string
  district: string | null
  description: string | null
  vehicleTypeName: string
  createdAt: string
  expiresAt: string
  /** Teklif yoksa ve rapor açıksa true; karar yine sunucuda (State). */
  canSubmitOffer: boolean
  damageItems: ReportDamageItem[]
  photoIds: string[]
  myOffer: MyOffer | null
}

export const jobFilterLabels: Record<MechanicJobFilter, string> = {
  New: 'Yeni',
  Offered: 'Teklif verdiklerim',
  Won: 'Kazandıklarım',
  Lost: 'Kaybettiklerim',
}

export const jobKeys = {
  /** Tüm sekmelerin listeleri; yeni iş veya teklif değişikliğinde birlikte yenilenir. */
  lists: ['mechanic', 'jobs', 'list'] as const,
  list: (filter: MechanicJobFilter, page: number) => ['mechanic', 'jobs', 'list', filter, page] as const,
  detail: (reportId: string) => ['mechanic', 'jobs', 'detail', reportId] as const,
}
