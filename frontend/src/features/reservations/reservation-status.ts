const reservationStatusLabels: Record<number, string> = {
  10: 'Upcoming',
  20: 'In House',
  30: 'Checked Out',
  40: 'Cancelled',
  50: 'No Show',
}

export function getReservationStatusLabel(status: number): string {
  return reservationStatusLabels[status] ?? 'Unknown'
}
