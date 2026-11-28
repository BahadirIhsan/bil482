import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { catalogKeys } from '../../catalog/model/types'
import { adminApi } from '../model/adminApi'
import { adminKeys, type CreateCategoryRequest, type UpdateCategoryRequest } from '../model/types'

/** YA-01 · Pasifler dahil hasar ağacı. */
export function useAdminCategories() {
  return useQuery({ queryKey: adminKeys.categories, queryFn: adminApi.categoryTree })
}

/**
 * Kategori değişince admin ağacı ve bu tarayıcıdaki katalog önbelleği birlikte yenilenir. Sunucu önbelleğini backend
 * temizler (CatalogCacheKeys.DamageTree), böylece rapor sihirbazı değişikliği hemen görür.
 */
function useInvalidateCategories() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: adminKeys.categories }),
      queryClient.invalidateQueries({ queryKey: catalogKeys.damageCategories }),
    ])
}

export function useCreateCategory() {
  const invalidate = useInvalidateCategories()
  return useMutation({ mutationFn: (request: CreateCategoryRequest) => adminApi.createCategory(request), onSuccess: invalidate })
}

export function useUpdateCategory() {
  const invalidate = useInvalidateCategories()
  return useMutation({
    mutationFn: ({ id, request }: { id: number; request: UpdateCategoryRequest }) => adminApi.updateCategory(id, request),
    onSuccess: invalidate,
  })
}

export function useSetCategoryActive() {
  const invalidate = useInvalidateCategories()
  return useMutation({
    mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) => adminApi.setCategoryActive(id, isActive),
    onSuccess: invalidate,
  })
}
