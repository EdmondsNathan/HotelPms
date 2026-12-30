import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import MainMenu from './menu/main-menu'
import { getProperty } from '../api/properties/get-property'
import type { PropertyResponse } from '../api/properties/property-response'
import Workspace from './workspace/workspace'
import { WorkspaceLeaveGuard } from './workspace/workspace-leave-guard'
import StatusBar from './status-bar/status-bar'
import { shortcut, useShortcutScope } from './status-bar/shortcut-context'
import { modalSelector } from './status-bar/shortcut-provider'
import type { Destination } from './destination'
import { renderDestination } from './render-destination'
import './app.css'

function focusIfUsable(element: HTMLElement | null, region: HTMLElement | null) {
  if (!element || !region?.contains(element) || element.closest('[hidden], [inert], :disabled')) return false
  element.focus({ preventScroll: true })
  return document.activeElement === element
}

const demoPropertyId = '10000000-0000-4000-8000-000000000001'

export default function App() {
  // State
  const [property, setProperty] = useState<PropertyResponse | null>(null)
  const [propertyLoadError, setPropertyLoadError] = useState(false)
  const [activeVisit, setActiveVisit] = useState<{ destination: Destination; label: string; id: number } | null>(null)

  // Focus References
  const activeButton = useRef<HTMLButtonElement>(null)
  const menu = useRef<HTMLElement>(null)
  const workspace = useRef<HTMLElement>(null)
  const workspaceEntry = useRef<HTMLElement | null>(null)
  const lastWorkspaceFocus = useRef<HTMLElement | null>(null)
  const canLeaveWorkspace = useRef<(() => boolean) | null>(null)
  const lastFocused = useRef<HTMLElement | null>(null)
  const registerLeaveGuard = useCallback((canLeave: () => boolean) => {
    canLeaveWorkspace.current = canLeave
    return () => {
      if (canLeaveWorkspace.current === canLeave) canLeaveWorkspace.current = null
    }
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
      : (activeVisit ? workspace.current : activeButton.current)
    restoreTarget?.focus({ preventScroll: true })
  }

  // Switch Menu and Workspace Focus
  const focusMenu = useCallback(() => focusIfUsable(activeButton.current, menu.current), [])

  useShortcutScope(null, { bindings: [
    shortcut('F2', 'Resume workspace', () => {
      if (focusIfUsable(lastWorkspaceFocus.current, workspace.current)) return
      if (focusIfUsable(workspaceEntry.current, workspace.current)) return
      focusIfUsable(workspace.current, workspace.current)
    }, { enabled: activeVisit !== null, field: true, when: target => Boolean(menu.current?.contains(target)) }),
    shortcut('F2', 'Switch to menu', focusMenu,
      { field: true, when: target => !target.closest(modalSelector) && !menu.current?.contains(target) }),
  ] })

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

  // Open a Visit
  function selectDestination(destination: Destination, label: string) {
    if (canLeaveWorkspace.current?.() === false) return false
    setActiveVisit(previous => ({ destination, label, id: (previous?.id ?? 0) + 1 }))
    return true
  }

  // Application Layout
  return (
    <div className="app-shell" onMouseDown={handleBackgroundMouseDown} onClick={preserveKeyboardContext} onFocusCapture={(event) => {
      if (event.target instanceof HTMLElement) {
        lastFocused.current = event.target
        if (workspace.current?.contains(event.target)) {
          lastWorkspaceFocus.current = event.target
        }
      }
    }}>
      <header className="app-header">
        <h1>{property?.name ?? (propertyLoadError ? 'Property unavailable' : 'Loading property…')}</h1>
        {property && <PropertyClock property={property} />}
      </header>
      <div className="app-layout">
        <MainMenu menuRef={menu} activeButton={activeButton} onSelectDestination={selectDestination} />
        {activeVisit && (
          <WorkspaceLeaveGuard.Provider value={registerLeaveGuard}>
            <Workspace
              key={activeVisit.id}
              title={activeVisit.label}
              workspaceRef={workspace}
              entryRef={workspaceEntry}
              onFocusMenu={focusMenu}
            >
              {registerEntry => renderDestination(activeVisit.destination, property, registerEntry)}
            </Workspace>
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
