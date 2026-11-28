import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Alert, Button, Grid, Stack, TextField } from '@mui/material'
import type { Me } from '../../../shared/auth'
import { applyServerErrors } from '../../auth/model/applyServerErrors'
import { errorText } from '../../selection/model/errorText'
import { useUpdateCustomerProfile } from '../controller/useProfile'
import { customerProfileSchema, type CustomerProfileForm as FormValues } from '../model/profileSchemas'

const fields = ['fullName', 'phone', 'city', 'district'] as const

/** UC-01 · Müşteri profili (endpoint 8): ad, telefon, il, ilçe. E-posta değiştirilemez. */
export function CustomerProfileForm({ me }: { me: Me }) {
  const save = useUpdateCustomerProfile()
  const form = useForm<FormValues>({
    resolver: zodResolver(customerProfileSchema),
    defaultValues: {
      fullName: me.fullName,
      phone: me.phone,
      city: me.customer?.city ?? '',
      district: me.customer?.district ?? '',
    },
  })
  const { errors, isDirty } = form.formState

  const onSubmit = form.handleSubmit((values) =>
    save.mutate(
      { ...values, district: values.district || null },
      {
        onSuccess: () => form.reset(values),
        onError: (e) => applyServerErrors(e, fields, form.setError),
      },
    ),
  )

  const text = (name: (typeof fields)[number]) => ({
    ...form.register(name),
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
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="İl" {...text('city')} />
        </Grid>
        <Grid item xs={12} sm={6}>
          <TextField fullWidth label="İlçe" {...text('district')} />
        </Grid>
      </Grid>
      <Button type="submit" variant="contained" disabled={!isDirty || save.isPending} sx={{ alignSelf: 'flex-start' }}>
        Kaydet
      </Button>
    </Stack>
  )
}
