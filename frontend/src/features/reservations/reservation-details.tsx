import { useState } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationError } from '../../api/reservations/get-reservation'
import type { ReservationResponse } from '../../api/reservations/reservation-response';


export default function ReservationDetails(
  { reservationId }: { reservationId: string }
) {
  const [output, setOutput] = useState('')
  const [reservation, setReservation] = useState<ReservationResponse | null>(null)

  async function loadReservation() {
    setReservation(null)
    setOutput('Loading…')

    const result = await getReservation(reservationId)

    if (result.ok) {
      setReservation(result.value)
      setOutput('')
    } else {
      setOutput(reservationErrorMessage(result.error))
    }
  }

  return (
    <main>
      <h1>Reservations</h1>
      <button onClick={loadReservation}>Load demo reservation</button>
      <pre>{output}</pre>
      {reservation && <pre>{JSON.stringify(reservation, null, 2)}</pre>}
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
