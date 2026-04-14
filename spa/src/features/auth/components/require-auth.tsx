import { Navigate } from 'react-router-dom'
import type { PropsWithChildren } from 'react'
import { getAccessToken } from '../lib/token-store'

export function RequireAuth({ children }: PropsWithChildren) {
  const accessToken = getAccessToken()

  if (!accessToken) {
    return <Navigate to="/login" replace />
  }

  return <>{children}</>
}
