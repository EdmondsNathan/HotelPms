import { useEffect, useState } from "react";
import { GetPropertyReservations, type PropertyReservationsQuery, type PropertyReservationsResponse } from "../../api/properties/get-property-reservations";
import ReservationTable from "../reservations/reservation-table";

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
      {reservations && <ReservationTable reservations={reservations.items} />}
    </main>
  )
}

