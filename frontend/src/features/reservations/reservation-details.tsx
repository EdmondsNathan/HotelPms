import { useState } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationError } from '../../api/reservations/get-reservation'
import type { ReservationResponse } from '../../api/reservations/reservation-response';
import { updateReservation } from '../../api/reservations/update-reservation';


export default function ReservationDetails(
  { reservationId }: { reservationId: string }
) {
  const [output, setOutput] = useState('Click to load demo reservation!')
  const [reservation, setReservation] = useState<ReservationResponse | null>(null)
  const [draftDateOut, setDraftDateOut] = useState<string | null>(null)

  async function loadReservation() {
    // Reset State
    setReservation(null)
    setOutput('Loading…')
    setDraftDateOut(null)

    // Load Reservation
    const result = await getReservation(reservationId)

    // Handle Result
    if (result.ok) {
      setReservation(result.value)
      setOutput('')
    } else {
      setOutput(reservationErrorMessage(result.error))
    }
  }

  async function saveDateOut() {
    // Validation
    if (!draftDateOut) {
      return
    }

    // Update Reservation
    const result = await updateReservation(
      reservationId, {
        dateOut: draftDateOut,
      }
    )

    // Handle Result
    if (result.ok) {
      setReservation(result.value)
      setDraftDateOut(null)
      setOutput('')
    } else {
      setOutput(reservationErrorMessage(result.error))
    }
  }

  return (
    <main>
      <h1>Reservations</h1>
      <button onClick={loadReservation}>Load demo reservation</button>
      <p>{ output }</p>
      { reservation ? (
        <>
          <p>Arrival date: { reservation.dateIn }</p>
          { draftDateOut ? (
            <>
              <label>Departure date: </label>
              <input
                type = "date"
                value = { draftDateOut }
                onChange = { (event) => setDraftDateOut(event.target.value) }
              />
              <button onClick = { saveDateOut } disabled = { !draftDateOut }>Save</button>
              <button onClick = { () => { setDraftDateOut(null); setOutput('') } }>Cancel</button>
            </>
          ) : (
            <>
              <p>Departure date: { reservation.dateOut }</p>
              <button onClick = { () => setDraftDateOut(reservation.dateOut) }>Edit</button>
            </>
          )}
        </>
      ) : (
        <>
        </>
      )}
    </main>
  )
}

function reservationErrorMessage(error: GetReservationError): string {
  switch (error.kind) {
    case ErrorKind.RequestFailed:
      return 'Could not complete the reservation request.'
    case ErrorKind.Http:
      return `HTTP Error ${error.status} ` + httpErrorMessage(error.status)
    case ErrorKind.EmptyResponse:
      return 'The API returned no reservation.'
  }

  function httpErrorMessage(status: number): string {
    switch (status) {
      case 404:
        return 'Reservation not found.'
      case 400:
        return 'Bad request'
      default:
        return ''
    }
  }
}
