import type { KeyboardEvent } from 'react'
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

export function createScreenNavigation({
  back, activate,
}: { back?: NavigationAction | undefined; activate?: NavigationAction | undefined }) {
  const hints: ShortcutHint[] = []
  if (back) hints.push({ keys: 'Esc', label: back.label })
  if (activate) hints.push({ keys: 'Enter', label: activate.label })

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!isNavigationKeyEvent(event)) return false
    const { key } = event
    if (key === 'Enter' && event.target instanceof Element && event.target.closest('button, a[href]')) return false

    const action = key === 'Escape' ? back
      : key === 'Enter' ? activate
      : undefined
    if (!action) return false

    event.preventDefault()
    if (!event.repeat) action.run()
    return true
  }

  return { handleKeyDown, hints }
}
