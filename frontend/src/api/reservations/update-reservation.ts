import { Err, Ok, type Result } from "../../types/result";
import { ErrorKind, type ApiErrorOf } from "../api-error";
import { api } from "../client";
import type { components } from "../schema.generated";
import type { ReservationResponse } from "./reservation-response";

type UpdateReservationChanges = components['schemas']['UpdateReservationChanges']

export type UpdateReservationError = ApiErrorOf<
  typeof ErrorKind.RequestFailed | typeof ErrorKind.Http | typeof ErrorKind.EmptyResponse
>

export type UpdateReservationResult = Result<ReservationResponse, UpdateReservationError>

export async function updateReservation(
  id: string,
  changes: UpdateReservationChanges
): Promise<UpdateReservationResult> {
  let data: ReservationResponse | undefined
  let response: Response
  try {
    ({ data, response } = await api.PATCH('/reservations/{id}', {
      params: { path: { id } },
      body: changes,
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
