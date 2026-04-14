import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { useQuery } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { httpClient } from '../../../shared/lib/http-client'
import {
  Alert,
  Box,
  Button,
  Pagination,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  TextField,
  Typography,
} from '@mui/material'

const agendaSchema = z.object({
  professionalId: z.string().uuid('Informe um ProfessionalId valido'),
  day: z.string().min(1, 'Informe o dia da agenda'),
})

type AgendaFormValues = z.infer<typeof agendaSchema>

type AgendaItem = {
  id: string
  patientName: string
  professionalName: string
  startsAt: string
  endsAt: string
  createdAt: string
}

export function ProfessionalAgendaPage() {
  const [appointments, setAppointments] = useState<AgendaItem[]>([])
  const [currentPage, setCurrentPage] = useState(1)
  const pageSize = 5
  const professionalsQuery = useQuery({
    queryKey: ['professionals'],
    queryFn: async () => {
      const response = await httpClient.get<Array<{ id: string; name: string }>>('/api/professionals')
      return response.data
    },
  })
  const form = useForm<AgendaFormValues>({
    resolver: zodResolver(agendaSchema),
    defaultValues: {
      professionalId: '',
      day: '',
    },
  })

  const mutation = useMutation({
    mutationFn: async (payload: AgendaFormValues) => {
      const response = await httpClient.get<AgendaItem[]>(
        `/api/professionals/${payload.professionalId}/agenda`,
        {
          params: {
            day: payload.day,
          },
        },
      )
      return response.data
    },
    onSuccess: (result) => setAppointments(result),
  })

  const onSubmit = form.handleSubmit((values) => mutation.mutate(values))
  const totalPages = Math.max(1, Math.ceil(appointments.length / pageSize))
  const paginatedAppointments = appointments.slice((currentPage - 1) * pageSize, currentPage * pageSize)

  return (
    <Stack spacing={2}>
      <Typography variant="h6">Agenda do profissional</Typography>
      <Typography variant="body2" color="text.secondary">
        Consulta de agendamentos por profissional e data.
      </Typography>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack component="form" onSubmit={onSubmit} spacing={2}>
          <TextField
            label="Profissional da saúde"
            select
            slotProps={{ select: { native: true } }}
            {...form.register('professionalId')}
            error={Boolean(form.formState.errors.professionalId)}
            helperText={form.formState.errors.professionalId?.message}
          >
            <option value=""></option>
            {(professionalsQuery.data ?? []).map((professional) => (
              <option key={professional.id} value={professional.id}>
                {professional.name}
              </option>
            ))}
          </TextField>

          <TextField
            label="Dia da agenda"
            type="date"
            slotProps={{ inputLabel: { shrink: true } }}
            {...form.register('day')}
            error={Boolean(form.formState.errors.day)}
            helperText={form.formState.errors.day?.message}
          />

          <Button type="submit" variant="contained" disabled={mutation.isPending}>
            {mutation.isPending ? 'Consultando...' : 'Buscar agenda'}
          </Button>
          {mutation.isError && <Alert severity="error">{(mutation.error as any)?.response?.data?.message || 'Não foi possível carregar a agenda.'}</Alert>}
          {professionalsQuery.isError && (
            <Alert severity="error">
              {(professionalsQuery.error as any)?.response?.data?.message || 'Não foi possível carregar os profissionais.'}
            </Alert>
          )}
        </Stack>
      </Paper>

      <Paper variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Inicio</TableCell>
              <TableCell>Fim</TableCell>
              <TableCell>Paciente</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {paginatedAppointments.map((appointment) => (
              <TableRow key={appointment.id}>
                <TableCell>{new Date(appointment.startsAt).toLocaleString()}</TableCell>
                <TableCell>{new Date(appointment.endsAt).toLocaleString()}</TableCell>
                <TableCell>{appointment.patientName}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>
      <Box sx={{ display: 'flex', justifyContent: 'center' }}>
        <Pagination
          page={currentPage}
          count={totalPages}
          onChange={(_, page) => setCurrentPage(page)}
          color="primary"
        />
      </Box>
      {appointments.length === 0 && <Typography>Nenhuma consulta encontrada para os filtros informados.</Typography>}
    </Stack>
  )
}
