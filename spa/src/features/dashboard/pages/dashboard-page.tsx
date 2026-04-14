import { useNavigate } from 'react-router-dom'
import { Box, Button, Paper, Stack, Typography } from '@mui/material'
import { httpClient } from '../../../shared/lib/http-client'
import { clearTokens, getRefreshToken } from '../../auth/lib/token-store'

export function DashboardPage() {
  const navigate = useNavigate()

  const handleLogout = async () => {
    const refreshToken = getRefreshToken()
    if (refreshToken) {
      await httpClient.post('/api/auth/logout', { refreshToken })
    }

    clearTokens()
    navigate('/login')
  }

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2 }}>
      <Paper elevation={4} sx={{ p: 4, maxWidth: 520, width: '100%', borderRadius: 3 }}>
        <Stack spacing={2}>
          <Typography variant="h4" sx={{ fontWeight: 700 }}>Clinica Agendamentos</Typography>
          <Typography color="text.secondary">
            Agende sua consulta e gerencie seus compromissos de forma fácil e rápida. Clique no botão abaixo para acessar a central de agendamentos e começar a organizar sua agenda médica hoje mesmo!
          </Typography>
          <Button variant="contained" onClick={() => navigate('/workspace')}>
            Abrir central de agendamentos
          </Button>
          <Button variant="outlined" color="inherit" onClick={handleLogout}>
            Logout
          </Button>
        </Stack>
      </Paper>
    </Box>
  )
}
