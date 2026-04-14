import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { renderWithProviders } from '../../../test/render-with-providers'
import { AppointmentRegistrationPage } from './appointment-registration-page'
import { httpClient } from '../../../shared/lib/http-client'

vi.mock('../../../shared/lib/http-client', () => ({
  httpClient: {
    post: vi.fn(),
    get: vi.fn(),
  },
}))

describe('AppointmentRegistrationPage', () => {
  afterEach(() => {
    vi.clearAllMocks()
  })

  it('creates patient and then schedules appointment', async () => {
    const user = userEvent.setup()
    const professionalId = '550e8400-e29b-41d4-a716-446655440000'

    vi.mocked(httpClient.post)
      .mockResolvedValueOnce({ data: { id: 'patient-id-123' } })
      .mockResolvedValueOnce({ data: {} })
    vi.mocked(httpClient.get).mockResolvedValue({ data: [{ id: professionalId, name: 'Dra Joana' }] })

    renderWithProviders(<AppointmentRegistrationPage />)

    await user.type(screen.getByLabelText('Nome do paciente'), 'Maria')
    await user.type(screen.getByLabelText('Documento do paciente'), '12345678900')
    await user.selectOptions(screen.getByLabelText('Profissional da saude'), professionalId)
    await user.type(screen.getByLabelText('Data/hora da consulta'), '2026-04-14T09:00')
    await user.click(screen.getByRole('button', { name: 'Adicionar consulta' }))

    await waitFor(() => {
      expect(httpClient.post).toHaveBeenNthCalledWith(1, '/api/patients', {
        name: 'Maria',
        document: '12345678900',
      })
      expect(httpClient.post).toHaveBeenNthCalledWith(
        2,
        '/api/appointments',
        expect.objectContaining({
          patientId: 'patient-id-123',
          professionalId,
        }),
      )
    })
  })
})
