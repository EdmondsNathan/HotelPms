import { useCallback, useMemo, useRef, useState, type KeyboardEvent, type MouseEvent } from 'react'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { isNavigationKeyEvent } from './screen-navigation'

export function useWorkspaceSectionGrid<Section extends string>({
  order,
  editLabels,
  enabled,
  onEdit,
}: {
  order: readonly [Section, ...Section[]]
  editLabels: Record<Section, string>
  enabled: boolean
  onEdit: (section: Section) => void
}) {
  const [activeSection, setActiveSection] = useState<Section>(order[0])
  const targets = useRef(new Map<Section, HTMLElement>())

  const hints = useMemo(() => enabled ? [
    { keys: 'Enter', label: editLabels[activeSection] },
    { keys: '↑ / ↓ / ← / →', label: 'Select section' },
    ...order.map((section, index) => ({ keys: String(index + 1), label: editLabels[section] })),
  ] : [], [activeSection, editLabels, enabled, order])

  const focusSection = useCallback((section: Section) => {
    setActiveSection(section)
    targets.current.get(section)?.focus()
  }, [])

  function editSection(section: Section) {
    setActiveSection(section)
    onEdit(section)
  }

  function focusProps(section: Section) {
    return {
      tabIndex: -1,
      ref: (element: HTMLElement | null) => {
        if (element) targets.current.set(section, element)
        else targets.current.delete(section)
      },
    }
  }

  function sectionProps(section: Section) {
    return {
      'data-active': activeSection === section ? '' : undefined,
      onFocus: () => setActiveSection(section),
      onClick: (event: MouseEvent<HTMLElement>) => {
        if (!enabled || !(event.target instanceof Element)) return
        const control = event.target.closest('button, a, input, select, textarea, label, [tabindex]')
        if (control && control !== event.currentTarget && event.currentTarget.contains(control)) return
        focusSection(section)
      },
    }
  }

  function findSectionNeighbor(horizontal: boolean, direction: number) {
    const cards = order.flatMap(section => {
      const rect = targets.current.get(section)?.closest('section')?.getBoundingClientRect()
      return rect ? [{ section, top: rect.top, center: rect.left + rect.width / 2 }] : []
    })
    const current = cards.find(card => card.section === activeSection)
    if (!current) return

    if (horizontal) {
      return cards
        .filter(card => card.top === current.top && (card.center - current.center) * direction > 0)
        .sort((a, b) => (a.center - b.center) * direction)[0]?.section
    }

    return cards
      .filter(card => (card.top - current.top) * direction > 0)
      .sort((a, b) => (a.top - b.top) * direction
        || Math.abs(a.center - current.center) - Math.abs(b.center - current.center))[0]?.section
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!enabled || !isNavigationKeyEvent(event)) return
    if (!(event.target instanceof Element)
      || event.target.closest('.workspace-section-navigation') !== event.currentTarget) return

    const key = normalizeNavigationKey(event.key)
    if (key === 'Enter' && !event.target.closest('button, a[href]')) {
      event.preventDefault()
      if (!event.repeat) editSection(activeSection)
      return
    }

    const horizontal = key === 'ArrowLeft' || key === 'ArrowRight'
    if (horizontal || key === 'ArrowUp' || key === 'ArrowDown') {
      event.preventDefault()
      const direction = key === 'ArrowUp' || key === 'ArrowLeft' ? -1 : 1
      const next = findSectionNeighbor(horizontal, direction)
      if (next) focusSection(next)
      return
    }

    if (!/^[1-9]$/.test(key)) return
    const section = order[Number(key) - 1]
    if (!section) return
    event.preventDefault()
    if (event.repeat) return
    focusSection(section)
    editSection(section)
  }

  return { activeSection, editSection, focusSection, focusProps, handleKeyDown, hints, sectionProps }
}
