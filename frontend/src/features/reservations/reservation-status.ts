const reservationStatusLabels: Record<number, string> = {
  0: 'Upcoming',
  1: 'In House',
  2: 'Checked Out',
  3: 'Cancelled',
  4: 'No Show',
}

export function getReservationStatusLabel(status: number): string {
  return reservationStatusLabels[status] ?? 'Unknown'
}
