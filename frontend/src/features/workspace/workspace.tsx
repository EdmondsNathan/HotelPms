import type { RefObject } from 'react'
import type { Screen } from '../main-menu/main-menu'
import PropertyReservationResults from '../properties/property-reservation-results'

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

export default function Workspace({ activeScreen, propertyId, workspaceRef }: WorkspaceProps) {
  return (
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={activeScreen.label}>
      <h2>{activeScreen.label}</h2>
      {activeScreen.screen === 'reservations/search' ? (
        <>
          <p>Demo date range: December 1–31, 2026</p>
          <PropertyReservationResults propertyId={propertyId} query={demoQuery} />
        </>
      ) : (
        <p>This screen is under development.</p>
      )}
    </main>
  )
}
