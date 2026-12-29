import { expect, it } from 'vitest'
import type { components } from '../../../src/api/schema.generated'
import { getReservationDisplayStatus, getReservationStatusLabel } from '../../../src/features/reservations/reservation-status'

const labels = {
  Upcoming: 'Upcoming',
  InHouse: 'In House',
  CheckedOut: 'Checked Out',
  Cancelled: 'Cancelled',
  NoShow: 'No Show',
} satisfies Record<components['schemas']['ReservationStatus'], string>

it.each(Object.keys(labels) as (keyof typeof labels)[])('labels %s', (status) => {
  expect(getReservationStatusLabel(status)).toBe(labels[status])
})

it.each([
  ['InHouse', '2026-12-12', 'Due Out'],
  ['InHouse', '2026-12-13', 'In House'],
  ['CheckedOut', '2026-12-12', 'Checked Out'],
] as const)('displays %s with a scheduled departure of %s as %s', (reservationStatus, dateOut, label) => {
  expect(getReservationDisplayStatus({ reservationStatus, dateOut }, '2026-12-12')).toBe(label)
})
