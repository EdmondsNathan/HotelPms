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
