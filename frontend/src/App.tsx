import { useState } from 'react'
import createClient from 'openapi-fetch'
import type { paths } from './api/schema.generated'

const api = createClient<paths>({ baseUrl: '/api' })

const demoId = '10000000-0000-4000-8000-000000000004'

export default function App() {
  const [output, setOutput] = useState('')

  async function loadReservation() {
    setOutput('Loading…')

    try {
      const { data, response } = await api.GET('/reservations/{id}', {
        params: { path: { id: demoId } },
      })

      if (!response.ok) {
        setOutput(`Could not load reservation (${response.status}).`)
        return
      }

      setOutput(JSON.stringify(data, null, 2))
    } catch {
      setOutput('Could not reach the reservation API.')
    }
  }

  return (
    <main>
      <h1>Reservations</h1>
      <button onClick={loadReservation}>Load demo reservation</button>
      <pre>{output}</pre>
    </main>
  )
}
