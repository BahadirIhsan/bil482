import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import { Controller, useFieldArray, useForm, useWatch } from 'react-hook-form'
import { Alert, Box, Button, IconButton, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline'
import { formatMoney } from '../../../shared/format'
import { applyServerErrors } from '../../auth/model/applyServerErrors'
import { errorText } from '../../selection/model/errorText'
import { MAX_PRICE_ITEMS, offerFormSchema, type OfferForm as OfferFormValues } from '../model/offerFormSchema'
import { priceItemLabels, type PriceItemType } from '../model/types'

interface OfferFormProps {
  defaultValues: OfferFormValues
  /** Güncelleme modunda buton metni değişir. */
  mode: 'create' | 'update'
  busy: boolean
  /** Son gönderimin hatası; alan hataları forma, diğerleri üstte gösterilir. */
  error: unknown
  onSubmit: (values: OfferFormValues) => void
  onCancel?: () => void
}

const itemTypes = Object.keys(priceItemLabels) as PriceItemType[]

/**
 * UC-03 · Teklif formu: dinamik fiyat kalemleri (useFieldArray), toplam yazarken anlık hesaplanır, tahmini gün ve not.
 * Toplam backend'de Decorator zinciriyle aynı şekilde kalemlerin toplamıdır (PAT-03.4); ekrandaki toplam yalnızca önizlemedir.
 */
export function OfferForm({ defaultValues, mode, busy, error, onSubmit, onCancel }: OfferFormProps) {
  const form = useForm<OfferFormValues>({ resolver: zodResolver(offerFormSchema), defaultValues })
  const { fields, append, remove } = useFieldArray({ control: form.control, name: 'priceItems' })
  const items = useWatch({ control: form.control, name: 'priceItems' }) ?? []
  const total = items.reduce((sum, item) => sum + (Number.isFinite(item?.amount) ? Number(item.amount) : 0), 0)
  const { errors } = form.formState
  const hasLabor = items.some((item) => item?.itemType === 'Labor')

  const submit = form.handleSubmit(onSubmit)

  // 400 VALIDATION_FAILED alan hataları ilgili alana yazılır; alan karşılığı olmayan hata üstte gösterilir.
  const [serverFieldsApplied, setServerFieldsApplied] = useState(false)
  useEffect(() => {
    setServerFieldsApplied(error ? applyServerErrors(error, ['estimatedDays', 'note', 'priceItems'], form.setError) : false)
  }, [error, form.setError])

  return (
    <Paper variant="outlined" component="form" noValidate onSubmit={submit} sx={{ p: 2 }}>
      <Stack spacing={2}>
        <Typography variant="h6" component="h2">
          {mode === 'create' ? 'Teklif ver' : 'Teklifi güncelle'}
        </Typography>

        {error != null && !serverFieldsApplied && <Alert severity="error">{errorText(error)}</Alert>}

        <Stack spacing={1.5}>
          {fields.map((field, index) => (
            <Stack key={field.id} direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'flex-start' }}>
              <Controller
                control={form.control}
                name={`priceItems.${index}.itemType`}
                render={({ field: select }) => (
                  <TextField select label="Kalem" sx={{ minWidth: 140 }} {...select}>
                    {itemTypes.map((type) => (
                      <MenuItem key={type} value={type}>
                        {priceItemLabels[type]}
                      </MenuItem>
                    ))}
                  </TextField>
                )}
              />
              <TextField
                label="Açıklama"
                fullWidth
                placeholder="ör. Ön tampon değişimi"
                error={!!errors.priceItems?.[index]?.description}
                helperText={errors.priceItems?.[index]?.description?.message}
                {...form.register(`priceItems.${index}.description`)}
              />
              <TextField
                label="Tutar (₺)"
                type="number"
                inputProps={{ min: 0, step: '0.01' }}
                sx={{ minWidth: 140 }}
                error={!!errors.priceItems?.[index]?.amount}
                helperText={errors.priceItems?.[index]?.amount?.message}
                {...form.register(`priceItems.${index}.amount`, { valueAsNumber: true })}
              />
              <IconButton
                aria-label={`${index + 1}. kalemi sil`}
                onClick={() => remove(index)}
                disabled={fields.length === 1 || busy}
                sx={{ alignSelf: 'center' }}
              >
                <DeleteOutlineIcon />
              </IconButton>
            </Stack>
          ))}
        </Stack>

        {errors.priceItems?.root?.message && <Alert severity="warning">{errors.priceItems.root.message}</Alert>}
        {errors.priceItems?.message && <Alert severity="warning">{errors.priceItems.message}</Alert>}

        <Box>
          <Button
            startIcon={<AddIcon />}
            disabled={fields.length >= MAX_PRICE_ITEMS || busy}
            onClick={() => append({ itemType: hasLabor ? 'Parts' : 'Labor', description: '', amount: 0 })}
          >
            Kalem ekle
          </Button>
        </Box>

        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} aria-live="polite">
          Toplam: {formatMoney(total)}
        </Typography>

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
          <TextField
            label="Tahmini süre (gün)"
            type="number"
            inputProps={{ min: 1, max: 365, step: 1 }}
            sx={{ minWidth: 180, maxWidth: { sm: 200 } }}
            error={!!errors.estimatedDays}
            helperText={errors.estimatedDays?.message}
            {...form.register('estimatedDays', { valueAsNumber: true })}
          />
          <TextField
            label="Not (isteğe bağlı)"
            fullWidth
            multiline
            minRows={2}
            error={!!errors.note}
            helperText={errors.note?.message ?? 'Müşteri teklifinizle birlikte görür.'}
            {...form.register('note')}
          />
        </Stack>

        <Stack direction="row" spacing={1.5}>
          <Button type="submit" variant="contained" disabled={busy}>
            {mode === 'create' ? 'Teklifi gönder' : 'Güncellemeyi kaydet'}
          </Button>
          {onCancel && (
            <Button onClick={onCancel} disabled={busy}>
              Vazgeç
            </Button>
          )}
        </Stack>
      </Stack>
    </Paper>
  )
}
