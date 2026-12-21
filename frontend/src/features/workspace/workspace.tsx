import type { ReactElement, RefObject } from 'react'
import type { Screen } from '../main-menu/main-menu'
import PropertyReservationResults from '../properties/property-reservation-results'
import { useShortcuts, type ShortcutHint } from '../status-bar/shortcut-context'

// Workspace Types
export type ActiveScreen = {
  screen: Screen
  label: string
}

type WorkspaceProps = {
  activeScreen: ActiveScreen
  propertyId: string
  workspaceRef: RefObject<HTMLElement | null>
}

// Demo Search Query
const demoQuery = {
  StartDate: '2026-12-01',
  EndDate: '2026-12-31',
  Page: 1,
  PageSize: 2,
}

const workspaceShortcuts: ShortcutHint[] = [
  { keys: 'Esc', label: 'Main menu' },
]

export default function Workspace({ activeScreen, propertyId, workspaceRef }: WorkspaceProps) {
  useShortcuts(workspaceRef, workspaceShortcuts)

  // Workspace Layout
  return (
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={activeScreen.label}>
      <h2>{activeScreen.label}</h2>
      {renderScreen(activeScreen.screen)}
    </main>
  )

  // Render Selected Screen
  function renderScreen(screen: Screen): ReactElement {
    switch (screen) {
      // Reservation Search
      case 'reservations/search':
        return (
          <>
            <p>Demo date range: December 1–31, 2026</p>
            <PropertyReservationResults propertyId={propertyId} query={demoQuery} />
          </>
        )

      // Render Placeholders
      case 'reservations/checkins':
      case 'reservations/checkouts':
      case 'reservations/inhouse':
      case 'rooms/all':
      case 'rooms/dirty':
      case 'rooms/clean':
      case 'rooms/out-of-order':
        return <p>This screen is under development.</p>
    }
  }
}
