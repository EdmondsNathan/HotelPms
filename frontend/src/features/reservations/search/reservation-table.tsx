import { useId, type RefCallback } from 'react'
import type { components } from '../../../api/schema.generated'
import { getReservationDisplayStatus } from '../reservation-status'
import './reservation-table.css'

type PropertyReservationListItem = components['schemas']['PropertyReservationListItem']

type ReservationTableProps = {
  businessDate?: string | undefined
  tableRef: RefCallback<HTMLTableElement>
  reservations: PropertyReservationListItem[]
  selectedReservationId: string | null
  onSelectReservation: (reservationId: string) => void
  onOpenReservation: (reservationId: string) => void
  loading: boolean
}

export default function ReservationTable({
  businessDate,
  tableRef,
  reservations,
  selectedReservationId,
  onSelectReservation,
  onOpenReservation,
  loading,
}: ReservationTableProps) {
  const tableId = useId()
  const selectedRowId = selectedReservationId ? `${tableId}-${selectedReservationId}` : undefined

  return (
    <table
      className="reservation-table"
      role="grid"
      aria-label="Reservations"
      aria-activedescendant={selectedRowId}
      aria-busy={loading}
      tabIndex={0}
      ref={tableRef}
    >
      <thead>
        <tr>
          <th scope="col">Guest</th>
          <th scope="col">Confirmation</th>
          <th scope="col">Room</th>
          <th scope="col">Arrival</th>
          <th scope="col">Departure</th>
          <th scope="col">Status</th>
        </tr>
      </thead>
      <tbody>
        {reservations.map(reservation => (
          <tr
            key={reservation.id}
            id={`${tableId}-${reservation.id}`}
            aria-selected={reservation.id === selectedReservationId}
            onClick={() => onSelectReservation(reservation.id)}
            onDoubleClick={() => onOpenReservation(reservation.id)}
          >
            <td>{reservation.guestName}</td>
            <td>{reservation.confirmationCode}</td>
            <td>{reservation.roomNumber ?? 'Unassigned'}</td>
            <td><time dateTime={reservation.dateIn}>{reservation.dateIn}</time></td>
            <td><time dateTime={reservation.dateOut}>{reservation.dateOut}</time></td>
            <td>{getReservationDisplayStatus(reservation, businessDate)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
