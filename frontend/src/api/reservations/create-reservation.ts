import type { Result } from '../../types/result'
import { requestWithData, type RequestWithDataError } from '../request-with-data'
import { api } from "../client";
import type { components } from "../schema.generated";

type CreateReservationCommand = components['schemas']['CreateReservationCommand']

type CreateReservationResponse = components['schemas']['CreateReservationResponse']

export type CreateReservationError = RequestWithDataError

export type CreateReservationResult = Result<CreateReservationResponse, CreateReservationError>

export function createReservation(reservation: CreateReservationCommand): Promise<CreateReservationResult> {
  return requestWithData(() =>
    api.POST('/reservations', {
      body: reservation,
    }),
  )
}
