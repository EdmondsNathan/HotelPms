import { useEffect, useState } from "react";
import { GetPropertyReservations, type PropertyReservationsQuery, type PropertyReservationsResponse } from "../../api/properties/get-property-reservations";
import { getReservationStatusLabel } from "../reservations/reservation-status";

type PropertyReservationResultsProps = {
  propertyId: string
  query: PropertyReservationsQuery
}

export default function PropertyReservationResults(
  { propertyId, query }: PropertyReservationResultsProps
) {
  const [reservations, setReservations] = useState<PropertyReservationsResponse | null>(null)

  useEffect(() => {
    let ignore = false

    async function loadQuery() {
      setReservations(null)

      const result = await GetPropertyReservations(propertyId, query)

      if (!ignore && result.ok) {
        setReservations(result.value)
      }
    }

    void loadQuery()

    return () => { ignore = true }
  }, [propertyId, query])

  return (
    <main>
      <h1>Reservations</h1>
      { reservations && 
        <table>
          <thead>
            <tr>
              <th scope="col">Arrival</th>
              <th scope="col">Departure</th>
              <th scope="col">Status</th>
            </tr>
          </thead>
          <tbody>
            {reservations.items.map((reservation) => (
              <tr key={reservation.id}>
                <td>{reservation.dateIn}</td>
                <td>{reservation.dateOut}</td>
                <td>{getReservationStatusLabel(reservation.reservationStatus)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      }
    </main>
  )
}

