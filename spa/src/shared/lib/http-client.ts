import axios from 'axios'
import { clearTokens, getAccessToken, getRefreshToken, setTokens } from '../../features/auth/lib/token-store'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8080'

export const httpClient = axios.create({
  baseURL: apiBaseUrl,
  headers: {
    'Content-Type': 'application/json',
  },
})

httpClient.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

httpClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const status = error?.response?.status as number | undefined
    const originalRequest = error?.config as
      | ({ _retry?: boolean; headers?: Record<string, string> } & Record<string, unknown>)
      | undefined
    const refreshToken = getRefreshToken()

    if (status === 401 && refreshToken && originalRequest && !originalRequest._retry) {
      originalRequest._retry = true
      try {
        const refreshResponse = await axios.post(`${apiBaseUrl}/api/auth/refresh`, {
          refreshToken,
        })

        setTokens(refreshResponse.data.accessToken, refreshResponse.data.refreshToken)
        if (!originalRequest.headers) {
          originalRequest.headers = {}
        }
        originalRequest.headers.Authorization = `Bearer ${refreshResponse.data.accessToken}`
        return httpClient.request(originalRequest)
      } catch {
        clearTokens()
      }
    }

    return Promise.reject(error)
  },
)
