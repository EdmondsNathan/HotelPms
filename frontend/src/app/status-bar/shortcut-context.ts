import { createContext, useContext, useLayoutEffect } from 'react'
import type { RefObject } from 'react'

// Shortcut Types
export type ShortcutHint = {
  keys: string
  label: string
  category: 'navigation' | 'action'
}

type ShortcutContextValue = {
  registerScope: (element: HTMLElement | Window, scope: ShortcutScope) => () => void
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

export const FocusMenuContext = createContext<() => void>(() => {})

// Read Active Shortcut Hints
export function useShortcutHints() {
  return useContext(ShortcutHintsContext)
}

export type ShortcutBinding = {
  keys: readonly string[]
  hint: ShortcutHint
  run: (key: string, target: Element) => void
  enabled?: boolean
  repeat?: boolean
  field?: boolean
  when?: (target: Element) => boolean
}

export function shortcut(
  keys: string | readonly string[], label: string, run: ShortcutBinding['run'],
  options: Omit<Partial<ShortcutBinding>, 'keys' | 'hint' | 'run'> & {
    display?: string
    category?: ShortcutHint['category']
  } = {},
): ShortcutBinding {
  const { display, category = 'navigation', ...behavior } = options
  const keyList = typeof keys === 'string' ? [keys] : keys
  return {
    keys: keyList,
    hint: { keys: display ?? keyList.map(key => key === 'Escape' ? 'Esc' : key).join(' / '), label, category },
    run,
    ...behavior,
  }
}

export function numberedLabel(binding: ShortcutBinding) {
  return `${binding.keys[0]}. ${binding.hint.label}`
}

export type ShortcutScope = {
  bindings: readonly ShortcutBinding[]
  boundary?: boolean
  fallback?: boolean
  entry?: RefObject<HTMLElement | null>
}

export function useShortcutScope(ref: RefObject<HTMLElement | null> | null, scope: ShortcutScope) {
  const { registerScope } = useShortcutContext()
  useLayoutEffect(() => {
    const element = ref ? ref.current : window
    if (element) return registerScope(element, scope)
  })
}
