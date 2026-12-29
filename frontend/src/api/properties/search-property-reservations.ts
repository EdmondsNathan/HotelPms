import type { Result } from "../../types/result";
import { api } from "../client";
import { requestWithData, type RequestWithDataError } from "../request-with-data";
import type { components, paths } from "../schema.generated";

export type PropertyReservationsQuery = NonNullable<paths['/properties/{id}/reservations']['get']['parameters']['query']>

export type PropertyReservationsResponse = components['schemas']['PropertyReservationsResponse']

export type SearchPropertyReservationsError = RequestWithDataError

export type SearchPropertyReservationsResult = Result<PropertyReservationsResponse, SearchPropertyReservationsError>

export function SearchPropertyReservations(
  id: string,
  query: PropertyReservationsQuery
): Promise<SearchPropertyReservationsResult> {
  return requestWithData(() =>
    api.GET('/properties/{id}/reservations', {
      params: { path: { id }, query },
    }),
  )
}
