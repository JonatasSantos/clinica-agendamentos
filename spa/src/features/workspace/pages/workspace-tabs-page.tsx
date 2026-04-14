import { useState } from 'react'
import { Link } from 'react-router-dom'
import { AppBar, Box, Container, Paper, Tab, Tabs, Typography } from '@mui/material'
import { ProfessionalRegistrationPage } from '../../professionals/pages/professional-registration-page'
import { AppointmentRegistrationPage } from '../../appointments/pages/appointment-registration-page'
import { ProfessionalAgendaPage } from '../../agenda/pages/professional-agenda-page'

export function WorkspaceTabsPage() {
  const [tabIndex, setTabIndex] = useState(0)

  return (
    <Container maxWidth="lg" sx={{ py: 4 }}>
      <Box sx={{ p: 3 }}>
        <Typography variant="h5" sx={{ fontWeight: 700 }} gutterBottom>
          Central de Agendamentos
        </Typography>
        <Link to="/dashboard">Voltar para página principal</Link>
      </Box>
      <Paper elevation={3} sx={{ borderRadius: 3, overflow: 'hidden' }}>
        <AppBar position="static" color="primary">
          <Tabs value={tabIndex} onChange={(_, value) => setTabIndex(value)} variant="fullWidth" sx={{ '& .MuiTab-root': { color: 'white' } }}>
            <Tab label="Profissionais da saúde" />
            <Tab label="Cadastro e agendamento" />
            <Tab label="Agenda do profissional" />
          </Tabs>
        </AppBar>

        <Box sx={{ px: 3, pb: 3 }}>
          {tabIndex === 0 && <ProfessionalRegistrationPage />}
          {tabIndex === 1 && <AppointmentRegistrationPage />}
          {tabIndex === 2 && <ProfessionalAgendaPage />}
        </Box>
      </Paper>
    </Container>
  )
}
