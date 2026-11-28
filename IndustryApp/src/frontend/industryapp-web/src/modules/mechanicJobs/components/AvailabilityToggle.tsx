import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Alert, Stack, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material'
import { errorText } from '../../selection/model/errorText'
import { useSetAvailability } from '../controller/useMechanicJobs'
import { useMe } from '../../account/controller/useProfile'
import { accountKeys } from '../../account/model/types'

/**
 * Müsaitlik (endpoint 10). Müsait olmayan usta yeni eşleştirmelere girmez; verdiği teklifler ve kazandığı işler etkilenmez.
 * Güncel değer GET /api/account/me yanıtındaki mechanic.isAvailable'dan okunur; kayıttan sonra me ve panel yenilenir.
 */
export function AvailabilityToggle() {
  const setAvailability = useSetAvailability()
  const queryClient = useQueryClient()
  const me = useMe()
  const [chosen, setChosen] = useState<boolean | null>(null)
  const value = chosen ?? me.data?.mechanic?.isAvailable ?? null

  const change = (next: boolean | null) => {
    if (next === null || next === value) return
    setAvailability.mutate(next, {
      onSuccess: () => {
        setChosen(next)
        void queryClient.invalidateQueries({ queryKey: accountKeys.me })
        void queryClient.invalidateQueries({ queryKey: accountKeys.dashboard })
      },
    })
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
