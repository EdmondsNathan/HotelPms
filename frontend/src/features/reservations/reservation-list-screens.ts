import type { PropertyReservationsQuery } from '../../api/properties/search-property-reservations'

type ReservationListDefinition = {
  screen: `reservations/${string}`
  label: string
  query: (businessDate: string) => PropertyReservationsQuery
  availableInBuilder: boolean
}

export function shiftBusinessDate(businessDate: string, days: number): string {
  const date = new Date(`${businessDate}T00:00:00Z`)
  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}

export const reservationListScreens = [
  { screen: 'reservations/today', label: 'Today', query: () => ({ View: 'Today' }), availableInBuilder: false },
  {
    screen: 'reservations/arrivals',
    label: 'Arrivals',
    query: (date) => ({ Statuses: ['Upcoming'], ArrivalFrom: date, ArrivalThrough: date }),
    availableInBuilder: true,
  },
  {
    screen: 'reservations/departures',
    label: 'Departures',
    query: (date) => ({ Statuses: ['InHouse'], DepartureFrom: date, DepartureThrough: date, OrderBy: 'DateOut' }),
    availableInBuilder: true,
  },
  { screen: 'reservations/inhouse', label: 'In House', query: () => ({ View: 'InHouse' }), availableInBuilder: false },
  {
    screen: 'reservations/checked-out',
    label: 'Checked Out',
    query: (date) => ({
      Statuses: ['CheckedOut'], DepartureFrom: shiftBusinessDate(date, -6), DepartureThrough: date,
      OrderBy: 'DateOut', Descending: true,
    }),
    availableInBuilder: true,
  },
  {
    screen: 'reservations/cancelled',
    label: 'Cancelled',
    query: (date) => ({
      Statuses: ['Cancelled'], ArrivalFrom: shiftBusinessDate(date, -6), ArrivalThrough: date, Descending: true,
    }),
    availableInBuilder: true,
  },
  { screen: 'reservations/upcoming', label: 'Upcoming', query: () => ({ View: 'Upcoming' }), availableInBuilder: true },
  {
    screen: 'reservations/no-shows',
    label: 'No-Shows',
    query: (date) => ({ Statuses: ['NoShow'], ArrivalFrom: shiftBusinessDate(date, -6), ArrivalThrough: date }),
    availableInBuilder: true,
  },
] satisfies ReservationListDefinition[]

export type ReservationListScreen = typeof reservationListScreens[number]['screen']

export const builderPresets: readonly ReservationListDefinition[] =
  reservationListScreens.filter(definition => definition.availableInBuilder)
