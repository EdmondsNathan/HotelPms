import { Err, Ok, type Result } from "../../types/result";
import { ErrorKind, type ApiErrorOf } from "../api-error";
import { api } from "../client";
import type { PropertyResponse } from "./property-response";

export type GetPropertyError = ApiErrorOf<
  typeof ErrorKind.RequestFailed | typeof ErrorKind.Http | typeof ErrorKind.EmptyResponse
>

export type GetPropertyResult = Result<PropertyResponse, GetPropertyError>

export async function getProperty(id: string): Promise<GetPropertyResult> {
  let data: PropertyResponse | undefined
  let response: Response
  try {
    ({ data, response } = await api.GET('/properties/{id}', {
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
