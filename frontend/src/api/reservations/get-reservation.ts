import type { Result } from '../../types/result'
import { requestWithData, type RequestWithDataError } from '../request-with-data'
import { api } from '../client'
import type { ReservationResponse } from './reservation-response';

export type GetReservationError = RequestWithDataError

export type GetReservationResult = Result<ReservationResponse, GetReservationError>

export function getReservation(id: string): Promise<GetReservationResult> {
  return requestWithData(() =>
    api.GET('/reservations/{id}', {
      params: { path: { id } },
    }),
  )
}
