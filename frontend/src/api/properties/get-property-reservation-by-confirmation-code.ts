import { api } from '../client'
import { requestWithData } from '../request-with-data'

export function getPropertyReservationByConfirmationCode(id: string, code: string) {
  return requestWithData(() =>
    api.GET('/properties/{id}/reservations/by-confirmation/{code}', {
      params: { path: { id, code } },
    }),
  )
}
