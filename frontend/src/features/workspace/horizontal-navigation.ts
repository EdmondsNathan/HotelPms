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
  left, right,
}: { left?: NavigationAction | undefined; right?: NavigationAction | undefined }) {
  const hints: ShortcutHint[] = []
  if (left) hints.push({ keys: 'Esc / ←', label: left.label })
  if (right) hints.push({ keys: '→ / Enter', label: right.label })

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!isNavigationKeyEvent(event)) return false
    const key = normalizeNavigationKey(event.key)
    if (key === 'Enter' && event.target instanceof Element && event.target.closest('button, a[href]')) return false

    const action = key === 'ArrowLeft' || key === 'Escape' ? left
      : key === 'ArrowRight' || key === 'Enter' ? right
      : undefined
    if (!action) return false

    event.preventDefault()
    if (!event.repeat) action.run()
    return true
  }

  return { handleKeyDown, hints }
}
