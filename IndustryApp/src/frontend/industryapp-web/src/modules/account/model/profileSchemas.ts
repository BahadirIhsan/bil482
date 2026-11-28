import { z } from 'zod'

/** Profil formları; kurallar backend'deki ProfileValidators.cs ile aynıdır (asıl kontrol sunucudadır). */
const fullName = z.string().trim().min(1, 'Ad soyad zorunludur.').max(150, 'Ad soyad en fazla 150 karakter olabilir.')
const phone = z.string().trim().regex(/^05\d{9}$/, 'Telefon 05XXXXXXXXX biçiminde olmalıdır.')

export const customerProfileSchema = z.object({
  fullName,
  phone,
  city: z.string().trim().min(1, 'İl zorunludur.').max(50),
  district: z.string().trim().max(80),
})
export type CustomerProfileForm = z.infer<typeof customerProfileSchema>

export const MAX_DAILY_CAPACITY = 50

export const mechanicProfileSchema = z.object({
  fullName,
  phone,
  workshopName: z.string().trim().min(1, 'Atölye adı zorunludur.').max(150),
  city: z.string().trim().min(1, 'İl zorunludur.').max(50),
  district: z.string().trim().min(1, 'İlçe zorunludur.').max(80),
  address: z.string().trim().min(1, 'Adres zorunludur.').max(300),
  latitude: z.number({ error: 'Enlem girin.' }).min(-90, 'Enlem -90 ile 90 arasında olmalıdır.').max(90, 'Enlem -90 ile 90 arasında olmalıdır.'),
  longitude: z.number({ error: 'Boylam girin.' }).min(-180, 'Boylam -180 ile 180 arasında olmalıdır.').max(180, 'Boylam -180 ile 180 arasında olmalıdır.'),
  specialtyCategoryIds: z.array(z.number()).min(1, 'En az bir uzmanlık seçilmelidir.'),
  dailyCapacity: z
    .number({ error: 'Günlük kapasite girin.' })
    .int('Tam sayı girin.')
    .min(1, `Günlük kapasite 1 ile ${MAX_DAILY_CAPACITY} arasında olmalıdır.`)
    .max(MAX_DAILY_CAPACITY, `Günlük kapasite 1 ile ${MAX_DAILY_CAPACITY} arasında olmalıdır.`),
})
export type MechanicProfileForm = z.infer<typeof mechanicProfileSchema>
