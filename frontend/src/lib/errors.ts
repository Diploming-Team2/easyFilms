import { isAxiosError } from 'axios'

export const tooManyRequestsMessage = 'Забагато спроб. Спробуйте за кілька хвилин.'

export function getErrorStatus(error: unknown) {
  return isAxiosError(error) ? error.response?.status : undefined
}
