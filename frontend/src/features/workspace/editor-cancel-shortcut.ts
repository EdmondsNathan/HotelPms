import type { KeyboardEvent } from 'react'

export const cancelShortcuts = [{ keys: 'Esc', label: 'Cancel edit' }]

export function handleEditorCancelShortcut(event: KeyboardEvent<HTMLElement>, cancel: () => void) {
  if (event.key !== 'Escape' || event.defaultPrevented || event.nativeEvent.isComposing
    || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return false

  event.preventDefault()
  if (!event.repeat) cancel()
  return true
}
