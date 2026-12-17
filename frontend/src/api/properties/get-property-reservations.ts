import type { Result } from "../../types/result";
import { api } from "../client";
import { requestWithData, type RequestWithDataError } from "../request-with-data";
import type { components, paths } from "../schema.generated";

export type PropertyReservationsQuery = paths['/properties/{id}/reservations']['get']['parameters']['query']

export type PropertyReservationsResponse = components['schemas']['PropertyReservationsResponse']

export type GetPropertyReservationsError = RequestWithDataError

export type GetPropertyReservationsResult = Result<PropertyReservationsResponse, GetPropertyReservationsError>

export function GetPropertyReservations(
  id: string,
  query: PropertyReservationsQuery
): Promise<GetPropertyReservationsResult> {
  return requestWithData(() =>
    api.GET('/properties/{id}/reservations', {
      params: { path: { id }, query },
    }),
  )
}
