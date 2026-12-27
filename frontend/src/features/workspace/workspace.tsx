import { useMemo, type ReactElement, type RefObject } from 'react'
import type { PropertyResponse } from '../../api/properties/property-response'
import type { PropertyReservationsQuery } from '../../api/properties/search-property-reservations'
import type { Screen } from '../main-menu/main-menu'
import PropertyReservationResults from '../properties/property-reservation-results'
import { reservationStatus } from '../reservations/reservation-status'
import { useShortcuts, type ShortcutHint } from '../status-bar/shortcut-context'

// Workspace Types
export type ActiveScreen = {
  screen: Screen
  label: string
}

type WorkspaceProps = {
  activeScreen: ActiveScreen
  property: PropertyResponse | null
  workspaceRef: RefObject<HTMLElement | null>
}

const dailyReservationFilters = {
  'reservations/checkins': {
    Statuses: [reservationStatus.Upcoming],
    DateFilter: 'DateIn',
  },
  'reservations/checkouts': {
    Statuses: [reservationStatus.InHouse],
    DateFilter: 'DateOut',
  },
  'reservations/inhouse': {
    Statuses: [reservationStatus.InHouse],
    DateFilter: 'StayOverlap',
  },
} satisfies Record<string, Pick<PropertyReservationsQuery, 'Statuses' | 'DateFilter'>>

const workspaceShortcuts: ShortcutHint[] = [
  { keys: 'Esc', label: 'Main menu' },
]

export default function Workspace({ activeScreen, property, workspaceRef }: WorkspaceProps) {
  useShortcuts(workspaceRef, workspaceShortcuts)

  const { screen } = activeScreen
  const businessDate = property?.businessDate
  const reservationQuery = useMemo<PropertyReservationsQuery | null>(() => {
    switch (screen) {
      case 'reservations/checkins':
      case 'reservations/checkouts':
      case 'reservations/inhouse':
        return businessDate ? {
          StartDate: businessDate,
          EndDate: businessDate,
          PageSize: 5,
          ...dailyReservationFilters[screen],
        } : null
      default:
        return null
    }
  }, [screen, businessDate])

  // Workspace Layout
  return (
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={activeScreen.label}>
      <h2>{activeScreen.label}</h2>
      {renderScreen(activeScreen.screen)}
    </main>
  )

  // Render Selected Screen
  function renderScreen(screen: Screen): ReactElement | null {
    switch (screen) {
      case 'reservations/checkins':
      case 'reservations/checkouts':
      case 'reservations/inhouse':
        return property && reservationQuery
          ? <PropertyReservationResults propertyId={property.id} query={reservationQuery} />
          : null

      case 'reservations/search':
      case 'rooms/all':
      case 'rooms/dirty':
      case 'rooms/clean':
      case 'rooms/out-of-order':
        return <p>This screen is under development.</p>
    }
  }
}
