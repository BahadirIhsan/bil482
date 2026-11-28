import {
  Alert,
  Chip,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material'
import { mechanicStatusLabels, roleLabels } from '../../../shared/auth'
import { formatDate, labelOf } from '../../../shared/format'
import { PageLoader } from '../../../shared/ui/PageLoader'
import { errorText } from '../../selection/model/errorText'
import { CustomerProfileForm } from '../components/CustomerProfileForm'
import { MechanicProfileForm } from '../components/MechanicProfileForm'
import { useMe } from '../controller/useProfile'

/**
 * Profil (route /profile, view #5, UC-01). Role göre müşteri veya usta formu (endpoint 8, 9), onay durumu çipi ve sözleşme
 * onay geçmişi (hangi sürüm, hangi tarih; FR-01.2). Telefon tek kaynakta tutulduğu için eşleşme ekranı yeni numarayı gösterir.
 */
export function ProfileView() {
  const me = useMe()

  if (me.isPending) return <PageLoader />
  if (me.isError) return <Alert severity="error">{errorText(me.error, 'Profil yüklenemedi.')}</Alert>

  const data = me.data
  const consents = data.consents ?? []

  return (
    <Stack spacing={2.5} sx={{ maxWidth: 760 }}>
      <Typography variant="h5" component="h1">
        Profil
      </Typography>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap" useFlexGap>
          <Typography>
            <strong>E-posta:</strong> {data.email || '-'}
          </Typography>
          {data.roles.map((role) => (
            <Chip key={role} size="small" label={labelOf(roleLabels, role)} />
          ))}
          {data.mechanicStatus && (
            <Chip
              size="small"
              variant="outlined"
              color={data.mechanicStatus === 'Approved' ? 'success' : data.mechanicStatus === 'Rejected' ? 'error' : 'warning'}
              label={labelOf(mechanicStatusLabels, data.mechanicStatus)}
            />
          )}
        </Stack>
        {data.mechanic?.rejectionReason && (
          <Alert severity="error" sx={{ mt: 1.5 }}>
            Ret gerekçesi: {data.mechanic.rejectionReason}
          </Alert>
        )}
      </Paper>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography variant="h6" component="h2" gutterBottom>
          Bilgilerim
        </Typography>
        {data.mechanic ? (
          <MechanicProfileForm me={data} />
        ) : data.customer ? (
          <CustomerProfileForm me={data} />
        ) : (
          <Typography color="text.secondary">
            {data.fullName || '-'} · {data.phone || '-'}
          </Typography>
        )}
      </Paper>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography variant="h6" component="h2" gutterBottom>
          Onayladığım sözleşmeler
        </Typography>
        {consents.length === 0 ? (
          <Typography color="text.secondary">-</Typography>
        ) : (
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Sözleşme</TableCell>
                <TableCell>Sürüm</TableCell>
                <TableCell>Onay tarihi</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {consents.map((c) => (
                <TableRow key={`${c.code}-${c.version}`}>
                  <TableCell>{c.title}</TableCell>
                  <TableCell>{c.version}</TableCell>
                  <TableCell>{formatDate(c.acceptedAt, true)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </Paper>
    </Stack>
  )
}
