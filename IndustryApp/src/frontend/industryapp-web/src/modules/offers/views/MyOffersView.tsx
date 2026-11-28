import { useState } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import {
  Alert,
  Box,
  Card,
  CardActionArea,
  CardContent,
  Chip,
  CircularProgress,
  MenuItem,
  Pagination,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import { formatDate, formatMoney, labelOf } from '../../../shared/format'
import { reportStatusLabels } from '../../reports/model/types'
import { errorText } from '../../selection/model/errorText'
import { useMyOffers } from '../controller/useMyOffers'
import { offerStatusLabels, type OfferStatus } from '../model/types'

const statusColor: Record<OfferStatus, 'default' | 'success' | 'warning'> = {
  Pending: 'warning',
  Accepted: 'success',
  NotSelected: 'default',
  Withdrawn: 'default',
  Closed: 'default',
}

const statusFilters = ['All', 'Pending', 'Accepted', 'NotSelected', 'Withdrawn'] as const
type StatusFilter = (typeof statusFilters)[number]

/** UC-03 · "Tekliflerim" (route /mechanic/offers, view #17): durum filtresiyle, en yeni önce. Satır iş detayına gider. */
export function MyOffersView() {
  const [status, setStatus] = useState<StatusFilter>('All')
  const [page, setPage] = useState(1)
  const offers = useMyOffers(status, page)

  return (
    <Stack spacing={3}>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ sm: 'center' }} spacing={2}>
        <Typography variant="h5" component="h1">
          Tekliflerim
        </Typography>
        <TextField
          select
          size="small"
          label="Durum"
          value={status}
          onChange={(event) => {
            setStatus(event.target.value as StatusFilter)
            setPage(1)
          }}
          sx={{ minWidth: 200 }}
        >
          {statusFilters.map((s) => (
            <MenuItem key={s} value={s}>
              {s === 'All' ? 'Tümü' : offerStatusLabels[s]}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      {offers.isPending ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
          <CircularProgress aria-label="Yükleniyor" />
        </Box>
      ) : offers.isError ? (
        <Alert severity="error">{errorText(offers.error, 'Teklifler yüklenemedi.')}</Alert>
      ) : offers.data.items.length === 0 ? (
        <Alert severity="info">
          {status === 'All' ? 'Henüz teklif vermediniz. Yeni işler "İşler" ekranında listelenir.' : 'Bu durumda teklifiniz yok.'}
        </Alert>
      ) : (
        <Stack spacing={1.5}>
          {offers.data.items.map((offer) => (
            <Card key={offer.id} variant="outlined">
              <CardActionArea component={RouterLink} to={`/mechanic/jobs/${offer.reportId}`}>
                <CardContent>
                  <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={1}>
                    <Box>
                      <Typography variant="subtitle1">
                        {offer.city}
                        {offer.district ? ` / ${offer.district}` : ''} · {formatMoney(offer.totalPrice, offer.currency)}
                      </Typography>
                      <Typography variant="body2" color="text.secondary">
                        {offer.estimatedDays} gün · Gönderim: {formatDate(offer.createdAt, true)}
                        {offer.updatedAt ? ` · Güncelleme: ${formatDate(offer.updatedAt, true)}` : ''}
                      </Typography>
                    </Box>
                    <Stack direction="row" spacing={1} alignItems="center">
                      <Chip size="small" variant="outlined" label={`Rapor: ${labelOf(reportStatusLabels, offer.reportStatus)}`} />
                      <Chip size="small" label={labelOf(offerStatusLabels, offer.status)} color={statusColor[offer.status]} />
                    </Stack>
                  </Stack>
                </CardContent>
              </CardActionArea>
            </Card>
          ))}
          {offers.data.totalPages > 1 && (
            <Pagination page={page} count={offers.data.totalPages} onChange={(_, value) => setPage(value)} sx={{ alignSelf: 'center' }} />
          )}
        </Stack>
      )}
    </Stack>
  )
}
