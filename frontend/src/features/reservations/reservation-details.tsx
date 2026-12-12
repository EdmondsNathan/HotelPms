import { useState } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationError } from '../../api/reservations/get-reservation'

const demoId = '10000000-0000-4000-8000-000000000004'

export default function ReservationDetails() {
  const [output, setOutput] = useState('')

  async function loadReservation() {
    setOutput('Loading…')

    const result = await getReservation(demoId)

    setOutput(
      result.ok
        ? JSON.stringify(result.value, null, 2)
        : reservationErrorMessage(result.error)
    )
  }

  return (
    <main>
      <h1>Reservations</h1>
      <button onClick={loadReservation}>Load demo reservation</button>
      <pre>{output}</pre>
    </main>
  )
}

function reservationErrorMessage(error: GetReservationError): string {
  switch (error.kind) {
    case ErrorKind.RequestFailed:
      return 'Could not complete the reservation request.'
    case ErrorKind.Http:
      return error.status === 404
        ? 'Reservation not found.'
        : `Could not load reservation (HTTP ${error.status}).`
    case ErrorKind.EmptyResponse:
      return 'The API returned no reservation.'
  }
}
