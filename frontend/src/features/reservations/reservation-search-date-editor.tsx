import { useId, useRef, useState, type KeyboardEvent, type RefObject } from 'react'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { useShortcuts } from '../status-bar/shortcut-context'
import { findGridNeighbor } from '../workspace/grid-neighbor'
import { isNavigationKeyEvent } from '../workspace/screen-navigation'
import { dateBasisLabels, shiftBusinessDate, type SearchDates } from './reservation-list-screens'

const presets = [
  { label: 'Today', from: 0, through: 0 },
  { label: 'Tomorrow', from: 1, through: 1 },
  { label: 'Yesterday', from: -1, through: -1 },
  { label: 'Next 7 Days', from: 0, through: 6 },
  { label: 'Last 7 Days', from: -6, through: 0 },
  { label: 'Next 30 Days', from: 0, through: 29 },
  { label: 'Last 30 Days', from: -29, through: 0 },
] as const

const fieldHints = [
  { keys: 'b', label: 'Search by' },
  { keys: 's', label: 'Edit start date' },
  { keys: 'e', label: 'Edit end date' },
  { keys: 'Ctrl+Enter', label: 'Save dates' },
  { keys: 'Esc', label: 'Cancel edit' },
]
const datePresetHint = { keys: '1–7', label: 'Apply date preset' }
const selectHints = [datePresetHint, ...fieldHints]
const presetHints = [
  datePresetHint,
  { keys: '↑ / ↓ / ← / →', label: 'Select preset' },
  { keys: 'c', label: 'Clear dates' },
  ...fieldHints,
]

type Props = {
  editorRef: RefObject<HTMLElement | null>
  businessDate: string
  dates: SearchDates
  upcoming: boolean
  onSave: (dates: SearchDates, upcoming: boolean) => void
  onBack: () => void
}

export default function ReservationSearchDateEditor({
  editorRef, businessDate, dates, upcoming, onSave, onBack,
}: Props) {
  const [range, setRange] = useState<SearchDates>(dates)
  const [fromTomorrow, setFromTomorrow] = useState(upcoming)
  const [focusedControl, setFocusedControl] = useState<'date' | 'select' | null>(null)
  const presetButtons = useRef<Array<HTMLButtonElement | null>>([])
  const clearButton = useRef<HTMLButtonElement>(null)
  const basisSelect = useRef<HTMLSelectElement>(null)
  const startInput = useRef<HTMLInputElement>(null)
  const endInput = useRef<HTMLInputElement>(null)
  const overlapHintId = useId()

  useShortcuts(editorRef, focusedControl === 'date' ? fieldHints : focusedControl === 'select' ? selectHints : presetHints)

  function updateRange(changes: Partial<SearchDates>) {
    setRange(current => ({ ...current, ...changes }))
    setFromTomorrow(false)
  }

  function applyPreset(preset: typeof presets[number]) {
    updateRange({
      StartDate: shiftBusinessDate(businessDate, preset.from),
      EndDate: shiftBusinessDate(businessDate, preset.through),
    })
  }

  function clearDates() {
    updateRange({ StartDate: '', EndDate: '' })
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing
      || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return

    if (event.key === 'b') {
      event.preventDefault()
      if (event.repeat) return
      const select = basisSelect.current
      select?.focus()
      try {
        select?.showPicker?.()
      } catch {
        // Leave the native selector focused if the browser blocks opening its picker.
      }
      return
    }

    const focusTarget = event.key === 's' ? startInput : event.key === 'e' ? endInput : null
    if (focusTarget) {
      event.preventDefault()
      if (!event.repeat) focusTarget.current?.focus()
      return
    }

    if (/^[1-7]$/.test(event.key) && !(event.target instanceof HTMLInputElement)) {
      const index = Number(event.key) - 1
      const preset = presets[index]
      if (!preset) return
      event.preventDefault()
      if (!event.repeat) {
        presetButtons.current[index]?.focus()
        applyPreset(preset)
      }
      return
    }

    if (!isNavigationKeyEvent(event)) return
    const key = normalizeNavigationKey(event.key)

    if (key === 'c') {
      event.preventDefault()
      if (!event.repeat) {
        clearButton.current?.focus()
        clearDates()
      }
      return
    }

    const buttons = presetButtons.current
    const active = buttons.find(button => button === event.target)
    const horizontal = key === 'ArrowLeft' || key === 'ArrowRight'
    if (!(horizontal || key === 'ArrowUp' || key === 'ArrowDown')) return
    if (!active && event.currentTarget !== event.target) return
    event.preventDefault()
    if (!active) {
      buttons[0]?.focus()
      return
    }
    const next = findGridNeighbor({
      items: buttons,
      active,
      horizontal,
      direction: key === 'ArrowLeft' || key === 'ArrowUp' ? -1 : 1,
      getBounds: button => button?.getBoundingClientRect(),
    })
    next?.focus()
  }

  function handleFormKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.ctrlKey && event.key === 'Enter' && !event.defaultPrevented && !event.nativeEvent.isComposing
      && !event.altKey && !event.metaKey && !event.shiftKey) {
      event.preventDefault()
      if (!event.repeat) onSave(range, fromTomorrow)
      return
    }

    handleKeyDown(event)
  }

  return (
    <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit dates"
      onKeyDown={handleFormKeyDown} onFocus={event => {
        setFocusedControl(event.target instanceof HTMLInputElement ? 'date' : event.target === basisSelect.current ? 'select' : null)
      }}>
      <h3>2. Dates</h3>
      <label className="advanced-search-date-basis">Search by
        <select ref={basisSelect} aria-describedby={range.DateFilter === 'StayOverlap' ? overlapHintId : undefined}
          value={range.DateFilter} onChange={event => updateRange({ DateFilter: event.target.value as SearchDates['DateFilter'] })}>
          {Object.entries(dateBasisLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
        </select>
      </label>
      {range.DateFilter === 'StayOverlap' && <p id={overlapHintId} className="advanced-search-date-summary">
        Includes reservations that overlap any date in the range.
      </p>}
      {fromTomorrow && <p className="advanced-search-date-summary">From tomorrow onward</p>}
      <div className="advanced-search-controls">
        {presets.map((preset, index) => (
          <button type="button" key={preset.label} ref={element => { presetButtons.current[index] = element }}
            onClick={() => applyPreset(preset)}>{index + 1}. {preset.label}</button>
        ))}
      </div>
      <div className="advanced-search-custom-dates">
        <label>Start
          <input type="date" ref={startInput} value={range.StartDate}
            onChange={event => updateRange({ StartDate: event.target.value })} />
        </label>
        <label>End
          <input type="date" ref={endInput} value={range.EndDate}
            onChange={event => updateRange({ EndDate: event.target.value })} />
        </label>
      </div>
      <div className="advanced-search-actions">
        <button type="button" onClick={() => onSave(range, fromTomorrow)}>Save dates</button>
        <button type="button" onClick={onBack}>Back</button>
        <button type="button" ref={clearButton} onClick={clearDates}>Clear dates</button>
      </div>
    </section>
  )
}
