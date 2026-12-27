export const reservationStatus = {
  Upcoming: 10,
  InHouse: 20,
} as const

const reservationStatusLabels: Record<number, string> = {
  [reservationStatus.Upcoming]: 'Upcoming',
  [reservationStatus.InHouse]: 'In House',
  30: 'Checked Out',
  40: 'Cancelled',
  50: 'No Show',
}

export function getReservationStatusLabel(status: number): string {
  return reservationStatusLabels[status] ?? 'Unknown'
}
