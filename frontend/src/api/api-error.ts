export const ErrorKind = {
  RequestFailed: 'request-failed',
  Http: 'http',
  EmptyResponse: 'empty-response',
} as const

type ApiError =
  | { kind: typeof ErrorKind.RequestFailed; cause: unknown }
  | { kind: typeof ErrorKind.Http; status: number; details?: unknown }
  | { kind: typeof ErrorKind.EmptyResponse }

export type ApiErrorOf<Kind extends ApiError['kind']> = Extract<ApiError, { kind: Kind }>
