// @vitest-environment jsdom

import { act, fireEvent, render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useRef, useState } from 'react'
import { expect, it, vi } from 'vitest'
import { shortcut, useShortcutScope } from '../../../src/app/status-bar/shortcut-context'
import { ShortcutProvider } from '../../../src/app/status-bar/shortcut-provider'
import StatusBar from '../../../src/app/status-bar/status-bar'

function renderScopes({ boundary = false } = {}) {
  const outerAction = vi.fn()
  const innerAction = vi.fn()
  const appAction = vi.fn()

  function Scopes() {
    const outer = useRef<HTMLElement>(null)
    const inner = useRef<HTMLElement>(null)
    const entry = useRef<HTMLButtonElement>(null)
    const [showControl, setShowControl] = useState(true)
    useShortcutScope(null, { bindings: [shortcut('F2', 'App action', appAction)] })
    useShortcutScope(outer, { entry, bindings: [
      shortcut('1', 'Outer one', outerAction),
      shortcut('2', 'Outer two', outerAction),
    ] })
    useShortcutScope(inner, { boundary, fallback: boundary, bindings: [
      shortcut('1', 'Unavailable', innerAction, { enabled: false }),
      shortcut('Escape', 'Close chooser', innerAction, { field: true }),
      shortcut('3', 'Choose', innerAction),
    ] })

    return (
      <>
        <section ref={outer} aria-label="Outer scope">
          <button ref={entry} onClick={() => setShowControl(false)}>Outer entry</button>
          <section ref={inner} tabIndex={-1} aria-label="Inner scope">
            {showControl && <button>Inner entry</button>}
            <input aria-label="Text field" />
          </section>
        </section>
        <StatusBar />
      </>
    )
  }

  render(<ShortcutProvider><Scopes /></ShortcutProvider>)
  return { outerAction, innerAction, appAction, hints: within(screen.getByRole('contentinfo')) }
}

it('claims unavailable keys locally and advertises inherited keys that still work', async () => {
  const user = userEvent.setup()
  const { outerAction, innerAction, hints } = renderScopes()
  const button = screen.getByRole('button', { name: 'Inner entry' })
  act(() => button.focus())

  expect(fireEvent.keyDown(button, { key: '1' })).toBe(false)
  expect(outerAction).not.toHaveBeenCalled()
  expect(innerAction).not.toHaveBeenCalled()
  expect(hints.queryByText('Outer one')).toBeNull()
  expect(hints.queryByText('Unavailable')).toBeNull()
  expect(hints.getByText('Outer two')).toBeTruthy()
  await user.keyboard('2')
  expect(outerAction).toHaveBeenCalledOnce()
})

it('keeps app bindings through a boundary and resolves a removed control to the open boundary', async () => {
  const { outerAction, innerAction, appAction, hints } = renderScopes({ boundary: true })
  const button = screen.getByRole('button', { name: 'Inner entry' })
  act(() => button.focus())
  expect(hints.queryByText('Outer two')).toBeNull()
  expect(fireEvent.keyDown(button, { key: '2' })).toBe(true)
  expect(outerAction).not.toHaveBeenCalled()
  expect(fireEvent.keyDown(button, { key: 'F2' })).toBe(false)
  expect(appAction).toHaveBeenCalledOnce()

  await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Outer entry' })))
  expect(button.isConnected).toBe(false)
  fireEvent.keyDown(document.body, { key: '3' })
  fireEvent.keyDown(document.body, { key: 'Escape' })
  expect(innerAction.mock.calls.map(([key]) => key)).toEqual(['3', 'Escape'])
})

it('preserves native text input and respects modified, composing, and consumed events', async () => {
  const user = userEvent.setup()
  const { innerAction, hints } = renderScopes()
  const field = screen.getByRole<HTMLInputElement>('textbox')
  await user.type(field, '123')
  expect(field.value).toBe('123')
  expect(hints.queryByText('Choose')).toBeNull()
  const inner = screen.getByRole('button', { name: 'Inner entry' })
  act(() => inner.focus())
  expect(fireEvent.keyDown(inner, { key: '3', isComposing: true })).toBe(true)
  expect(fireEvent.keyDown(inner, { key: '3', altKey: true })).toBe(true)
  const consumed = new KeyboardEvent('keydown', { key: '3', bubbles: true, cancelable: true })
  consumed.preventDefault()
  fireEvent(inner, consumed)
  expect(innerAction).not.toHaveBeenCalled()
  await user.keyboard('3')
  expect(innerAction).toHaveBeenCalledOnce()
})

it('consumes a repeat even when the first keydown did not match', () => {
  const { innerAction } = renderScopes()
  const field = screen.getByRole('textbox')
  const inner = screen.getByRole('button', { name: 'Inner entry' })
  expect(fireEvent.keyDown(field, { key: '3', code: 'Digit3' })).toBe(true)
  expect(fireEvent.keyDown(inner, { key: '3', code: 'Digit3', repeat: true })).toBe(false)
  expect(innerAction).not.toHaveBeenCalled()
  fireEvent.keyUp(inner, { key: '3', code: 'Digit3' })
  fireEvent.keyDown(inner, { key: '3', code: 'Digit3' })
  expect(innerAction).toHaveBeenCalledOnce()
})

it('dispatches document-level keys to the topmost modal boundary', () => {
  const modalAction = vi.fn()
  const otherAction = vi.fn()
  const appAction = vi.fn()

  function Modals() {
    const first = useRef<HTMLDivElement>(null)
    const second = useRef<HTMLDivElement>(null)
    useShortcutScope(null, { bindings: [shortcut('F2', 'App command', appAction)] })
    useShortcutScope(first, { bindings: [shortcut('1', 'First modal action', otherAction)] })
    useShortcutScope(second, { bindings: [shortcut('1', 'Second modal action', modalAction)] })
    return (
      <div ref={first} role="dialog" aria-modal="true">
        <div ref={second} role="dialog" aria-modal="true" />
      </div>
    )
  }

  render(<ShortcutProvider><Modals /><StatusBar /></ShortcutProvider>)
  fireEvent.keyDown(document.body, { key: '1' })
  fireEvent.keyDown(document.body, { key: 'F2' })
  expect(modalAction).toHaveBeenCalledOnce()
  expect(otherAction).not.toHaveBeenCalled()
  expect(appAction).toHaveBeenCalledOnce()
  const hints = within(screen.getByRole('contentinfo'))
  expect(hints.getByText('Second modal action')).toBeTruthy()
  expect(hints.queryByText('First modal action')).toBeNull()
})
