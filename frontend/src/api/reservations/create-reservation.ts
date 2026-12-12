import { Err, Ok, type Result } from "../../types/result";
import { ErrorKind, type ApiErrorOf } from "../api-error";
import { api } from "../client";
import type { components } from "../schema.generated";

type CreateReservationCommand = components['schemas']['CreateReservationCommand']

type CreateReservationResponse = components['schemas']['CreateReservationResponse']

export type CreateReservationError = ApiErrorOf<
  typeof ErrorKind.RequestFailed | typeof ErrorKind.Http | typeof ErrorKind.EmptyResponse
>

export type CreateReservationResult = Result<CreateReservationResponse, CreateReservationError>

export async function createReservation(reservation: CreateReservationCommand): Promise<CreateReservationResult> {
  let data: CreateReservationResponse | undefined
  let response: Response
  try {
    ({ data, response } = await api.POST('/reservations', {
      body: reservation,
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
