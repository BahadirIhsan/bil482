import { useState } from 'react'
import { Alert, Stack, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material'
import { errorText } from '../../selection/model/errorText'
import { useSetAvailability } from '../controller/useMechanicJobs'

/**
 * Müsaitlik (endpoint 10). Müsait olmayan usta yeni eşleştirmelere girmez; verdiği teklifler ve kazandığı işler etkilenmez.
 * Güncel değer hesap uçlarında henüz dönmediği için seçim kaydedildikten sonra gösterilir.
 */
export function AvailabilityToggle() {
  const setAvailability = useSetAvailability()
  const [value, setValue] = useState<boolean | null>(null)

  const change = (next: boolean | null) => {
    if (next === null || next === value) return
    setAvailability.mutate(next, { onSuccess: () => setValue(next) })
  }

  return (
    <Stack spacing={1} alignItems={{ xs: 'stretch', sm: 'flex-end' }}>
      <Stack direction="row" spacing={1} alignItems="center">
        <Typography variant="body2" color="text.secondary">
          Müsaitlik:
        </Typography>
        <ToggleButtonGroup
          size="small"
          exclusive
          value={value}
          onChange={(_, next: boolean | null) => change(next)}
          disabled={setAvailability.isPending}
          aria-label="Müsaitlik"
        >
          <ToggleButton value={true}>Yeni iş alıyorum</ToggleButton>
          <ToggleButton value={false}>Şu an müsait değilim</ToggleButton>
        </ToggleButtonGroup>
      </Stack>
      {setAvailability.isError && <Alert severity="error">{errorText(setAvailability.error, 'Müsaitlik kaydedilemedi.')}</Alert>}
      {setAvailability.isSuccess && value === false && (
        <Typography variant="caption" color="text.secondary">
          Yeni işler size iletilmeyecek. Mevcut teklifleriniz geçerli kalır.
        </Typography>
      )}
    </Stack>
  )
}
