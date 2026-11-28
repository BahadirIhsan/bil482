import { useNavigate } from 'react-router-dom'
import { Alert, Button, Stack, Typography } from '@mui/material'
import { DashboardSummary } from '../../account/components/DashboardSummary'
import { useDashboard } from '../../account/controller/useDashboard'

/**
 * Yönetim paneli (route /admin, view #18, YA-01). Özet kartları (onay bekleyen usta, son 24 saatte açılan rapor, başarısız
 * bildirim) AdminDashboardFactory'den gelir (PAT-01.2). Başarısız bildirim sayısı Failed + CircuitOpen teslim kayıtlarıdır;
 * e-posta sağlayıcısı çöktüğünde Circuit Breaker'ın (PAT-03.6) etkisi burada görünür.
 */
export function AdminDashboardView() {
  const navigate = useNavigate()
  const dashboard = useDashboard()
  const failed = dashboard.data?.summary.find((c) => c.key === 'admin.failedDeliveries')?.value ?? 0

  return (
    <Stack spacing={3} sx={{ maxWidth: 960 }}>
      <Typography variant="h5" component="h1">
        Yönetim paneli
      </Typography>
      <DashboardSummary />
      {failed > 0 && (
        <Alert severity="warning">
          Son 24 saatte {failed} bildirim e-posta kanalından gönderilemedi. Uygulama içi bildirimler etkilenmez; SMTP ayarlarını
          kontrol edin.
        </Alert>
      )}
      <Button variant="outlined" onClick={() => navigate('/admin/categories')} sx={{ alignSelf: 'flex-start' }}>
        Hasar kategorilerini yönet
      </Button>
    </Stack>
  )
}
