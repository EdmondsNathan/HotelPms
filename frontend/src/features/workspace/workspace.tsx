import { useCallback, useLayoutEffect, useMemo, type KeyboardEvent, type ReactElement, type RefObject } from 'react'
import type { PropertyResponse } from '../../api/properties/property-response'
import type { PropertyReservationsQuery } from '../../api/properties/search-property-reservations'
import type { Screen } from '../main-menu/main-menu'
import { createHorizontalNavigation } from './horizontal-navigation'
import PropertyReservationResults from '../properties/property-reservation-results'
import { useShortcuts } from '../status-bar/shortcut-context'

// Workspace Types
export type ActiveScreen = {
  screen: Screen
  label: string
}

type WorkspaceProps = {
  activeScreen: ActiveScreen
  property: PropertyResponse | null
  workspaceRef: RefObject<HTMLElement | null>
  entryRef: RefObject<HTMLElement | null>
  onBack: () => void
}

const dailyReservationFilters = {
  'reservations/checkins': {
    Statuses: ['Upcoming'],
    DateFilter: 'DateIn',
  },
  'reservations/checkouts': {
    Statuses: ['InHouse'],
    DateFilter: 'DateOut',
  },
  'reservations/inhouse': {
    Statuses: ['InHouse'],
    DateFilter: 'StayOverlap',
  },
} satisfies Record<string, Pick<PropertyReservationsQuery, 'Statuses' | 'DateFilter'>>

export default function Workspace({ activeScreen, property, workspaceRef, entryRef, onBack }: WorkspaceProps) {
  const navigation = useMemo(() => createHorizontalNavigation({
    left: { label: 'Main menu', run: onBack },
  }), [onBack])
  useShortcuts(workspaceRef, navigation.hints)

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.target instanceof Element && event.target.closest('form, [role="form"]')) return
    navigation.handleKeyDown(event)
  }

  // Focus the Screen Entry
  const registerEntry = useCallback((element: HTMLElement | null) => {
    entryRef.current = element

    // Transfer focus when the target mounts after the screen opens.
    if (element && document.activeElement === workspaceRef.current) element.focus()
  }, [entryRef, workspaceRef])

  useLayoutEffect(() => {
    const entry = entryRef.current ?? workspaceRef.current
    entry?.focus()
  }, [activeScreen, entryRef, workspaceRef])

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
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={activeScreen.label} onKeyDown={handleKeyDown}>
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
          ? <PropertyReservationResults
              propertyId={property.id}
              query={reservationQuery}
              registerWorkspaceEntry={registerEntry}
            />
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
