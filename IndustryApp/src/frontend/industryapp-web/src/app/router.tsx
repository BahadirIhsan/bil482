import { createBrowserRouter } from 'react-router-dom'
import { RequireRole } from '../shared/auth'
import { ComingSoon } from '../shared/ui/ComingSoon'
import { CustomerDashboardView } from '../modules/account/views/CustomerDashboardView'
import { MechanicPendingApprovalView } from '../modules/account/views/MechanicPendingApprovalView'
import { ProfileView } from '../modules/account/views/ProfileView'
import { LoginView } from '../modules/auth/views/LoginView'
import { RegisterCustomerView } from '../modules/auth/views/RegisterCustomerView'
import { RegisterMechanicView } from '../modules/auth/views/RegisterMechanicView'
import { RegisterRoleSelectView } from '../modules/auth/views/RegisterRoleSelectView'
import { CategoryAdminView } from '../modules/admin/views/CategoryAdminView'
import { MechanicApprovalsView } from '../modules/admin/views/MechanicApprovalsView'
import { MatchView } from '../modules/contacts/views/MatchView'
import { JobDetailView } from '../modules/mechanicJobs/views/JobDetailView'
import { JobsView } from '../modules/mechanicJobs/views/JobsView'
import { NotificationsView } from '../modules/notifications/views/NotificationsView'
import { MyOffersView } from '../modules/offers/views/MyOffersView'
import { CreateReportWizardView } from '../modules/reports/views/CreateReportWizardView'
import { CustomerReportDetailView } from '../modules/reports/views/CustomerReportDetailView'
import { MyReportsView } from '../modules/reports/views/MyReportsView'
import { ErrorView } from '../modules/system/views/ErrorView'
import { AdminLayout, CustomerLayout, MechanicLayout, RoleLayout } from './layouts/roleLayouts'
import { PublicLayout } from './layouts/PublicLayout'
import { HomeRedirect } from './HomeRedirect'

/**
 * T-14.3 route'ları. Usta iş ekranları (15–17) ve yönetim ekranları (19, 20) UC-03 / YA-01 ile eklendi; panel
 * ekranları hangi sürümde geleceğini söyleyen yer tutucudur.
 */
export const router = createBrowserRouter([
  { path: '/', element: <HomeRedirect /> },
  {
    element: <PublicLayout />,
    children: [
      { path: '/login', element: <LoginView /> },
      { path: '/register', element: <RegisterRoleSelectView /> },
      { path: '/register/customer', element: <RegisterCustomerView /> },
      { path: '/register/mechanic', element: <RegisterMechanicView /> },
    ],
  },
  {
    element: (
      <RequireRole>
        <RoleLayout />
      </RequireRole>
    ),
    children: [
      { path: '/profile', element: <ProfileView /> },
      { path: '/notifications', element: <NotificationsView /> },
      { path: '/match/:reportId', element: <MatchView /> },
      { path: '/403', element: <ErrorView code={403} /> },
    ],
  },
  {
    element: (
      <RequireRole roles={['Customer']}>
        <CustomerLayout />
      </RequireRole>
    ),
    children: [
      { path: '/customer', element: <CustomerDashboardView /> },
      { path: '/customer/reports', element: <MyReportsView /> },
      { path: '/customer/reports/new', element: <CreateReportWizardView /> },
      { path: '/customer/reports/:reportId', element: <CustomerReportDetailView /> },
    ],
  },
  {
    element: (
      <RequireRole roles={['Mechanic']}>
        <MechanicLayout />
      </RequireRole>
    ),
    children: [{ path: '/mechanic/pending', element: <MechanicPendingApprovalView /> }],
  },
  {
    element: (
      <RequireRole roles={['Mechanic']} requireApprovedMechanic>
        <MechanicLayout />
      </RequireRole>
    ),
    children: [
      { path: '/mechanic', element: <ComingSoon title="Usta paneli" release="v0.4" /> },
      { path: '/mechanic/jobs', element: <JobsView /> },
      { path: '/mechanic/jobs/:reportId', element: <JobDetailView /> },
      { path: '/mechanic/offers', element: <MyOffersView /> },
    ],
  },
  {
    element: (
      <RequireRole roles={['Admin']}>
        <AdminLayout />
      </RequireRole>
    ),
    children: [
      { path: '/admin', element: <ComingSoon title="Yönetim paneli" release="v0.4" /> },
      { path: '/admin/mechanics', element: <MechanicApprovalsView /> },
      { path: '/admin/categories', element: <CategoryAdminView /> },
    ],
  },
  { path: '*', element: <ErrorView code={404} /> },
])
