import type { components } from '../../api/schema.generated'

type ReservationStatus = components['schemas']['ReservationStatus']

const reservationStatusLabels = {
  Upcoming: 'Upcoming',
  InHouse: 'In House',
  CheckedOut: 'Checked Out',
  Cancelled: 'Cancelled',
  NoShow: 'No Show',
} satisfies Record<ReservationStatus, string>

export function getReservationStatusLabel(status: ReservationStatus): string {
  return reservationStatusLabels[status] ?? 'Unknown'
}

export function getReservationDisplayStatus(
  reservation: { reservationStatus: ReservationStatus, dateOut: string },
  businessDate: string | undefined,
): string {
  if (reservation.reservationStatus === 'InHouse' && reservation.dateOut === businessDate) return 'Due Out'
  return getReservationStatusLabel(reservation.reservationStatus)
}
