import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useNavigate } from 'react-router-dom'
import { useMutation } from '@tanstack/react-query'
import { httpClient } from '../../../shared/lib/http-client'
import { setTokens } from '../lib/token-store'
import { Alert, Box, Button, Paper, Stack, TextField, Typography } from '@mui/material'

const loginSchema = z.object({
  username: z.string().min(1, 'Username is required'),
  password: z.string().min(1, 'Password is required'),
})

type LoginFormValues = z.infer<typeof loginSchema>

type LoginResponse = {
  accessToken: string
  refreshToken: string
}

export function LoginPage() {
  const navigate = useNavigate()
  const form = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      username: '',
      password: '',
    },
  })

  const loginMutation = useMutation({
    mutationFn: async (payload: LoginFormValues) => {
      const response = await httpClient.post<LoginResponse>('/api/auth/login', payload)
      return response.data
    },
    onSuccess: (data) => {
      setTokens(data.accessToken, data.refreshToken)
      navigate('/workspace')
    },
  })

  const onSubmit = form.handleSubmit((values) => {
    loginMutation.mutate(values)
  })

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2 }}>
      <Paper elevation={5} sx={{ p: 4, maxWidth: 460, width: '100%', borderRadius: 3 }}>
        <Stack component="form" onSubmit={onSubmit} spacing={2}>
          <Typography variant="h4" sx={{ fontWeight: 700 }}>Clínica Agendamentos</Typography>
          <Typography color="text.secondary">Entre para continuar</Typography>

          <TextField
            label="Username"
            {...form.register('username')}
            error={Boolean(form.formState.errors.username)}
            helperText={form.formState.errors.username?.message}
          />
          <TextField
            label="Password"
            type="password"
            {...form.register('password')}
            error={Boolean(form.formState.errors.password)}
            helperText={form.formState.errors.password?.message}
          />

          <Button type="submit" variant="contained" disabled={loginMutation.isPending}>
            {loginMutation.isPending ? 'Signing in...' : 'Sign in'}
          </Button>
          {loginMutation.isError && (
            <Alert severity="error">
              {(loginMutation.error as any)?.response?.data?.message || 'Unable to authenticate. Check your credentials.'}
            </Alert>
          )}
        </Stack>
      </Paper>
    </Box>
  )
}
