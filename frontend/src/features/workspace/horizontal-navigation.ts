import type { KeyboardEvent } from 'react'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import type { ShortcutHint } from '../status-bar/shortcut-context'

type NavigationAction = {
  label: string
  run: () => void
}

export function isNavigationKeyEvent(event: KeyboardEvent<HTMLElement>) {
  return !event.defaultPrevented && !event.nativeEvent.isComposing
    && !event.altKey && !event.ctrlKey && !event.metaKey && !event.shiftKey
    && !(event.target instanceof Element && event.target.closest(
      'input, textarea, select, [contenteditable]:not([contenteditable="false"]), [role="textbox"], [role="combobox"], [role="spinbutton"]',
    ))
}

export function createHorizontalNavigation({
  left, right, enter = false,
}: { left?: NavigationAction | undefined; right?: NavigationAction | undefined; enter?: boolean }) {
  const hints: ShortcutHint[] = []
  if (left) hints.push({ keys: '←', label: left.label })
  if (right) hints.push({ keys: enter ? '→ / Enter' : '→', label: right.label })

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!isNavigationKeyEvent(event)) return false
    const key = normalizeNavigationKey(event.key)
    const action = key === 'ArrowLeft' ? left
      : key === 'ArrowRight' || (enter && key === 'Enter') ? right
      : undefined
    if (!action) return false

    event.preventDefault()
    if (!event.repeat) action.run()
    return true
  }

  return { handleKeyDown, hints }
}
