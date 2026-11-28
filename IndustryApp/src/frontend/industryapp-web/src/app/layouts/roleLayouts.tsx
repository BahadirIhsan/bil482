import { primaryRole, useAuth } from '../../shared/auth'
import { useDashboard } from '../../modules/account/controller/useDashboard'
import { toMenuLinks } from '../../modules/account/model/menuRegistry'
import { AppShell, type MenuLink } from './AppShell'

/**
 * Rol menüleri backend'deki Abstract Factory'den (PAT-01.2, GET /api/account/dashboard) gelir; menuRegistry.ts her
 * anahtarı ikon ve route'a eşler, bilinmeyen anahtar gösterilmez. Profil ve bildirimler hesap menüsünde de vardır;
 * üst çubukta yalnızca rolün iş ekranları gösterilir.
 */
const topBarHidden = /\.(notifications|profile)$/

function useRoleMenu(enabled = true): MenuLink[] {
  const dashboard = useDashboard(enabled)
  return toMenuLinks(dashboard.data?.menu ?? []).filter((item) => !topBarHidden.test(item.key))
}

// Onay bekleyen usta yalnızca durum ekranını görür; panel uçları ona henüz açık değildir.
const pendingMechanicMenu: MenuLink[] = [{ to: '/mechanic/pending', label: 'Hesap durumu' }]

export function CustomerLayout() {
  return <AppShell area="Müşteri" menu={useRoleMenu()} />
}

export function MechanicLayout() {
  const { user } = useAuth()
  const approved = user?.mechanicStatus === 'Approved'
  const menu = useRoleMenu(approved)
  return <AppShell area="Usta" menu={approved ? menu : pendingMechanicMenu} />
}

export function AdminLayout() {
  return <AppShell area="Yönetim" menu={useRoleMenu()} />
}

/** Rol bağımsız sayfalar (profil, bildirimler, eşleşme) kullanıcının kendi rol layout'unda açılır. */
export function RoleLayout() {
  const { user } = useAuth()
  switch (primaryRole(user)) {
    case 'Admin':
      return <AdminLayout />
    case 'Mechanic':
      return <MechanicLayout />
    default:
      return <CustomerLayout />
  }
}
