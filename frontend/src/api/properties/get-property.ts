import type { Result } from '../../types/result'
import { requestWithData, type RequestWithDataError } from '../request-with-data'
import { api } from "../client";
import type { PropertyResponse } from "./property-response";

export type GetPropertyError = RequestWithDataError

export type GetPropertyResult = Result<PropertyResponse, GetPropertyError>

export function getProperty(id: string): Promise<GetPropertyResult> {
  return requestWithData(() =>
    api.GET('/properties/{id}', {
      params: { path: { id } },
    }),
  )
}
