import { Navigate, createBrowserRouter } from 'react-router-dom'
import { DashboardPage } from '../features/dashboard/pages/dashboard-page'
import { LoginPage } from '../features/auth/pages/login-page'
import { RequireAuth } from '../features/auth/components/require-auth'
import { WorkspaceTabsPage } from '../features/workspace/pages/workspace-tabs-page'

export const appRouter = createBrowserRouter([
  {
    path: '/',
    element: <Navigate to="/login" replace />,
  },
  {
    path: '/login',
    element: <LoginPage />,
  },
  {
    path: '/workspace',
    element: (
      <RequireAuth>
        <WorkspaceTabsPage />
      </RequireAuth>
    ),
  },
  {
    path: '/dashboard',
    element: (
      <RequireAuth>
        <DashboardPage />
      </RequireAuth>
    ),
  },
  {
    path: '/professionals/new',
    element: <Navigate to="/workspace" replace />,
  },
  {
    path: '/appointments/new',
    element: <Navigate to="/workspace" replace />,
  },
  {
    path: '/professionals/agenda',
    element: <Navigate to="/workspace" replace />,
  },
])
