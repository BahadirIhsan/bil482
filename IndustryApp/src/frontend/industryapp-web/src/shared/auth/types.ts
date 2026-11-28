// UC-01 · Oturum tipleri (POST /api/auth/login, /refresh — endpoint 3, 4; GET /api/account/me — endpoint 6).

export type Role = 'Customer' | 'Mechanic' | 'Admin'

export type MechanicStatus = 'PendingApproval' | 'Approved' | 'Rejected' | 'Suspended'

export interface AuthUser {
  id: string
  fullName: string
  email: string
  roles: Role[]
  mechanicStatus: MechanicStatus | null
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  user: AuthUser
}

export interface CustomerProfile {
  city: string
  district: string | null
}

export interface MechanicProfile {
  workshopName: string
  taxNumber: string
  city: string
  district: string
  address: string
  latitude: number
  longitude: number
  specialtyCategoryIds: number[]
  dailyCapacity: number
  isAvailable: boolean
  approvalStatus: MechanicStatus
  rejectionReason: string | null
}

export interface Consent {
  code: string
  title: string
  version: string
  acceptedAt: string
}

/** GET /api/account/me (endpoint 6). v1.0: rolün profil alanları ve sözleşme onay geçmişi. */
export interface Me extends AuthUser {
  phone: string
  customer: CustomerProfile | null
  mechanic: MechanicProfile | null
  consents: Consent[] | null
}

export const roleLabels: Record<Role, string> = {
  Customer: 'Müşteri',
  Mechanic: 'Usta',
  Admin: 'Yönetici',
}

export const mechanicStatusLabels: Record<MechanicStatus, string> = {
  PendingApproval: 'Onay bekliyor',
  Approved: 'Onaylı',
  Rejected: 'Reddedildi',
  Suspended: 'Askıya alındı',
}
