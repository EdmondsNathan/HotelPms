import { api } from '../client'
import { ErrorKind, type ApiErrorOf } from '../api-error'
import { Err, Ok } from '../../types/result'
import type { Result } from '../../types/result'
import type { ReservationResponse } from './reservation-response';

export type GetReservationError = ApiErrorOf<
  typeof ErrorKind.RequestFailed | typeof ErrorKind.Http | typeof ErrorKind.EmptyResponse
>

export type GetReservationResult = Result<ReservationResponse, GetReservationError>

export async function getReservation(id: string): Promise<GetReservationResult> {
  let data: ReservationResponse | undefined 
  let response: Response
  try {
    ({ data, response } = await api.GET('/reservations/{id}', {
      params: { path: { id } },
    }))
  } catch(cause) {
    return Err({ kind: ErrorKind.RequestFailed, cause })
  }

  if (!response.ok) {
    return Err({ kind: ErrorKind.Http, status: response.status })
  }

  if (data === undefined) {
    return Err({ kind: ErrorKind.EmptyResponse })
  }

  return Ok(data)
}
