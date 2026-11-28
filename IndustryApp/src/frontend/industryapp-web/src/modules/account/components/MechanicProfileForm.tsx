import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useForm } from 'react-hook-form'
import {
  Alert,
  Button,
  Checkbox,
  CircularProgress,
  FormControl,
  FormControlLabel,
  FormGroup,
  FormHelperText,
  FormLabel,
  Grid,
  Stack,
  TextField,
} from '@mui/material'
import type { Me } from '../../../shared/auth'
import { applyServerErrors } from '../../auth/model/applyServerErrors'
import { useDamageCategories } from '../../catalog/controller/useCatalog'
import { errorText } from '../../selection/model/errorText'
import { useUpdateMechanicProfile } from '../controller/useProfile'
import { MAX_DAILY_CAPACITY, mechanicProfileSchema, type MechanicProfileForm as FormValues } from '../model/profileSchemas'

const fields = [
  'fullName', 'phone', 'workshopName', 'city', 'district', 'address', 'latitude', 'longitude', 'specialtyCategoryIds', 'dailyCapacity',
] as const

/**
 * UC-01 · Usta profili (endpoint 9): atölye, adres, konum, uzmanlıklar (hasar ağacının 1. seviyesi) ve günlük kapasite.
 * Vergi numarası değiştirilemez. Kapasite ve uzmanlıklar bir sonraki eşleştirmeden itibaren geçerlidir (PAT-03.3 filtreleri).
 */
export function MechanicProfileForm({ me }: { me: Me }) {
  const categories = useDamageCategories()
  const save = useUpdateMechanicProfile()
  const m = me.mechanic
  const form = useForm<FormValues>({
    resolver: zodResolver(mechanicProfileSchema),
    defaultValues: {
      fullName: me.fullName,
      phone: me.phone,
      workshopName: m?.workshopName ?? '',
      city: m?.city ?? '',
      district: m?.district ?? '',
      address: m?.address ?? '',
      latitude: m?.latitude,
      longitude: m?.longitude,
      specialtyCategoryIds: m?.specialtyCategoryIds ?? [],
      dailyCapacity: m?.dailyCapacity ?? 5,
    },
  })
  const { errors, isDirty } = form.formState

  const onSubmit = form.handleSubmit((values) =>
    save.mutate(values, {
      onSuccess: () => form.reset(values),
      onError: (e) => applyServerErrors(e, fields, form.setError),
    }),
  )

  const text = (name: 'fullName' | 'phone' | 'workshopName' | 'city' | 'district' | 'address') => ({
    ...form.register(name),
    error: Boolean(errors[name]),
    helperText: errors[name]?.message,
  })
  const num = (name: 'latitude' | 'longitude' | 'dailyCapacity') => ({
    ...form.register(name, { valueAsNumber: true }),
    error: Boolean(errors[name]),
    helperText: errors[name]?.message,
  })

  return (
    <Stack component="form" spacing={2} onSubmit={onSubmit} noValidate>
      {save.isError && <Alert severity="error">{errorText(save.error, 'Profil kaydedilemedi.')}</Alert>}
      {save.isSuccess && !isDirty && <Alert severity="success">Profil güncellendi.</Alert>}
      <Grid container spacing={2}>
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="Ad soyad" autoComplete="name" {...text('fullName')} />
        </Grid>
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="Telefon" placeholder="05XXXXXXXXX" inputMode="numeric" {...text('phone')} />
        </Grid>
        <Grid item xs={12} sm={7}>
          <TextField fullWidth label="Atölye adı" {...text('workshopName')} />
        </Grid>
        <Grid item xs={12} sm={5}>
          <TextField fullWidth label="Vergi numarası" value={m?.taxNumber ?? '-'} disabled helperText="Değiştirilemez." />
        </Grid>
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="İl" {...text('city')} />
        </Grid>
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="İlçe" {...text('district')} />
        </Grid>
        <Grid item xs={12}>
          <TextField fullWidth multiline minRows={2} label="Atölye adresi" {...text('address')} />
        </Grid>
        <Grid item xs={6} sm={4}>
          <TextField fullWidth label="Enlem" type="number" inputProps={{ step: 'any' }} InputLabelProps={{ shrink: true }} {...num('latitude')} />
        </Grid>
        <Grid item xs={6} sm={4}>
          <TextField fullWidth label="Boylam" type="number" inputProps={{ step: 'any' }} InputLabelProps={{ shrink: true }} {...num('longitude')} />
        </Grid>
        <Grid item xs={12} sm={4}>
          <TextField
            fullWidth
            label="Günlük kapasite"
            type="number"
            inputProps={{ min: 1, max: MAX_DAILY_CAPACITY, step: 1 }}
            InputLabelProps={{ shrink: true }}
            {...num('dailyCapacity')}
            helperText={errors.dailyCapacity?.message ?? 'Bir günde kabul edebileceğiniz iş sayısı.'}
          />
        </Grid>
      </Grid>

      <Controller
        control={form.control}
        name="specialtyCategoryIds"
        render={({ field, fieldState }) => (
          <FormControl error={Boolean(fieldState.error)} component="fieldset">
            <FormLabel component="legend">Uzmanlık alanları</FormLabel>
            {categories.isPending ? (
              <CircularProgress size={20} aria-label="Kategoriler yükleniyor" />
            ) : categories.isError ? (
              <Alert severity="warning">Hasar kategorileri yüklenemedi.</Alert>
            ) : (
              <FormGroup row>
                {(categories.data ?? []).map((category) => (
                  <FormControlLabel
                    key={category.id}
                    label={category.name}
                    control={
                      <Checkbox
                        checked={field.value.includes(category.id)}
                        onChange={(e) =>
                          field.onChange(
                            e.target.checked ? [...field.value, category.id] : field.value.filter((id: number) => id !== category.id),
                          )
                        }
                      />
                    }
                  />
                ))}
              </FormGroup>
            )}
            {fieldState.error && <FormHelperText>{fieldState.error.message}</FormHelperText>}
          </FormControl>
        )}
      />

      <Button type="submit" variant="contained" disabled={!isDirty || save.isPending} sx={{ alignSelf: 'flex-start' }}>
        Kaydet
      </Button>
    </Stack>
  )
}
