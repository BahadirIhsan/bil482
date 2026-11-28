import type { SvgIconComponent } from '@mui/icons-material'
import AddCircleOutlineIcon from '@mui/icons-material/AddCircleOutline'
import AssignmentIcon from '@mui/icons-material/Assignment'
import BuildIcon from '@mui/icons-material/Build'
import CategoryIcon from '@mui/icons-material/Category'
import DashboardIcon from '@mui/icons-material/Dashboard'
import DescriptionIcon from '@mui/icons-material/Description'
import HowToRegIcon from '@mui/icons-material/HowToReg'
import LocalOfferIcon from '@mui/icons-material/LocalOffer'
import NotificationsIcon from '@mui/icons-material/Notifications'
import PersonIcon from '@mui/icons-material/Person'
import type { DashboardMenuItem } from './types'

export interface MenuRoute {
  to: string
  icon: SvgIconComponent
  /** true ise yalnızca tam yol eşleşmesinde aktif görünür. */
  end?: boolean
}

/**
 * Backend'deki Abstract Factory'nin (PAT-01.2) ürettiği menü anahtarlarını ikon ve route'a eşler (SDD 10, UI kuralları).
 * Etiketler backend'den gelir; burada olmayan bir anahtar gösterilmez. Yeni menü öğesi = fabrikada bir satır + burada bir satır.
 */
export const menuRegistry: Record<string, MenuRoute> = {
  'customer.home': { to: '/customer', icon: DashboardIcon, end: true },
  'customer.reports': { to: '/customer/reports', icon: DescriptionIcon, end: true },
  'customer.newReport': { to: '/customer/reports/new', icon: AddCircleOutlineIcon },
  'customer.notifications': { to: '/notifications', icon: NotificationsIcon },
  'customer.profile': { to: '/profile', icon: PersonIcon },
  'mechanic.home': { to: '/mechanic', icon: DashboardIcon, end: true },
  'mechanic.jobs': { to: '/mechanic/jobs', icon: BuildIcon },
  'mechanic.offers': { to: '/mechanic/offers', icon: LocalOfferIcon },
  'mechanic.notifications': { to: '/notifications', icon: NotificationsIcon },
  'mechanic.profile': { to: '/profile', icon: PersonIcon },
  'admin.home': { to: '/admin', icon: DashboardIcon, end: true },
  'admin.mechanics': { to: '/admin/mechanics', icon: HowToRegIcon },
  'admin.categories': { to: '/admin/categories', icon: CategoryIcon },
  'admin.notifications': { to: '/notifications', icon: NotificationsIcon },
  'admin.profile': { to: '/profile', icon: PersonIcon },
}

/** Hızlı işlemlerden route'a gidenler; usta müsaitlik anahtarı panelde bileşen olarak çizilir. */
export const quickActionRoutes: Record<string, string> = {
  'customer.createReport': '/customer/reports/new',
  'admin.reviewPending': '/admin/mechanics',
}

export const quickActionIcons: Record<string, SvgIconComponent> = {
  'customer.createReport': AddCircleOutlineIcon,
  'admin.reviewPending': AssignmentIcon,
}

/** Bilinmeyen anahtarları atar; kalanları layout menüsüne çevirir. */
export function toMenuLinks(items: DashboardMenuItem[]) {
  return items.flatMap((item) => {
    const route = menuRegistry[item.key]
    return route ? [{ key: item.key, label: item.label, ...route }] : []
  })
}
