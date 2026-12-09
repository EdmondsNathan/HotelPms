import { useState } from 'react'

const demoId = '10000000-0000-4000-8000-000000000004'

export default function App() {
  const [output, setOutput] = useState('')

  async function loadReservation() {
    setOutput('Loading…')

    try {
      const response = await fetch(`/reservations/${demoId}`)

      if (!response.ok) {
        setOutput(`Could not load reservation (${response.status}).`)
        return
      }

      const reservation: unknown = await response.json()
      setOutput(JSON.stringify(reservation, null, 2))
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
