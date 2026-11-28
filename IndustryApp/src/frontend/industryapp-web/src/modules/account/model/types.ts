// UC-01 · Rol paneli (GET /api/account/dashboard, endpoint 7) ve profil düzenleme (PUT, endpoint 8, 9).

/** Menü, özet ve hızlı işlemler aynı fabrika ailesinden gelir (Abstract Factory, PAT-01.2). */
export interface DashboardResponse {
  role: string
  menu: DashboardMenuItem[]
  summary: DashboardSummaryCard[]
  quickActions: DashboardQuickAction[]
}

export interface DashboardMenuItem {
  key: string
  label: string
}

export interface DashboardSummaryCard {
  key: string
  label: string
  value: number
  max: number | null
}

export interface DashboardQuickAction {
  key: string
  label: string
}

export interface UpdateCustomerProfileRequest {
  fullName: string
  phone: string
  city: string
  district: string | null
}

export interface UpdateMechanicProfileRequest {
  fullName: string
  phone: string
  workshopName: string
  city: string
  district: string
  address: string
  latitude: number
  longitude: number
  specialtyCategoryIds: number[]
  dailyCapacity: number
}

export const accountKeys = {
  me: ['account', 'me'] as const,
  dashboard: ['account', 'dashboard'] as const,
}
