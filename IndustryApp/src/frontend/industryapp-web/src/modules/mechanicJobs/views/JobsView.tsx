import { useState } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import {
  Alert,
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  CircularProgress,
  Pagination,
  Snackbar,
  Stack,
  Tab,
  Tabs,
  Typography,
} from '@mui/material'
import { formatDate, formatMoney, labelOf } from '../../../shared/format'
import { offerStatusLabels } from '../../offers/model/types'
import { reportStatusLabels } from '../../reports/model/types'
import { errorText } from '../../selection/model/errorText'
import { AvailabilityToggle } from '../components/AvailabilityToggle'
import { useMechanicJobs } from '../controller/useMechanicJobs'
import { jobFilterLabels, type MechanicJobFilter } from '../model/types'

const filters = Object.keys(jobFilterLabels) as MechanicJobFilter[]

const emptyText: Record<MechanicJobFilter, string> = {
  New: 'Şu an size iletilmiş yeni iş yok. Uzmanlığınıza uyan yeni bir rapor açıldığında burada görünür.',
  Offered: 'Karar bekleyen teklifiniz yok.',
  Won: 'Henüz seçilen bir teklifiniz yok.',
  Lost: 'Seçilmeyen teklifiniz yok.',
}

/** Bildirim yükündeki rapor kimliği; yük yoksa veya bozuksa undefined. */
function reportIdOf(payload: string | null | undefined): string | undefined {
  if (!payload) return undefined
  try {
    return (JSON.parse(payload) as { reportId?: string }).reportId
  } catch {
    return undefined
  }
}

/**
 * UC-03 · Ustanın iş listesi (route /mechanic/jobs, view #15): sekmeler Yeni / Teklif verdiklerim / Kazandıklarım /
 * Kaybettiklerim. NEW_JOB bildirimi gelince liste yenilenir ve pop-up çıkar. Başka ustaların teklifleri hiçbir yerde görünmez.
 */
export function JobsView() {
  const navigate = useNavigate()
  const [filter, setFilter] = useState<MechanicJobFilter>('New')
  const [page, setPage] = useState(1)
  const { jobs, newJobAlert, dismissNewJobAlert } = useMechanicJobs(filter, page)

  const changeFilter = (next: MechanicJobFilter) => {
    setFilter(next)
    setPage(1)
  }

  const openNewJob = () => {
    const reportId = reportIdOf(newJobAlert?.payload)
    dismissNewJobAlert()
    if (reportId) navigate(`/mechanic/jobs/${reportId}`)
    else changeFilter('New')
  }

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ sm: 'center' }} spacing={2}>
        <Typography variant="h5" component="h1">
          İşler
        </Typography>
        <AvailabilityToggle />
      </Stack>

      <Tabs value={filter} onChange={(_, value: MechanicJobFilter) => changeFilter(value)} variant="scrollable" allowScrollButtonsMobile>
        {filters.map((f) => (
          <Tab key={f} value={f} label={jobFilterLabels[f]} />
        ))}
      </Tabs>

      {jobs.isPending ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
          <CircularProgress aria-label="Yükleniyor" />
        </Box>
      ) : jobs.isError ? (
        <Alert severity="error">{errorText(jobs.error, 'İşler yüklenemedi.')}</Alert>
      ) : jobs.data.items.length === 0 ? (
        <Alert severity="info">{emptyText[filter]}</Alert>
      ) : (
        <Stack spacing={1.5}>
          {jobs.data.items.map((job) => (
            <Card key={job.reportId} variant="outlined">
              <CardActionArea component={RouterLink} to={`/mechanic/jobs/${job.reportId}`}>
                <CardContent>
                  <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={1}>
                    <Box>
                      <Typography variant="subtitle1">
                        {job.city}
                        {job.district ? ` / ${job.district}` : ''} · {job.vehicleTypeName || '-'}
                      </Typography>
                      <Typography variant="body2" color="text.secondary">
                        {job.damageCount} hasar bölgesi · Bildirim: {formatDate(job.notifiedAt, true)}
                        {job.reportStatus === 'Open' ? ` · Son teklif: ${formatDate(job.expiresAt, true)}` : ''}
                      </Typography>
                    </Box>
                    <Stack direction="row" spacing={1} alignItems="center" useFlexGap flexWrap="wrap">
                      {job.viewedAt === null && <Chip size="small" color="primary" label="Yeni" />}
                      {job.myOfferTotalPrice != null && (
                        <Chip size="small" variant="outlined" label={`Teklifim ${formatMoney(job.myOfferTotalPrice)}`} />
                      )}
                      {job.myOfferStatus && <Chip size="small" label={labelOf(offerStatusLabels, job.myOfferStatus)} />}
                      {job.reportStatus !== 'Open' && (
                        <Chip size="small" variant="outlined" label={labelOf(reportStatusLabels, job.reportStatus)} />
                      )}
                    </Stack>
                  </Stack>
                </CardContent>
              </CardActionArea>
            </Card>
          ))}
          {jobs.data.totalPages > 1 && (
            <Pagination page={page} count={jobs.data.totalPages} onChange={(_, value) => setPage(value)} sx={{ alignSelf: 'center' }} />
          )}
        </Stack>
      )}

      <Snackbar
        open={newJobAlert !== null}
        autoHideDuration={8000}
        onClose={dismissNewJobAlert}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
        message={newJobAlert?.title ?? 'Yeni iş'}
        action={
          <Button color="inherit" size="small" onClick={openNewJob}>
            Görüntüle
          </Button>
        }
      />
    </Stack>
  )
}
