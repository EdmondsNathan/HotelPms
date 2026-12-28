import type { Result } from '../../types/result'
import { requestWithData, type RequestWithDataError } from '../request-with-data'
import { api } from '../client'
import type { components } from '../schema.generated'

export type ReservationDetailsResponse = components['schemas']['ReservationDetailsResponse']

export type GetReservationError = RequestWithDataError

export type GetReservationResult = Result<ReservationDetailsResponse, GetReservationError>

export function getReservation(id: string): Promise<GetReservationResult> {
  return requestWithData(() =>
    api.GET('/reservations/{id}', {
      params: { path: { id } },
    }),
  )
}
