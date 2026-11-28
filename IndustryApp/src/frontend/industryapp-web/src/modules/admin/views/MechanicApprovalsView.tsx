import { useMemo, useState } from 'react'
import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  MenuItem,
  Pagination,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'
import { mechanicStatusLabels, type MechanicStatus } from '../../../shared/auth'
import { formatDate, labelOf } from '../../../shared/format'
import { useDamageCategories } from '../../catalog/controller/useCatalog'
import { errorText } from '../../selection/model/errorText'
import { useApproveMechanic, useMechanicApprovals, useRejectMechanic } from '../controller/useMechanicApprovals'
import type { PendingMechanic } from '../model/types'

const statusFilters: (MechanicStatus | 'All')[] = ['PendingApproval', 'Rejected', 'Approved', 'All']

const statusColor: Record<MechanicStatus, 'default' | 'success' | 'warning' | 'error'> = {
  PendingApproval: 'warning',
  Approved: 'success',
  Rejected: 'error',
  Suspended: 'default',
}

const MAX_REASON_LENGTH = 500

/**
 * YA-01 · Usta onayları (route /admin/mechanics, view #19): bekleyenler tablosu, onay ve gerekçeli ret dialog'u.
 * Onaylanan veya reddedilen usta uygulama içi ve e-posta bildirimi alır; kurallar sunucudadır (MechanicProfile).
 */
export function MechanicApprovalsView() {
  const [status, setStatus] = useState<MechanicStatus | 'All'>('PendingApproval')
  const [page, setPage] = useState(1)
  const [toReject, setToReject] = useState<PendingMechanic | null>(null)
  const [reason, setReason] = useState('')

  const mechanics = useMechanicApprovals(status, page)
  const categories = useDamageCategories()
  const approve = useApproveMechanic()
  const reject = useRejectMechanic()

  // Uzmanlıklar hasar ağacının 1. seviyesidir; kimlik → ad eşlemesi katalogdan.
  const specialtyNames = useMemo(
    () => new Map((categories.data ?? []).map((c) => [c.id, c.name])),
    [categories.data],
  )

  const busy = approve.isPending || reject.isPending
  const actionError = approve.error ?? reject.error
  const trimmedReason = reason.trim()

  const closeReject = () => {
    setToReject(null)
    setReason('')
    reject.reset()
  }

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ sm: 'center' }} spacing={2}>
        <Typography variant="h5" component="h1">
          Usta onayları
        </Typography>
        <TextField
          select
          size="small"
          label="Durum"
          value={status}
          onChange={(event) => {
            setStatus(event.target.value as MechanicStatus | 'All')
            setPage(1)
          }}
          sx={{ minWidth: 200 }}
        >
          {statusFilters.map((s) => (
            <MenuItem key={s} value={s}>
              {s === 'All' ? 'Tümü' : mechanicStatusLabels[s]}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      {actionError && !toReject && <Alert severity="error">{errorText(actionError)}</Alert>}

      {mechanics.isPending ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
          <CircularProgress aria-label="Yükleniyor" />
        </Box>
      ) : mechanics.isError ? (
        <Alert severity="error">{errorText(mechanics.error, 'Ustalar yüklenemedi.')}</Alert>
      ) : mechanics.data.items.length === 0 ? (
        <Alert severity="info">{status === 'PendingApproval' ? 'Onay bekleyen usta yok.' : 'Bu durumda usta yok.'}</Alert>
      ) : (
        <Stack spacing={1.5}>
          <TableContainer component={Paper} variant="outlined">
            <Table size="small" aria-label="Ustalar">
              <TableHead>
                <TableRow>
                  <TableCell>Usta</TableCell>
                  <TableCell>Atölye</TableCell>
                  <TableCell>Konum</TableCell>
                  <TableCell>Uzmanlıklar</TableCell>
                  <TableCell>Başvuru</TableCell>
                  <TableCell>Durum</TableCell>
                  <TableCell align="right">İşlem</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {mechanics.data.items.map((m) => (
                  <TableRow key={m.mechanicId}>
                    <TableCell>
                      <Typography variant="body2">{m.fullName}</Typography>
                      <Typography variant="caption" color="text.secondary">
                        {m.email}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2">{m.workshopName}</Typography>
                      <Typography variant="caption" color="text.secondary">
                        VKN {m.taxNumber}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2">
                        {m.city} / {m.district}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {m.address}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap">
                        {m.specialtyCategoryIds.map((id) => (
                          <Chip key={id} size="small" variant="outlined" label={specialtyNames.get(id) ?? '-'} />
                        ))}
                      </Stack>
                    </TableCell>
                    <TableCell>{formatDate(m.createdAt, true)}</TableCell>
                    <TableCell>
                      <Chip size="small" label={labelOf(mechanicStatusLabels, m.approvalStatus)} color={statusColor[m.approvalStatus]} />
                      {m.rejectionReason && (
                        <Typography variant="caption" color="text.secondary" display="block">
                          Gerekçe: {m.rejectionReason}
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell align="right">
                      <Stack direction="row" spacing={1} justifyContent="flex-end">
                        {(m.approvalStatus === 'PendingApproval' || m.approvalStatus === 'Rejected') && (
                          <Button size="small" variant="contained" disabled={busy} onClick={() => approve.mutate(m.mechanicId)}>
                            Onayla
                          </Button>
                        )}
                        {m.approvalStatus === 'PendingApproval' && (
                          <Button size="small" color="error" disabled={busy} onClick={() => setToReject(m)}>
                            Reddet
                          </Button>
                        )}
                      </Stack>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          {mechanics.data.totalPages > 1 && (
            <Pagination page={page} count={mechanics.data.totalPages} onChange={(_, value) => setPage(value)} sx={{ alignSelf: 'center' }} />
          )}
        </Stack>
      )}

      <Dialog open={toReject !== null} onClose={reject.isPending ? undefined : closeReject} maxWidth="sm" fullWidth>
        <DialogTitle>Başvuruyu reddet</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <DialogContentText>
              <strong>{toReject?.workshopName}</strong> ({toReject?.fullName}) başvurusunu reddetmek üzeresiniz. Gerekçe ustaya
              bildirim ve e-postayla olduğu gibi gönderilir.
            </DialogContentText>
            {reject.isError && <Alert severity="error">{errorText(reject.error)}</Alert>}
            <TextField
              label="Ret gerekçesi"
              multiline
              minRows={3}
              autoFocus
              value={reason}
              onChange={(event) => setReason(event.target.value)}
              inputProps={{ maxLength: MAX_REASON_LENGTH }}
              helperText={`${reason.length}/${MAX_REASON_LENGTH}`}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={closeReject} disabled={reject.isPending}>
            Vazgeç
          </Button>
          <Button
            color="error"
            variant="contained"
            disabled={reject.isPending || trimmedReason.length === 0 || !toReject}
            onClick={() => toReject && reject.mutate({ mechanicId: toReject.mechanicId, reason: trimmedReason }, { onSuccess: closeReject })}
          >
            Reddet
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
