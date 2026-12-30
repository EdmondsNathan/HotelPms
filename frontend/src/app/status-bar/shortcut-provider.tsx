import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { emptyShortcuts, ShortcutContext, ShortcutHintsContext, type ShortcutHint, type ShortcutScope } from './shortcut-context'

export const modalSelector = 'dialog[open], [role="dialog"][aria-modal="true"]'
const unavailable = '[hidden], [inert], :disabled'
const editable = 'input:not([type="checkbox"]):not([type="radio"]), textarea, select, [contenteditable]:not([contenteditable="false"]), [role="textbox"], [role="combobox"], [role="spinbutton"]'
const nativeActivation = 'button, a[href], input:is([type="button"], [type="submit"], [type="reset"], [type="checkbox"], [type="radio"]), summary'

function usable(element: unknown): element is HTMLElement {
  return element instanceof HTMLElement && element.isConnected && !element.closest(unavailable)
}

function sameHints(a: readonly ShortcutHint[], b: readonly ShortcutHint[]) {
  return a.length === b.length && a.every((hint, index) =>
    hint.keys === b[index]?.keys && hint.label === b[index]?.label && hint.category === b[index]?.category)
}

export function ShortcutProvider({ children }: { children: ReactNode }) {
  const scopes = useRef(new Map<HTMLElement | Window, ShortcutScope>())
  const focusPath = useRef<HTMLElement[]>([])
  const [hints, setHints] = useState(emptyShortcuts)

  const runtime = useMemo(() => {
    function focusPathFor(target: HTMLElement) {
      const path = []
      for (let element: HTMLElement | null = target; element; element = element.parentElement) path.push(element)
      return path
    }

    // Recover the Active Scope
    function resolveTarget(target: Element | null) {
      const modal = [...document.querySelectorAll(modalSelector)].filter(usable).at(-1)
      if (usable(target) && target !== document.body && target !== document.documentElement
        && (!modal || modal.contains(target))) return target
      if (modal) return modal

      const previousRegion = focusPath.current.find(element => usable(element) && scopes.current.has(element))
      const fallback = [...scopes.current.entries()].filter(([element, scope]) =>
        scope.fallback && usable(element) && previousRegion?.contains(element)).at(-1)
      const region = fallback?.[0] ?? previousRegion
      if (!usable(region)) return null
      const entry = scopes.current.get(region)?.entry?.current
      return usable(entry) ? entry : region
    }

    // Resolve Claims for Dispatch and Hints
    function* candidates(target: HTMLElement) {
      const seen = new Set<string>()
      const modal = target.closest(modalSelector)
      const field = target.closest(editable)
      const control = target.closest(nativeActivation)
      const ordered: ShortcutScope[] = []

      for (let element: HTMLElement | null = target; element; element = element.parentElement) {
        const scope = scopes.current.get(element)
        if (scope) ordered.push(scope)
        if (scope?.boundary || element === modal) break
      }
      const app = scopes.current.get(window)
      if (app) ordered.push(app)

      for (const scope of ordered) {
        for (const binding of scope.bindings) {
          if (binding.when && !binding.when(target)) continue
          const keys = binding.keys.filter(key => !seen.has(key)
            && (!field || binding.field)
            && (!control || (key !== 'Enter' && key !== ' ')))
          if (!keys.length) continue
          keys.forEach(key => seen.add(key))
          yield { binding, keys }
        }
      }
    }

    function updateHints() {
      const target = resolveTarget(document.activeElement)
      const next: ShortcutHint[] = []
      if (target) {
        for (const { binding, keys } of candidates(target)) {
          if (binding.enabled !== false) next.push(keys.length === binding.keys.length
            ? binding.hint : { ...binding.hint, keys: keys.join(' / ') })
        }
      }
      setHints(previous => sameHints(previous, next) ? previous : next)
    }

    return {
      registerScope(element: HTMLElement | Window, scope: ShortcutScope) {
        scopes.current.set(element, scope)
        updateHints()
        return () => {
          scopes.current.delete(element)
          updateHints()
        }
      },
      setFocusedElement(element: HTMLElement) {
        focusPath.current = focusPathFor(element)
        updateHints()
      },
      updateHints,
      resolveTarget,
      candidates,
    }
  }, [])

  useEffect(() => {
    const held = new Set<string>()
    let nativeEnterTarget: Element | null = null

    function keydown(event: KeyboardEvent) {
      if (event.defaultPrevented || event.isComposing || event.keyCode === 229
        || event.altKey || event.metaKey || event.shiftKey) return
      const physicalKey = event.code || event.key
      if (event.repeat && (held.has(physicalKey)
        || (event.key === 'Enter' && nativeEnterTarget && nativeEnterTarget !== event.target))) {
        event.preventDefault()
        return
      }
      if (!event.repeat) held.delete(physicalKey)
      if (event.ctrlKey && event.key !== 'Enter') return
      const key = event.ctrlKey ? 'Ctrl+Enter' : event.key
      const target = runtime.resolveTarget(event.target instanceof Element ? event.target : document.activeElement)
      if (!target) return

      for (const { binding, keys } of runtime.candidates(target)) {
        if (!keys.includes(key)) continue
        event.preventDefault()
        if (!binding.repeat) held.add(physicalKey)
        if (binding.enabled !== false && (!event.repeat || binding.repeat)) binding.run(key, target)
        return
      }

      if (key === 'Enter' && !event.repeat) nativeEnterTarget = target.closest('button, a[href], summary')
    }

    function keyup(event: KeyboardEvent) {
      held.delete(event.code || event.key)
      if (event.key === 'Enter') nativeEnterTarget = null
    }

    function blur() {
      held.clear()
      nativeEnterTarget = null
    }

    function focusin(event: FocusEvent) {
      if (usable(event.target)) runtime.setFocusedElement(event.target)
    }

    if (usable(document.activeElement) && document.activeElement !== document.body) {
      runtime.setFocusedElement(document.activeElement)
    }

    const observer = new MutationObserver(() => {
      const active = document.activeElement
      if (!usable(active) || active === document.body) {
        const target = runtime.resolveTarget(active)
        if (target && !target.matches(modalSelector)) target.focus({ preventScroll: true })
      }
      runtime.updateHints()
    })
    observer.observe(document.body, { subtree: true, childList: true, attributes: true,
      attributeFilter: ['hidden', 'inert', 'disabled', 'open', 'aria-modal'] })
    window.addEventListener('keydown', keydown)
    window.addEventListener('keyup', keyup)
    window.addEventListener('blur', blur)
    document.addEventListener('focusin', focusin)
    return () => {
      observer.disconnect()
      window.removeEventListener('keydown', keydown)
      window.removeEventListener('keyup', keyup)
      window.removeEventListener('blur', blur)
      document.removeEventListener('focusin', focusin)
    }
  }, [runtime])

  return (
    <ShortcutContext.Provider value={runtime}>
      <ShortcutHintsContext.Provider value={hints}>
        {children}
      </ShortcutHintsContext.Provider>
    </ShortcutContext.Provider>
  )
}
