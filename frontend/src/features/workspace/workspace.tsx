import { useCallback, useLayoutEffect, useMemo, type KeyboardEvent, type ReactElement, type RefObject } from 'react'
import type { PropertyResponse } from '../../api/properties/property-response'
import type { Screen } from '../main-menu/main-menu'
import { createScreenNavigation } from './screen-navigation'
import PropertyReservationResults from '../properties/property-reservation-results'
import AdvancedReservationSearch from '../reservations/advanced-reservation-search'
import { reservationListScreens } from '../reservations/reservation-list-screens'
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

export default function Workspace({ activeScreen, property, workspaceRef, entryRef, onBack }: WorkspaceProps) {
  const navigation = useMemo(() => createScreenNavigation({
    back: { label: 'Main menu', run: onBack },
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

  const definition = reservationListScreens.find(item => item.screen === activeScreen.screen)
  const businessDate = property?.businessDate
  const reservationQuery = useMemo(
    () => definition && businessDate ? { PageSize: 5, ...definition.query(businessDate) } : null,
    [definition, businessDate],
  )

  // Workspace Layout
  return (
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={activeScreen.label} onKeyDown={handleKeyDown}>
      <h2>{activeScreen.label}</h2>
      {renderScreen(activeScreen.screen)}
    </main>
  )

  // Render Selected Screen
  function renderScreen(screen: Screen): ReactElement | null {
    if (reservationQuery && property) {
      return <PropertyReservationResults
        propertyId={property.id}
        businessDate={property.businessDate}
        query={reservationQuery}
        registerWorkspaceEntry={registerEntry}
      />
    }

    switch (screen) {
      case 'reservations/search':
        return property ? <AdvancedReservationSearch
          propertyId={property.id}
          businessDate={property.businessDate}
          registerWorkspaceEntry={registerEntry}
        /> : null
      case 'reservations/new':
      case 'rooms/all':
      case 'rooms/dirty':
      case 'rooms/clean':
      case 'rooms/out-of-order':
        return <p>This screen is under development.</p>
      default:
        return null
    }
  }
}
