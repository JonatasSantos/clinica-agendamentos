import { useMemo, useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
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

const appointmentSchema = z.object({
  patientName: z.string().min(3, 'Nome do paciente deve ter ao menos 3 caracteres'),
  patientDocument: z.string().min(3, 'Documento do paciente é obrigatório'),
  professionalId: z.string().uuid('Informe um Profissional da saúde válido'),
  startsAt: z.string().min(1, 'Informe data e hora'),
})

type AppointmentFormValues = z.infer<typeof appointmentSchema>

export function AppointmentRegistrationPage() {
  const [currentPage, setCurrentPage] = useState(1)
  const pageSize = 5

  const professionalsQuery = useQuery({
    queryKey: ['professionals'],
    queryFn: async () => {
      const response = await httpClient.get<Array<{ id: string; name: string }>>('/api/professionals')
      return response.data
    },
  })

  const appointmentsQuery = useQuery({
    queryKey: ['appointments'],
    queryFn: async () => {
      const response = await httpClient.get<Array<{
        id: string
        patientName: string
        professionalName: string
        startsAt: string
        endsAt: string
        createdAt: string
      }>>('/api/appointments')
      return response.data
    },
  })

  const form = useForm<AppointmentFormValues>({
    resolver: zodResolver(appointmentSchema),
    defaultValues: {
      patientName: '',
      patientDocument: '',
      professionalId: '',
      startsAt: '',
    },
  })

  const mutation = useMutation({
    mutationFn: async (payload: AppointmentFormValues) => {
      const patientResponse = await httpClient.post<{ id: string }>('/api/patients', {
        name: payload.patientName,
        document: payload.patientDocument,
      })

      await httpClient.post('/api/appointments', {
        patientId: patientResponse.data.id,
        professionalId: payload.professionalId,
        startsAt: new Date(payload.startsAt).toISOString(),
      })
    },
    onSuccess: () => {
      form.reset()
      appointmentsQuery.refetch()
    },
  })

  const onSubmit = form.handleSubmit((values) => mutation.mutate(values))

  const paginatedAppointments = useMemo(
    () => (appointmentsQuery.data ?? []).slice((currentPage - 1) * pageSize, currentPage * pageSize),
    [currentPage, appointmentsQuery.data],
  )
  const totalPages = Math.max(1, Math.ceil((appointmentsQuery.data ?? []).length / pageSize))

  return (
    <Stack spacing={2}>
      <Typography variant="h6">Cadastro e agendamento de consultas</Typography>
      <Typography variant="body2" color="text.secondary">
        Cadastre e consulte os agendamentos realizados.
      </Typography>

      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack component="form" onSubmit={onSubmit} spacing={2}>
          <TextField
            label="Nome do paciente"
            {...form.register('patientName')}
            error={Boolean(form.formState.errors.patientName)}
            helperText={form.formState.errors.patientName?.message}
          />

          <TextField
            label="Documento do paciente"
            {...form.register('patientDocument')}
            error={Boolean(form.formState.errors.patientDocument)}
            helperText={form.formState.errors.patientDocument?.message}
          />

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
          {professionalsQuery.isError && (
            <Alert severity="error">
              {(professionalsQuery.error as any)?.response?.data?.message || 'Não foi possível carregar profissionais.'}
            </Alert>
          )}

          <TextField
            label="Data/hora da consulta"
            type="datetime-local"
            slotProps={{ inputLabel: { shrink: true } }}
            {...form.register('startsAt')}
            error={Boolean(form.formState.errors.startsAt)}
            helperText={form.formState.errors.startsAt?.message}
          />

          <Button type="submit" variant="contained" disabled={mutation.isPending}>
            {mutation.isPending ? 'Agendando...' : 'Adicionar consulta'}
          </Button>
          {mutation.isSuccess && <Alert severity="success">Consulta agendada com sucesso.</Alert>}
          {mutation.isError && <Alert severity="error">{(mutation.error as any)?.response?.data?.message || 'Não foi possível concluir o agendamento.'}</Alert>}
        </Stack>
      </Paper>
      {appointmentsQuery.isError && (
        <Alert severity="error">
          {(appointmentsQuery.error as any)?.response?.data?.message || 'Não foi possível carregar os agendamentos.'}
        </Alert>
      )}

      <Paper variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Paciente</TableCell>
              <TableCell>Profissional da saúde</TableCell>
              <TableCell>Data/hora</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {paginatedAppointments.map((appointment) => (
              <TableRow key={appointment.id}>
                <TableCell>{appointment.patientName}</TableCell>
                <TableCell>{appointment.professionalName}</TableCell>
                <TableCell>{new Date(appointment.startsAt).toLocaleString()}</TableCell>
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
    </Stack>
  )
}
