import { Err, Ok, type Result } from '../types/result'
import { ErrorKind, type ApiErrorOf } from './api-error'

export type RequestWithDataError = ApiErrorOf<
  typeof ErrorKind.RequestFailed | typeof ErrorKind.Http | typeof ErrorKind.EmptyResponse
>

export async function requestWithData<T>(
  request: () => Promise<{ data?: T; response: Response }>,
): Promise<Result<T, RequestWithDataError>> {
  // Perform Request
  let result: { data?: T; response: Response }

  try {
    result = await request()
  } catch (cause) {
    return Err({ kind: ErrorKind.RequestFailed, cause })
  }

  // Validate Response
  const { data, response } = result

  if (!response.ok) {
    return Err({ kind: ErrorKind.Http, status: response.status })
  }

  if (data === undefined) {
    return Err({ kind: ErrorKind.EmptyResponse })
  }

  // Return Data
  return Ok(data)
}
