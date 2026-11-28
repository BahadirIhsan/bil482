import type { ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import { Alert, Button, Card, CardContent, Grid, Skeleton, Stack, Typography } from '@mui/material'
import { errorText } from '../../selection/model/errorText'
import { useDashboard } from '../controller/useDashboard'
import { quickActionIcons, quickActionRoutes } from '../model/menuRegistry'
import type { DashboardQuickAction, DashboardSummaryCard } from '../model/types'

interface DashboardSummaryProps {
  /** Route'a gitmeyen hızlı işlemler (ör. usta müsaitlik anahtarı) için çizim; null dönerse işlem gösterilmez. */
  renderAction?: (action: DashboardQuickAction) => ReactNode
  /** Özel çizilecek kartlar (ör. "Müsait" kartı müsaitlik anahtarıyla birlikte gösterilir). */
  hiddenCards?: string[]
}

const cardValue = (card: DashboardSummaryCard) => (card.max != null ? `${card.value} / ${card.max}` : String(card.value))

/**
 * Rol panelinin özet kartları ve hızlı işlemleri (PAT-01.2). Hangi kartların ve işlemlerin görüneceğine backend'deki
 * rol fabrikası karar verir; bu bileşen yalnızca çizer.
 */
export function DashboardSummary({ renderAction, hiddenCards = [] }: DashboardSummaryProps) {
  const navigate = useNavigate()
  const dashboard = useDashboard()

  if (dashboard.isPending)
    return (
      <Grid container spacing={2}>
        {[0, 1, 2].map((i) => (
          <Grid item xs={12} sm={4} key={i}>
            <Skeleton variant="rounded" height={96} />
          </Grid>
        ))}
      </Grid>
    )
  if (dashboard.isError) return <Alert severity="error">{errorText(dashboard.error, 'Panel yüklenemedi.')}</Alert>

  const cards = dashboard.data.summary.filter((c) => !hiddenCards.includes(c.key))

  return (
    <Stack spacing={2.5}>
      <Grid container spacing={2}>
        {cards.map((card) => (
          <Grid item xs={12} sm={6} md={12 / Math.min(cards.length, 4)} key={card.key}>
            <Card variant="outlined" sx={{ height: '100%' }}>
              <CardContent>
                <Typography variant="body2" color="text.secondary">
                  {card.label}
                </Typography>
                <Typography variant="h4" component="p" sx={{ mt: 0.5 }}>
                  {cardValue(card)}
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} alignItems={{ sm: 'center' }}>
        {dashboard.data.quickActions.map((action) => {
          const route = quickActionRoutes[action.key]
          if (route) {
            const Icon = quickActionIcons[action.key]
            return (
              <Button key={action.key} variant="contained" startIcon={Icon ? <Icon /> : undefined} onClick={() => navigate(route)}>
                {action.label}
              </Button>
            )
          }
          return renderAction ? <Stack key={action.key}>{renderAction(action)}</Stack> : null
        })}
      </Stack>
    </Stack>
  )
}
