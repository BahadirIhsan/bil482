// YA-01 · Yönetim: usta onayı (endpoint 37–39) ve hasar kategorisi yönetimi (endpoint 40–41).
import type { MechanicStatus } from '../../../shared/auth'

/** Onay listesindeki usta (endpoint 37). */
export interface PendingMechanic {
  mechanicId: string
  fullName: string
  email: string
  workshopName: string
  taxNumber: string
  city: string
  district: string
  address: string
  approvalStatus: MechanicStatus
  rejectionReason: string | null
  specialtyCategoryIds: number[]
  createdAt: string
}

/** Pasifler dahil kategori ağacı düğümü (GET /api/admin/damage-categories). */
export interface AdminCategoryNode {
  id: number
  parentId: number | null
  code: string
  name: string
  level: number
  sortOrder: number
  isActive: boolean
  children: AdminCategoryNode[]
}

export interface CreateCategoryRequest {
  parentId: number | null
  code: string
  name: string
  sortOrder: number
}

export interface UpdateCategoryRequest {
  name: string
  sortOrder: number
}

/** Ağaç en fazla 3 seviyelidir (backend DamageCategory.MaxLevel). */
export const MAX_CATEGORY_LEVEL = 3

export const adminKeys = {
  mechanics: ['admin', 'mechanics'] as const,
  mechanicList: (status: MechanicStatus | 'All', page: number) => ['admin', 'mechanics', status, page] as const,
  categories: ['admin', 'categories'] as const,
}
