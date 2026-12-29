import { expect, it } from 'vitest'
import { requestWithData } from '../../src/api/request-with-data'

it('keeps status, Problem Details code, and JSON field errors in the client result', async () => {
  const result = await requestWithData(async () => ({
    response: new Response(null, { status: 400 }),
    error: { code: 'validation_failed', errors: { dateIn: ['Arrival is in the past.'] } },
  }))

  expect(result).toEqual({
    ok: false,
    error: {
      kind: 'http',
      status: 400,
      problem: { code: 'validation_failed', errors: { dateIn: ['Arrival is in the past.'] } },
    },
  })
})
