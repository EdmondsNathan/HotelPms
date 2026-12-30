import { useCallback, useLayoutEffect, type ReactNode, type RefObject } from 'react'
import { FocusMenuContext, shortcut, useShortcutScope } from '../status-bar/shortcut-context'

type WorkspaceProps = {
  title: string
  children: (registerEntry: (element: HTMLElement | null) => void) => ReactNode
  workspaceRef: RefObject<HTMLElement | null>
  entryRef: RefObject<HTMLElement | null>
  onFocusMenu: () => void
}

export default function Workspace({ title, children, workspaceRef, entryRef, onFocusMenu }: WorkspaceProps) {
  useShortcutScope(workspaceRef, {
    entry: entryRef,
    bindings: [shortcut('Escape', 'Main menu', onFocusMenu, { field: true })],
  })

  // Focus the Screen Entry
  const registerEntry = useCallback((element: HTMLElement | null) => {
    entryRef.current = element

    // Transfer focus when the target mounts after the screen opens.
    if (element && document.activeElement === workspaceRef.current) element.focus()
  }, [entryRef, workspaceRef])

  useLayoutEffect(() => {
    const entry = entryRef.current ?? workspaceRef.current
    entry?.focus()
  }, [entryRef, workspaceRef])

  // The render prop passes the registration callback to a feature that calls it in a layout effect.
  // oxlint-disable-next-line react/refs
  const content = children(registerEntry)

  return (
    <main className="workspace" ref={workspaceRef} tabIndex={-1} aria-label={title}>
      <h2>{title}</h2>
      <FocusMenuContext.Provider value={onFocusMenu}>{content}</FocusMenuContext.Provider>
    </main>
  )
}
