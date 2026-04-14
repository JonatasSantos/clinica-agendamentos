import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { RequireAuth } from './require-auth'
import * as tokenStore from '../lib/token-store'

vi.mock('../lib/token-store', () => ({
  getAccessToken: vi.fn(),
}))

describe('RequireAuth', () => {
  afterEach(() => {
    vi.clearAllMocks()
  })

  it('renders protected content when token exists', () => {
    vi.mocked(tokenStore.getAccessToken).mockReturnValue('access-token')

    render(
      <MemoryRouter>
        <RequireAuth>
          <p>protected content</p>
        </RequireAuth>
      </MemoryRouter>,
    )

    expect(screen.getByText('protected content')).toBeInTheDocument()
  })

  it('does not render protected content when no token exists', () => {
    vi.mocked(tokenStore.getAccessToken).mockReturnValue(null)

    render(
      <MemoryRouter>
        <RequireAuth>
          <p>protected content</p>
        </RequireAuth>
      </MemoryRouter>,
    )

    expect(screen.queryByText('protected content')).not.toBeInTheDocument()
  })
})
