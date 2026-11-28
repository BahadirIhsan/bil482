import { z } from 'zod'
import type { MyOffer, PriceItemType, SubmitOfferRequest, UpdateOfferRequest } from './types'

/**
 * Teklif formu (OfferForm). Kurallar backend'deki SubmitOfferValidator ile aynıdır: tam olarak bir işçilik kalemi,
 * toplam > 0, en fazla 20 kalem, 1–365 gün. İstemci doğrulaması yalnızca kolaylıktır; asıl kontrol sunucudadır.
 */
export const MAX_PRICE_ITEMS = 20

const priceItemTypes = ['Labor', 'Parts', 'Paint', 'Warranty', 'Other'] as const satisfies readonly PriceItemType[]

export const offerFormSchema = z
  .object({
    priceItems: z
      .array(
        z.object({
          itemType: z.enum(priceItemTypes),
          description: z.string().trim().max(200, 'Açıklama en fazla 200 karakter olabilir.'),
          amount: z.number({ error: 'Tutar girin.' }).min(0, 'Tutar negatif olamaz.').max(10_000_000, 'Tutar çok yüksek.'),
        }),
      )
      .min(1, 'En az bir fiyat kalemi girin.')
      .max(MAX_PRICE_ITEMS, `En fazla ${MAX_PRICE_ITEMS} kalem girilebilir.`)
      .refine((items) => items.filter((i) => i.itemType === 'Labor').length === 1, 'Teklifte tam olarak bir işçilik kalemi olmalıdır.')
      .refine((items) => items.reduce((sum, i) => sum + (Number.isFinite(i.amount) ? i.amount : 0), 0) > 0, 'Teklif toplamı sıfırdan büyük olmalıdır.'),
    estimatedDays: z
      .number({ error: 'Tahmini süreyi girin.' })
      .int('Gün sayısı tam sayı olmalıdır.')
      .min(1, 'Tahmini süre en az 1 gün olmalıdır.')
      .max(365, 'Tahmini süre en fazla 365 gün olabilir.'),
    note: z.string().trim().max(1000, 'Not en fazla 1000 karakter olabilir.'),
  })

export type OfferForm = z.infer<typeof offerFormSchema>

/** Boş form: tek işçilik satırı. */
export const emptyOfferForm: OfferForm = {
  priceItems: [{ itemType: 'Labor', description: '', amount: 0 }],
  estimatedDays: 1,
  note: '',
}

/** Güncelleme modu: mevcut teklif forma doldurulur. */
export const offerToForm = (offer: MyOffer): OfferForm => ({
  priceItems: offer.priceItems.map((p) => ({ itemType: p.itemType, description: p.description ?? '', amount: p.amount })),
  estimatedDays: offer.estimatedDays,
  note: offer.note ?? '',
})

/** Güncelleme gövdesi (PUT /api/offers/{id}); rapor teklifin kendisinden okunur. */
export const formToUpdateRequest = (form: OfferForm): UpdateOfferRequest => ({
  estimatedDays: form.estimatedDays,
  note: form.note.trim() ? form.note.trim() : null,
  priceItems: form.priceItems.map((p) => ({
    itemType: p.itemType,
    description: p.description.trim() ? p.description.trim() : null,
    amount: p.amount,
  })),
})

export const formToRequest = (reportId: string, form: OfferForm): SubmitOfferRequest => ({ reportId, ...formToUpdateRequest(form) })
