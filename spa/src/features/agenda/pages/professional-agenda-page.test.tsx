import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { renderWithProviders } from '../../../test/render-with-providers'
import { ProfessionalAgendaPage } from './professional-agenda-page'
import { httpClient } from '../../../shared/lib/http-client'

vi.mock('../../../shared/lib/http-client', () => ({
  httpClient: {
    get: vi.fn(),
  },
}))

describe('ProfessionalAgendaPage', () => {
  afterEach(() => {
    vi.clearAllMocks()
  })

  it('loads agenda and renders returned appointments', async () => {
    const user = userEvent.setup()
    const professionalId = '550e8400-e29b-41d4-a716-446655440000'

    vi.mocked(httpClient.get)
      .mockResolvedValueOnce({
        data: [{ id: professionalId, name: 'Dra Joana' }],
      })
      .mockResolvedValueOnce({
        data: [
          {
            id: 'a1',
            patientId: 'patient-abc',
            professionalId,
            startsAt: '2026-04-14T09:00:00Z',
            endsAt: '2026-04-14T09:30:00Z',
          },
        ],
      })

    renderWithProviders(<ProfessionalAgendaPage />)

    await screen.findByRole('option', { name: 'Dra Joana' })
    await user.selectOptions(screen.getByLabelText('Profissional da saude'), professionalId)
    await user.type(screen.getByLabelText('Dia da agenda'), '2026-04-14')
    await user.click(screen.getByRole('button', { name: 'Buscar agenda' }))

    await waitFor(() => {
      expect(httpClient.get).toHaveBeenNthCalledWith(
        2,
        `/api/professionals/${professionalId}/agenda`,
        {
          params: {
            day: '2026-04-14',
          },
        },
      )
      expect(screen.getByText('patient-abc')).toBeInTheDocument()
    })
  })
})
