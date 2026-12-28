import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import MainMenu, { type Screen } from './features/main-menu/main-menu'
import { getProperty } from './api/properties/get-property'
import type { PropertyResponse } from './api/properties/property-response'
import Workspace, { type ActiveScreen } from './features/workspace/workspace'
import { WorkspaceLeaveGuard } from './features/workspace/workspace-leave-guard'
import StatusBar from './features/status-bar/status-bar'
import { useShortcutFocus } from './features/status-bar/shortcut-context'
import './app.css'

const demoPropertyId = '10000000-0000-4000-8000-000000000001'

export default function App() {
  // State
  const [property, setProperty] = useState<PropertyResponse | null>(null)
  const [propertyLoadError, setPropertyLoadError] = useState(false)
  const [activeScreen, setActiveScreen] = useState<(ActiveScreen & { selectionId: number }) | null>(null)

  // Focus References
  const activeButton = useRef<HTMLButtonElement>(null)
  const workspace = useRef<HTMLElement>(null)
  const canLeaveWorkspace = useRef<(() => boolean) | null>(null)
  const lastFocused = useRef<HTMLElement | null>(null)
  const setShortcutFocus = useShortcutFocus()
  const registerLeaveGuard = useCallback((canLeave: () => boolean) => {
    canLeaveWorkspace.current = canLeave
    return () => { canLeaveWorkspace.current = null }
  }, [])

  // Keep Focus on Background Press
  function handleBackgroundMouseDown(event: React.MouseEvent<HTMLDivElement>) {
    if (event.defaultPrevented || event.button !== 0) return

    const target = event.target
    if (target instanceof Element && (target.matches('.app-shell, .app-header, .app-layout, .menu-container, .workspace') || target.closest('.property-clock') || target.closest('.status-bar'))) {
      event.preventDefault()
    }
  }

  // Preserve Keyboard Context After Background Clicks
  function preserveKeyboardContext(event: React.MouseEvent<HTMLDivElement>) {
    const target = event.target
    if (!(target instanceof Element)) return
    if (target.closest('a, button, input, select, textarea, [contenteditable="true"], [tabindex]:not([tabindex="-1"])')) return

    const focused = document.activeElement
    if (focused instanceof HTMLElement && focused !== document.body && focused !== document.documentElement) {
      lastFocused.current = focused
    }

    const restoreTarget = lastFocused.current?.isConnected &&
      !(lastFocused.current instanceof HTMLButtonElement && lastFocused.current.disabled)
      ? lastFocused.current
      : (activeScreen ? workspace.current : activeButton.current)
    restoreTarget?.focus({ preventScroll: true })
  }

  // Global Escape Handling
  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.defaultPrevented || event.isComposing || event.repeat) return
      if (event.altKey || event.ctrlKey || event.metaKey) return

      if (event.key === 'Escape' && activeButton.current) {
        event.preventDefault()
        activeButton.current.focus()
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [])

  // Load Property
  useEffect(() => {
    let ignore = false

    async function loadProperty() {
      const result = await getProperty(demoPropertyId)

      if (!ignore) {
        setProperty(result.ok ? result.value : null)
        setPropertyLoadError(!result.ok)
      }
    }

    void loadProperty()

    return () => { ignore = true }
  }, [])

  // Screen Selection
  function selectScreen(screen: Screen, label: string) {
    if (canLeaveWorkspace.current?.() === false) return false
    setActiveScreen(previous => ({ screen, label, selectionId: (previous?.selectionId ?? 0) + 1 }))
    return true
  }

  // Application Layout
  return (
    <div className="app-shell" onMouseDown={handleBackgroundMouseDown} onClick={preserveKeyboardContext} onFocusCapture={(event) => {
      if (event.target instanceof HTMLElement) {
        lastFocused.current = event.target
        setShortcutFocus(event.target)
      }
    }}>
      <header className="app-header">
        <h1>{property?.name ?? (propertyLoadError ? 'Property unavailable' : 'Loading property…')}</h1>
        {property && <PropertyClock property={property} />}
      </header>
      <div className="app-layout">
        <MainMenu activeButton={activeButton} onSelectScreen={selectScreen} />
        {activeScreen && (
          <WorkspaceLeaveGuard.Provider value={registerLeaveGuard}>
            <Workspace
              key={activeScreen.selectionId}
              activeScreen={activeScreen}
              property={property}
              workspaceRef={workspace}
            />
          </WorkspaceLeaveGuard.Provider>
        )}
      </div>
      <StatusBar />
    </div>
  )
}

function PropertyClock({ property: { businessDate, timeZoneId } }: {
  property: Pick<PropertyResponse, 'businessDate' | 'timeZoneId'>
}) {
  // Prepare the Property Clock
  const [minute, setMinute] = useState(() => Math.floor(Date.now() / 60000))
  const formatter = useMemo(() => new Intl.DateTimeFormat(undefined, {
    timeZone: timeZoneId,
    hour: 'numeric',
    minute: '2-digit',
    timeZoneName: 'shortOffset',
  }), [timeZoneId])

  // Refresh on Minute Changes
  useEffect(() => {
    const timer = window.setInterval(() => setMinute(Math.floor(Date.now() / 60000)), 1000)
    return () => window.clearInterval(timer)
  }, [])

  // Show the Business Date and Local Time
  return (
    <div className="property-clock">
      Business date: <time dateTime={businessDate}>{businessDate}</time>
      {' · '}
      <time dateTime={new Date(minute * 60000).toISOString()}>{formatter.format(minute * 60000)}</time>
    </div>
  )
}
