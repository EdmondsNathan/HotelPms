export const ErrorKind = {
  RequestFailed: 'request-failed',
  Http: 'http',
  EmptyResponse: 'empty-response',
} as const

type ApiProblem = {
  code?: string
  detail?: string
  errors?: Record<string, string[]>
}

type ApiError =
  | { kind: typeof ErrorKind.RequestFailed; cause: unknown }
  | { kind: typeof ErrorKind.Http; status: number; problem?: ApiProblem }
  | { kind: typeof ErrorKind.EmptyResponse }

export type ApiErrorOf<Kind extends ApiError['kind']> = Extract<ApiError, { kind: Kind }>

export function readApiProblem(body: unknown): ApiProblem | undefined {
  if (!body || typeof body !== 'object') return undefined

  const problem: ApiProblem = {}
  if ('code' in body && typeof body.code === 'string') problem.code = body.code
  if ('detail' in body && typeof body.detail === 'string') problem.detail = body.detail
  if ('errors' in body && body.errors && typeof body.errors === 'object' && !Array.isArray(body.errors)) {
    const entries = Object.entries(body.errors as Record<string, unknown>)
    const fields = entries.filter((entry): entry is [string, string[]] =>
      Array.isArray(entry[1]) && entry[1].every((message: unknown) => typeof message === 'string'))
    problem.errors = Object.fromEntries(fields)
  }

  return Object.keys(problem).length > 0 ? problem : undefined
}
