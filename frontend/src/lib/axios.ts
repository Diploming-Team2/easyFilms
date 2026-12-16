import axios from 'axios'
import { useAuthStore } from '../stores/useAuthStore'

export const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error) => {
    const { token, logout } = useAuthStore.getState()
    if (error.response?.status === 401 && token) {
      logout()
    }
    return Promise.reject(error)
  },
)
