import type { Destination } from '../../../app/destination'
import type { PropertyReservationsQuery } from '../../../api/properties/search-property-reservations'

type ReservationListDefinition = {
  screen: Exclude<Extract<Destination, `reservations/${string}`>, 'reservations/search' | 'reservations/new'>
  label: string
  query: (businessDate: string) => PropertyReservationsQuery
}

export function shiftBusinessDate(businessDate: string, days: number): string {
  const date = new Date(`${businessDate}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}

export const reservationListScreens = [
  { screen: 'reservations/today', label: 'Today', query: date => ({ Statuses: ['Upcoming', 'InHouse'], DateFilter: 'StayOverlap', StartDate: date, EndDate: date }) },
  {
    screen: 'reservations/arrivals',
    label: 'Arrivals',
    query: (date) => ({ Statuses: ['Upcoming'], DateFilter: 'DateIn', StartDate: date, EndDate: date }),
  },
  {
    screen: 'reservations/departures',
    label: 'Departures',
    query: (date) => ({ Statuses: ['InHouse'], DateFilter: 'DateOut', StartDate: date, EndDate: date, OrderBy: 'DateOut' }),
  },
  { screen: 'reservations/inhouse', label: 'In House', query: date => ({ Statuses: ['InHouse'], DateFilter: 'StayOverlap', StartDate: date, EndDate: date }) },
  {
    screen: 'reservations/checked-out',
    label: 'Checked Out',
    query: (date) => ({
      Statuses: ['CheckedOut'], DateFilter: 'DateOut', StartDate: shiftBusinessDate(date, -6), EndDate: date,
      OrderBy: 'DateOut', Descending: true,
    }),
  },
  {
    screen: 'reservations/cancelled',
    label: 'Cancelled',
    query: (date) => ({
      Statuses: ['Cancelled'], DateFilter: 'DateIn', StartDate: shiftBusinessDate(date, -6), EndDate: date, Descending: true,
    }),
  },
  { screen: 'reservations/upcoming', label: 'Upcoming', query: () => ({ View: 'Upcoming' }) },
  {
    screen: 'reservations/no-shows',
    label: 'No-Shows',
    query: (date) => ({ Statuses: ['NoShow'], DateFilter: 'DateIn', StartDate: shiftBusinessDate(date, -6), EndDate: date }),
  },
] as const satisfies readonly ReservationListDefinition[]

// Keep the established builder shortcuts when adding editable presets.
export const builderPresets: readonly ReservationListDefinition[] = [
  ...reservationListScreens.filter(({ screen }) => screen !== 'reservations/today' && screen !== 'reservations/inhouse'),
  ...reservationListScreens.filter(({ screen }) => screen === 'reservations/today' || screen === 'reservations/inhouse'),
]
