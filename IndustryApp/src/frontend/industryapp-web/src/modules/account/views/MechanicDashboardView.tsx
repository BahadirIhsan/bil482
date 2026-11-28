import { useNavigate } from 'react-router-dom'
import { Button, Paper, Stack, Typography } from '@mui/material'
import { useAuth } from '../../../shared/auth'
import { AvailabilityToggle } from '../../mechanicJobs/components/AvailabilityToggle'
import { DashboardSummary } from '../components/DashboardSummary'

/**
 * Usta paneli (route /mechanic, view #13). Özet kartları (yeni iş, bekleyen teklif, bugün kabul edilen / günlük kapasite)
 * ve "Müsaitliği değiştir" hızlı işlemi MechanicDashboardFactory'den gelir (PAT-01.2). Müsaitlik anahtarı endpoint 10'u çağırır.
 */
export function MechanicDashboardView() {
  const { user } = useAuth()
  const navigate = useNavigate()

  return (
    <Stack spacing={3} sx={{ maxWidth: 960 }}>
      <Typography variant="h5" component="h1">
        Hoş geldiniz{user?.fullName ? `, ${user.fullName}` : ''}
      </Typography>
      <DashboardSummary
        hiddenCards={['mechanic.available']}
        renderAction={(action) =>
          action.key === 'mechanic.toggleAvailability' ? (
            <Paper variant="outlined" sx={{ p: 1.5 }}>
              <AvailabilityToggle />
            </Paper>
          ) : null
        }
      />
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
        <Button variant="contained" onClick={() => navigate('/mechanic/jobs')}>
          Yeni işlere bak
        </Button>
        <Button variant="outlined" onClick={() => navigate('/mechanic/offers')}>
          Tekliflerim
        </Button>
      </Stack>
    </Stack>
  )
}
