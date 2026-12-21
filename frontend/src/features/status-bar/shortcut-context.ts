import { createContext, useContext, useLayoutEffect } from 'react'
import type { RefObject } from 'react'

// Shortcut Types
export type ShortcutHint = {
  keys: string
  label: string
}

type ShortcutContextValue = {
  register: (element: HTMLElement, shortcuts: readonly ShortcutHint[]) => () => void
  setFocusedElement: (element: HTMLElement) => void
}

export const emptyShortcuts: readonly ShortcutHint[] = []
export const ShortcutContext = createContext<ShortcutContextValue | null>(null)
export const ShortcutHintsContext = createContext<readonly ShortcutHint[]>(emptyShortcuts)

// Access Shortcut Context
function useShortcutContext() {
  const context = useContext(ShortcutContext)
  if (!context) throw new Error('Shortcut provider is missing')
  return context
}

// Declare Shortcuts for a Focusable Region
export function useShortcuts(ref: RefObject<HTMLElement | null>, shortcuts: readonly ShortcutHint[]) {
  const { register } = useShortcutContext()

  useLayoutEffect(() => {
    if (ref.current) return register(ref.current, shortcuts)
  }, [ref, register, shortcuts])
}

// Access Focus Tracking
export function useShortcutFocus() {
  return useShortcutContext().setFocusedElement
}

// Read Active Shortcut Hints
export function useShortcutHints() {
  return useContext(ShortcutHintsContext)
}
