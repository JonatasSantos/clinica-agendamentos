import { useMemo, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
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

const professionalSchema = z.object({
  name: z.string().min(3, 'Nome deve conter ao menos 3 caracteres'),
  specialty: z.string().min(3, 'Especialidade deve conter ao menos 3 caracteres'),
})

type ProfessionalFormValues = z.infer<typeof professionalSchema>
type Professional = {
  id: string
  name: string
  specialty: string
  createdAt: string
}

export function ProfessionalRegistrationPage() {
  const [editingId, setEditingId] = useState<string | null>(null)
  const [isFormOpen, setIsFormOpen] = useState(false)
  const [currentPage, setCurrentPage] = useState(1)
  const pageSize = 5
  const queryClient = useQueryClient()

  const professionalsQuery = useQuery({
    queryKey: ['professionals'],
    queryFn: async () => {
      const response = await httpClient.get<Professional[]>('/api/professionals')
      return response.data
    },
  })

  const form = useForm<ProfessionalFormValues>({
    resolver: zodResolver(professionalSchema),
    defaultValues: {
      name: '',
      specialty: '',
    },
  })

  const mutation = useMutation({
    mutationFn: async (payload: ProfessionalFormValues) => {
      if (editingId) {
        await httpClient.put(`/api/professionals/${editingId}`, payload)
        return
      }

      await httpClient.post('/api/professionals', payload)
    },
    onSuccess: async () => {
      form.reset()
      setEditingId(null)
      setIsFormOpen(false)
      await queryClient.invalidateQueries({ queryKey: ['professionals'] })
    },
  })

  const onSubmit = form.handleSubmit((values) => mutation.mutate(values))
  const professionals = professionalsQuery.data ?? []
  const totalPages = Math.max(1, Math.ceil(professionals.length / pageSize))
  const paginatedProfessionals = useMemo(
    () => professionals.slice((currentPage - 1) * pageSize, currentPage * pageSize),
    [currentPage, professionals],
  )

  const handleAdd = () => {
    setEditingId(null)
    form.reset({ name: '', specialty: '' })
    setIsFormOpen(true)
  }

  const handleEdit = (professional: Professional) => {
    setEditingId(professional.id)
    form.reset({ name: professional.name, specialty: professional.specialty })
    setIsFormOpen(true)
  }

  const deleteMutation = useMutation({
    mutationFn: async (id: string) => {
      await httpClient.delete(`/api/professionals/${id}`)
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['professionals'] })
    },
  })

  return (
    <Stack spacing={2}>
      <Typography variant="h6">Cadastro de profissionais da saúde</Typography>
      <Box>
        <Button variant="contained" onClick={handleAdd}>Adicionar profissional</Button>
      </Box>

      {isFormOpen && (
        <Paper variant="outlined" sx={{ p: 2 }}>
          <Stack component="form" onSubmit={onSubmit} spacing={2}>
            <TextField
              label="Nome"
              {...form.register('name')}
              error={Boolean(form.formState.errors.name)}
              helperText={form.formState.errors.name?.message}
            />
            <TextField
              label="Especialidade"
              {...form.register('specialty')}
              error={Boolean(form.formState.errors.specialty)}
              helperText={form.formState.errors.specialty?.message}
            />
            <Stack direction="row" spacing={1}>
              <Button type="submit" variant="contained" disabled={mutation.isPending}>
                {mutation.isPending ? 'Salvando...' : editingId ? 'Salvar edição' : 'Salvar profissional'}
              </Button>
              <Button type="button" variant="outlined" onClick={() => setIsFormOpen(false)}>
                Cancelar
              </Button>
            </Stack>
            {mutation.isError && (
              <Alert severity="error">
                {(mutation.error as any)?.response?.data?.message || 'Falha ao salvar profissional.'}
              </Alert>
            )}
          </Stack>
        </Paper>
      )}

      <Paper variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Nome</TableCell>
              <TableCell>Especialidade</TableCell>
              <TableCell align="right">Ações</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {paginatedProfessionals.map((professional) => (
              <TableRow key={professional.id}>
                <TableCell>{professional.name}</TableCell>
                <TableCell>{professional.specialty}</TableCell>
                <TableCell align="right">
                  <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
                    <Button size="small" onClick={() => handleEdit(professional)}>Editar</Button>
                    <Button
                      size="small"
                      color="error"
                      onClick={() => deleteMutation.mutate(professional.id)}
                      disabled={deleteMutation.isPending}
                    >
                      Deletar
                    </Button>
                  </Stack>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>
      {deleteMutation.isError && (
        <Alert severity="error">
          {(deleteMutation.error as any)?.response?.data?.message || 'Falha ao excluir profissional.'}
        </Alert>
      )}

      <Box sx={{ display: 'flex', justifyContent: 'center' }}>
        <Pagination
          page={currentPage}
          count={totalPages}
          onChange={(_, page) => setCurrentPage(page)}
          color="primary"
        />
      </Box>

      {professionalsQuery.isLoading && <Typography>Carregando profissionais...</Typography>}
      {professionalsQuery.isError && <Alert severity="error">Não foi possível carregar profissionais.</Alert>}
    </Stack>
  )
}
