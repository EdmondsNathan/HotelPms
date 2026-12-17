import type { ReservationResponse } from '../../api/reservations/reservation-response'
import { getReservationStatusLabel } from './reservation-status'

type ReservationTableProps = {
  reservations: ReservationResponse[]
}

export default function ReservationTable({ reservations }: ReservationTableProps) {
  return (
    <table>
      <thead>
        <tr>
          <th scope="col">Arrival</th>
          <th scope="col">Departure</th>
          <th scope="col">Status</th>
        </tr>
      </thead>
      <tbody>
        {reservations.map((reservation) => (
          <tr key={reservation.id}>
            <td>{reservation.dateIn}</td>
            <td>{reservation.dateOut}</td>
            <td>{getReservationStatusLabel(reservation.reservationStatus)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
