import { useEffect, useState } from 'react'
import { Link as RouterLink, useParams } from 'react-router-dom'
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
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'
import { isApiError } from '../../../shared/errors'
import { formatDate, labelOf } from '../../../shared/format'
import { OfferForm } from '../../offers/components/OfferForm'
import { PriceBreakdown } from '../../offers/components/PriceBreakdown'
import { useSubmitOffer, useUpdateOffer, useWithdrawOffer } from '../../offers/controller/useMyOffers'
import {
  emptyOfferForm,
  formToRequest,
  formToUpdateRequest,
  offerToForm,
  type OfferForm as OfferFormValues,
} from '../../offers/model/offerFormSchema'
import { offerStatusLabels, type MyOffer } from '../../offers/model/types'
import { PhotoGallery } from '../../reports/components/PhotoGallery'
import { reportStatusLabels, severityLabels } from '../../reports/model/types'
import { errorText } from '../../selection/model/errorText'
import { useMechanicJob } from '../controller/useMechanicJobs'

/**
 * UC-03 · Ustanın iş detayı (route /mechanic/jobs/:reportId, view #16): fotoğraflar (endpoint 15, eşleşmiş ustaya açık),
 * hasar listesi, ilçe düzeyinde konum ve teklif formu. Teklif varsa güncelleme modu ve "Teklifi geri çek" görünür.
 * Müşterinin adı, telefonu ve başka ustaların teklifleri bu ekranda yoktur (K-06); iletişim seçim sonrası eşleşme ekranındadır.
 */
export function JobDetailView() {
  const { reportId = '' } = useParams()
  const job = useMechanicJob(reportId)
  const submit = useSubmitOffer(reportId)
  const update = useUpdateOffer(reportId)
  const withdraw = useWithdrawOffer(reportId)
  const [editing, setEditing] = useState(false)
  const [confirmWithdraw, setConfirmWithdraw] = useState(false)

  // Aynı rapora ikinci teklif (alternatif akış 7a): mevcut teklif yüklenir ve ekran güncelleme moduna geçer.
  const alreadyExists = isApiError(submit.error) && submit.error.code === 'OFFER_ALREADY_EXISTS'
  const { refetch } = job
  useEffect(() => {
    if (alreadyExists) void refetch()
  }, [alreadyExists, refetch])

  if (job.isPending) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 8 }}>
        <CircularProgress aria-label="Yükleniyor" />
      </Box>
    )
  }

  if (job.isError || !job.data) {
    return <Alert severity="error">{errorText(job.error, 'İş yüklenemedi.')}</Alert>
  }

  const data = job.data
  const myOffer = data.myOffer
  const canChangeOffer = myOffer?.status === 'Pending' && data.status === 'Open'
  const busy = submit.isPending || update.isPending || withdraw.isPending

  const create = (values: OfferFormValues) => submit.mutate(formToRequest(reportId, values))

  const save = (offer: MyOffer, values: OfferFormValues) =>
    update.mutate({ offerId: offer.id, request: formToUpdateRequest(values) }, { onSuccess: () => setEditing(false) })

  return (
    <Stack spacing={3}>
      <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={2}>
        <Typography variant="h5" component="h1">
          İş detayı
        </Typography>
        <Chip label={labelOf(reportStatusLabels, data.status)} color={data.status === 'Open' ? 'primary' : 'default'} />
      </Stack>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack spacing={0.5}>
          <Typography>
            <strong>Konum:</strong> {data.city}
            {data.district ? ` / ${data.district}` : ''}
          </Typography>
          <Typography>
            <strong>Araç türü:</strong> {data.vehicleTypeName || '-'}
          </Typography>
          <Typography>
            <strong>Rapor tarihi:</strong> {formatDate(data.createdAt, true)}
          </Typography>
          {data.status === 'Open' && (
            <Typography>
              <strong>Son teklif tarihi:</strong> {formatDate(data.expiresAt, true)}
            </Typography>
          )}
          <Typography>
            <strong>Açıklama:</strong> {data.description || '-'}
          </Typography>
        </Stack>
        <Divider sx={{ my: 1.5 }} />
        <Typography variant="subtitle2" gutterBottom>
          Hasar bölgeleri
        </Typography>
        {data.damageItems.length === 0 ? (
          <Typography color="text.secondary">-</Typography>
        ) : (
          <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
            {data.damageItems.map((item) => (
              <Chip
                key={item.damageCategoryId}
                variant="outlined"
                label={`${item.categoryName || '-'} · ${labelOf(severityLabels, item.severity)}`}
              />
            ))}
          </Stack>
        )}
        <Divider sx={{ my: 1.5 }} />
        <Typography variant="subtitle2" gutterBottom>
          Fotoğraflar
        </Typography>
        <PhotoGallery photoIds={data.photoIds} />
      </Paper>

      {myOffer && !editing && (
        <Paper variant="outlined" sx={{ p: 2 }}>
          <Stack spacing={1.5}>
            <Stack direction="row" justifyContent="space-between" alignItems="center">
              <Typography variant="h6" component="h2">
                Teklifim
              </Typography>
              <Chip label={labelOf(offerStatusLabels, myOffer.status)} color={myOffer.status === 'Accepted' ? 'success' : 'default'} />
            </Stack>
            {alreadyExists && <Alert severity="info">Bu rapora daha önce teklif vermişsiniz. Mevcut teklifinizi güncelleyebilirsiniz.</Alert>}
            {withdraw.isError && <Alert severity="error">{errorText(withdraw.error)}</Alert>}
            <PriceBreakdown lines={myOffer.priceItems} total={myOffer.totalPrice} currency={myOffer.currency} />
            <Typography>
              <strong>Tahmini süre:</strong> {myOffer.estimatedDays} gün
            </Typography>
            <Typography>
              <strong>Not:</strong> {myOffer.note || '-'}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              Gönderim: {formatDate(myOffer.createdAt, true)}
              {myOffer.updatedAt ? ` · Son güncelleme: ${formatDate(myOffer.updatedAt, true)}` : ''}
            </Typography>
            {canChangeOffer && (
              <Stack direction="row" spacing={1.5}>
                <Button variant="contained" disabled={busy} onClick={() => setEditing(true)}>
                  Teklifi güncelle
                </Button>
                <Button variant="outlined" color="error" disabled={busy} onClick={() => setConfirmWithdraw(true)}>
                  Teklifi geri çek
                </Button>
              </Stack>
            )}
            {myOffer.status === 'Accepted' && (
              <Button component={RouterLink} to={`/match/${reportId}`} variant="contained" sx={{ alignSelf: 'flex-start' }}>
                Müşteri iletişim bilgileri
              </Button>
            )}
          </Stack>
        </Paper>
      )}

      {myOffer && editing && (
        <OfferForm
          mode="update"
          defaultValues={offerToForm(myOffer)}
          busy={busy}
          error={update.error}
          onSubmit={(values) => save(myOffer, values)}
          onCancel={() => {
            update.reset()
            setEditing(false)
          }}
        />
      )}

      {!myOffer && data.canSubmitOffer && (
        <OfferForm mode="create" defaultValues={emptyOfferForm} busy={busy} error={alreadyExists ? null : submit.error} onSubmit={create} />
      )}

      {!myOffer && !data.canSubmitOffer && <Alert severity="info">Bu rapor artık teklif kabul etmiyor.</Alert>}

      <Dialog open={confirmWithdraw} onClose={withdraw.isPending ? undefined : () => setConfirmWithdraw(false)} maxWidth="xs" fullWidth>
        <DialogTitle>Teklifi geri çek</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Teklifiniz müşterinin listesinden kalkar. Rapor açık kaldığı sürece bu rapora yeniden teklif veremezsiniz.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConfirmWithdraw(false)} disabled={withdraw.isPending}>
            Vazgeç
          </Button>
          <Button
            color="error"
            variant="contained"
            disabled={withdraw.isPending || !myOffer}
            onClick={() => myOffer && withdraw.mutate(myOffer.id, { onSettled: () => setConfirmWithdraw(false) })}
          >
            Geri çek
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}
