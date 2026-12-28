import type { Result } from '../../types/result'
import { requestWithData, type RequestWithDataError } from '../request-with-data'
import { api } from "../client";
import type { components } from "../schema.generated";
import type { ReservationResponse } from "./reservation-response";

export type UpdateReservationChanges = components['schemas']['UpdateReservationChanges']

export type UpdateReservationError = RequestWithDataError

export type UpdateReservationResult = Result<ReservationResponse, UpdateReservationError>

export function updateReservation(
  id: string,
  changes: UpdateReservationChanges
): Promise<UpdateReservationResult> {
  return requestWithData(() =>
    api.PATCH('/reservations/{id}', {
      params: { path: { id } },
      body: changes,
    }),
  )
}
