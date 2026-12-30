import { useCallback, useRef, useState, type MouseEvent } from 'react'
import { shortcut } from '../status-bar/shortcut-context'
import { findGridNeighbor } from './grid-neighbor'

export function useWorkspaceSectionGrid<Section extends string>({
  order,
  editLabels,
  enabled,
  editable = () => true,
  onEdit,
}: {
  order: readonly [Section, ...Section[]]
  editLabels: Record<Section, string>
  editable?: (section: Section) => boolean
  enabled: boolean
  onEdit: (section: Section) => void
}) {
  const [activeSection, setActiveSection] = useState<Section>(order[0])
  const targets = useRef(new Map<Section, HTMLElement>())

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

  function moveSection(key: string) {
    const next = findGridNeighbor({
      items: order,
      active: activeSection,
      horizontal: key === 'ArrowLeft' || key === 'ArrowRight',
      direction: key === 'ArrowUp' || key === 'ArrowLeft' ? -1 : 1,
      getBounds: section => targets.current.get(section)?.closest('section')?.getBoundingClientRect(),
    })
    if (next) focusSection(next)
  }

  const destinations = order.map((section, index) => shortcut(String(index + 1),
    editLabels[section], () => editSection(section), { enabled: enabled && editable(section) }))
  const bindings = [
    ...destinations,
    shortcut('Enter', editLabels[activeSection], () => editSection(activeSection),
      { enabled: enabled && editable(activeSection) }),
    shortcut(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'], 'Select section', moveSection,
      { enabled, repeat: true, display: '↑ / ↓ / ← / →' }),
  ]

  return { activeSection, editSection, focusSection, focusProps, sectionProps, destinations, bindings }
}
