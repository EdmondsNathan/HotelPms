import { expect, it } from 'vitest'
import type { components } from '../../../src/api/schema.generated'
import { getReservationStatusLabel } from '../../../src/features/reservations/reservation-status'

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
