import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { renderWithProviders } from '../../../test/render-with-providers'
import { ProfessionalRegistrationPage } from './professional-registration-page'
import { httpClient } from '../../../shared/lib/http-client'

vi.mock('../../../shared/lib/http-client', () => ({
  httpClient: {
    post: vi.fn(),
    get: vi.fn(),
  },
}))

describe('ProfessionalRegistrationPage', () => {
  afterEach(() => {
    vi.clearAllMocks()
  })

  it('submits the form and calls professionals endpoint', async () => {
    vi.mocked(httpClient.post).mockResolvedValue({ data: {} })
    vi.mocked(httpClient.get).mockResolvedValue({ data: [] })
    const user = userEvent.setup()

    renderWithProviders(<ProfessionalRegistrationPage />)

    await user.click(screen.getByRole('button', { name: 'Adicionar profissional' }))
    await user.type(screen.getByLabelText('Nome'), 'Dra Ana')
    await user.type(screen.getByLabelText('Especialidade'), 'Cardiologia')
    await user.click(screen.getByRole('button', { name: 'Salvar profissional' }))

    await waitFor(() => {
      expect(httpClient.post).toHaveBeenCalledWith('/api/professionals', {
        name: 'Dra Ana',
        specialty: 'Cardiologia',
      })
    })
  })
})
