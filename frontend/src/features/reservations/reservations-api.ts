import { api } from '../../api/client'
import type { components } from '../../api/schema.generated'
import { Err, Ok } from '../../types/result'
import type { Result } from '../../types/result'

type ReservationResponse = components['schemas']['ReservationResponse']

export type GetReservationError = 
  | { kind: 'request-failed'; cause: unknown }
  | { kind: 'http'; status: number }
  | { kind: 'empty-response' }

export type GetReservationResult = Result<ReservationResponse, GetReservationError>

export async function getReservation(id: string): Promise<GetReservationResult> {
  let data: ReservationResponse | undefined 
  let response: Response
  try {
    ({ data, response } = await api.GET('/reservations/{id}', {
      params: { path: { id } },
    }))
  } catch(cause) {
    return Err({ kind: 'request-failed', cause })
  }

  if (!response.ok) {
    return Err({ kind: 'http', status: response.status })
  }

  if (data === undefined) {
    return Err({ kind: 'empty-response' })
  }

  return Ok(data)
}
