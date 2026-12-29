import { useId, type KeyboardEvent, type RefCallback } from 'react'
import type { components } from '../../api/schema.generated'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { isNavigationKeyEvent } from '../workspace/screen-navigation'
import { getReservationDisplayStatus } from './reservation-status'
import './reservation-table.css'

type PropertyReservationListItem = components['schemas']['PropertyReservationListItem']

type ReservationTableProps = {
  businessDate?: string | undefined
  tableRef: RefCallback<HTMLTableElement>
  reservations: PropertyReservationListItem[]
  selectedReservationId: string | null
  onSelectReservation: (reservationId: string) => void
  onOpenReservation: (reservationId: string) => void
  onListKeyDown: (event: KeyboardEvent<HTMLTableElement>) => void
  loading: boolean
}

export default function ReservationTable({
  businessDate,
  tableRef,
  reservations,
  selectedReservationId,
  onSelectReservation,
  onOpenReservation,
  onListKeyDown,
  loading,
}: ReservationTableProps) {
  const tableId = useId()
  const selectedIndex = Math.max(0, reservations.findIndex(reservation => reservation.id === selectedReservationId))
  const selectedReservation = reservations[selectedIndex]
  const selectedRowId = selectedReservation ? `${tableId}-${selectedReservation.id}` : undefined

  function handleKeyDown(event: KeyboardEvent<HTMLTableElement>) {
    if (!isNavigationKeyEvent(event)) return

    // Move the Row Highlight
    let nextIndex: number
    switch (normalizeNavigationKey(event.key)) {
      case 'ArrowUp':
        nextIndex = Math.max(0, selectedIndex - 1)
        break
      case 'ArrowDown':
        nextIndex = Math.min(reservations.length - 1, selectedIndex + 1)
        break
      case 'Home':
        nextIndex = 0
        break
      case 'End':
        nextIndex = reservations.length - 1
        break
      default:
        onListKeyDown(event)
        return
    }

    const nextReservation = reservations[nextIndex]
    if (!nextReservation) return

    event.preventDefault()
    onSelectReservation(nextReservation.id)
    document.getElementById(`${tableId}-${nextReservation.id}`)?.scrollIntoView({ block: 'nearest' })
  }

  return (
    <table
      className="reservation-table"
      role="grid"
      aria-label="Reservations"
      aria-activedescendant={selectedRowId}
      aria-busy={loading}
      tabIndex={0}
      ref={tableRef}
      onKeyDown={handleKeyDown}
    >
      <thead>
        <tr>
          <th scope="col">Guest</th>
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
            aria-selected={reservation.id === selectedReservation?.id}
            onClick={() => onSelectReservation(reservation.id)}
            onDoubleClick={() => onOpenReservation(reservation.id)}
          >
            <td>{reservation.guestName}</td>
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
