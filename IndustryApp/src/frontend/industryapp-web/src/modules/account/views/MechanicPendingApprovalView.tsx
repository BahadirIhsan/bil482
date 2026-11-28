import { Navigate, Link as RouterLink } from 'react-router-dom'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { mechanicStatusLabels, useAuth } from '../../../shared/auth'
import { labelOf } from '../../../shared/format'
import { refreshAccessToken } from '../../../shared/http/axiosClient'
import { useRealtimeEvent } from '../../../shared/realtime'
import type { NotificationCreated } from '../../notifications/model/types'
import { useMe } from '../controller/useProfile'

/** Onay veya ret bildirimi gelince token hemen yenilenir; yeni mechanic_status claim'i sayfayı kendiliğinden yönlendirir. */
const statusChangeTypes = new Set(['MECHANIC_APPROVED', 'MECHANIC_REJECTED'])

/**
 * Onaysız usta ekranı (route /mechanic/pending, view #14). Onay token'daki mechanic_status claim'indedir; yönetici onayı
 * bildirimi (MECHANIC_APPROVED) gelince token yenilenir ve usta çıkış yapmadan iş ekranlarına geçer (YA-01, rehber 3.11).
 * Reddedilen usta gerekçeyi burada görür (YA-01 a); profilini düzeltip yöneticinin yeniden onaylamasını bekleyebilir.
 */
export function MechanicPendingApprovalView() {
  const { user, logout } = useAuth()
  const me = useMe()
  useRealtimeEvent<NotificationCreated>('notification.created', (payload) => {
    if (!statusChangeTypes.has(payload.type)) return
    void refreshAccessToken()
    void me.refetch()
  })
  const reason = me.data?.mechanic?.rejectionReason
  if (user?.mechanicStatus === 'Approved') return <Navigate to="/mechanic" replace />

  return (
    <Stack spacing={2} sx={{ maxWidth: 560 }}>
      <Typography variant="h5" component="h1">
        Hesap durumu: {labelOf(mechanicStatusLabels, user?.mechanicStatus)}
      </Typography>
      {user?.mechanicStatus === 'Rejected' || user?.mechanicStatus === 'Suspended' ? (
        <Alert severity="error">
          Hesabınız şu an iş bildirimi alamıyor.
          {reason ? ` Gerekçe: ${reason}` : ' Ayrıntı için yöneticiyle iletişime geçin.'} Bilgilerinizi profil sayfasından
          güncelleyebilirsiniz.
        </Alert>
      ) : (
        <Alert severity="info">
          Hesabınız yönetici onayı bekliyor. Onaylandığında bu sayfa kendiliğinden iş ekranına geçer; ayrıca e-posta ile de
          bilgilendirilirsiniz.
        </Alert>
      )}
      <Stack direction="row" spacing={1.5}>
        <Button variant="contained" component={RouterLink} to="/profile">
          Profilim
        </Button>
        <Button variant="outlined" onClick={() => void logout()}>
          Çıkış yap
        </Button>
      </Stack>
    </Stack>
  )
}
