import { useCallback, useMemo, useRef, useState, type ReactNode } from 'react'
import { emptyShortcuts, ShortcutContext, ShortcutHintsContext, type ShortcutHint } from './shortcut-context'

export function ShortcutProvider({ children }: { children: ReactNode }) {
  const scopes = useRef(new Map<HTMLElement, readonly ShortcutHint[]>())
  const focusedElement = useRef<HTMLElement | null>(null)
  const [shortcuts, setShortcuts] = useState(emptyShortcuts)

  // Resolve Shortcuts From the Closest Focused Scope
  const updateShortcuts = useCallback(() => {
    let element = focusedElement.current

    while (element) {
      const hints = scopes.current.get(element)
      if (hints) {
        setShortcuts(hints)
        return
      }
      element = element.parentElement
    }

    setShortcuts(emptyShortcuts)
  }, [])

  // Register Shortcut Scope
  const register = useCallback((element: HTMLElement, hints: readonly ShortcutHint[]) => {
    scopes.current.set(element, hints)
    updateShortcuts()

    return () => {
      scopes.current.delete(element)
      updateShortcuts()
    }
  }, [updateShortcuts])

  // Track Application Focus
  const setFocusedElement = useCallback((element: HTMLElement) => {
    focusedElement.current = element
    updateShortcuts()
  }, [updateShortcuts])

  const context = useMemo(() => ({ register, setFocusedElement }), [register, setFocusedElement])

  return (
    <ShortcutContext.Provider value={context}>
      <ShortcutHintsContext.Provider value={shortcuts}>
        {children}
      </ShortcutHintsContext.Provider>
    </ShortcutContext.Provider>
  )
}
