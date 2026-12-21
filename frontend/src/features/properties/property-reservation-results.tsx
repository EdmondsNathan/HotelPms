import { useEffect, useState } from "react";
import {
  SearchPropertyReservations,
  type SearchPropertyReservationsResult,
  type PropertyReservationsQuery,
} from "../../api/properties/search-property-reservations";
import ReservationTable from "../reservations/reservation-table";

type PropertyReservationResultsProps = {
  propertyId: string
  query: PropertyReservationsQuery
}

export default function PropertyReservationResults(
  { propertyId, query }: PropertyReservationResultsProps
) {
  return (
    <PaginatedReservationResults
      key={JSON.stringify([propertyId, query])}
      propertyId={propertyId}
      query={query}
    />
  )
}

function PaginatedReservationResults(
  { propertyId, query }: PropertyReservationResultsProps
) {
  // Pagination State
  const [page, setPage] = useState(query.Page ?? 1)
  const [result, setResult] = useState<SearchPropertyReservationsResult | null>(null)

  // Load Reservations
  useEffect(() => {
    let ignore = false

    async function loadQuery() {
      const result = await SearchPropertyReservations(propertyId, { ...query, Page: page })

      if (!ignore) {
        setResult(result)
      }
    }

    void loadQuery()

    return () => { ignore = true }
  }, [propertyId, query, page])

  function changePage(nextPage: number) {
    setResult(null)
    setPage(nextPage)
  }

  // Page Data
  const reservations = result?.ok ? result.value : null
  const currentPage = Number(reservations?.page ?? page)

  // Results and Pagination
  return (
    <section>
      <h3>Reservation results</h3>
      {result === null && <p role="status">Loading reservations…</p>}
      {result?.ok === false && <p role="alert">Could not load reservations.</p>}
      {reservations && <ReservationTable reservations={reservations.items} />}
      <nav aria-label="Reservation pages">
        <button
          type="button"
          disabled={result === null || !(currentPage > 1)}
          onClick={() => changePage(currentPage - 1)}
        >
          Previous
        </button>
        <span>Page {reservations?.page ?? page}</span>
        <button
          type="button"
          disabled={!reservations?.hasNextPage}
          onClick={() => changePage(currentPage + 1)}
        >
          Next
        </button>
      </nav>
    </section>
  )
}

