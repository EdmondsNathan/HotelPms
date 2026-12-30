import { useEffect, useId, useLayoutEffect, useRef, useState, type RefObject } from 'react'
import { numberedLabel, shortcut, useShortcutScope } from '../../../app/status-bar/shortcut-context'
import { findGridNeighbor } from '../../../app/workspace/grid-neighbor'
import { shiftBusinessDate } from './reservation-list-presets'
import { dateBasisLabels, type SearchDates } from './reservation-search-criteria'

const presets = [
  { label: 'Today', from: 0, through: 0 },
  { label: 'Tomorrow', from: 1, through: 1 },
  { label: 'Yesterday', from: -1, through: -1 },
  { label: 'Next 7 Days', from: 0, through: 6 },
  { label: 'Last 7 Days', from: -6, through: 0 },
  { label: 'Next 30 Days', from: 0, through: 29 },
  { label: 'Last 30 Days', from: -29, through: 0 },
] as const

type Props = {
  editorRef: RefObject<HTMLElement | null>
  businessDate: string
  dates: SearchDates
  upcoming: boolean
  onSave: (dates: SearchDates, upcoming: boolean) => void
  onBack: () => void
  focusResults?: (() => void) | undefined
  onChanges: (changed: boolean) => void
}

export default function ReservationSearchDateEditor({
  editorRef, businessDate, dates, upcoming, onSave, onBack, focusResults, onChanges,
}: Props) {
  const [range, setRange] = useState<SearchDates>(dates)
  const [fromTomorrow, setFromTomorrow] = useState(upcoming)
  const [choosingPreset, setChoosingPreset] = useState(false)
  const chooserRef = useRef<HTMLElement>(null)
  const presetButtons = useRef<Array<HTMLButtonElement | null>>([])
  const presetsButton = useRef<HTMLButtonElement>(null)
  const basisSelect = useRef<HTMLSelectElement>(null)
  const startInput = useRef<HTMLInputElement>(null)
  const endInput = useRef<HTMLInputElement>(null)
  const overlapHintId = useId()

  useLayoutEffect(() => {
    if (choosingPreset) presetButtons.current[0]?.focus()
    else presetsButton.current?.focus()
  }, [choosingPreset])

  useEffect(() => {
    onChanges(range.StartDate !== dates.StartDate || range.EndDate !== dates.EndDate
      || range.DateFilter !== dates.DateFilter || fromTomorrow !== upcoming)
  }, [dates, fromTomorrow, onChanges, range, upcoming])

  function updateRange(changes: Partial<SearchDates>) {
    setRange(current => ({ ...current, ...changes }))
    setFromTomorrow(false)
  }

  function applyPreset(preset: typeof presets[number]) {
    setChoosingPreset(false)
    updateRange({
      StartDate: shiftBusinessDate(businessDate, preset.from),
      EndDate: shiftBusinessDate(businessDate, preset.through),
    })
  }

  function clearDates() {
    updateRange({ StartDate: '', EndDate: '' })
  }

  const searchBy = shortcut('1', 'Search by', () => basisSelect.current?.focus())
  const datePresets = shortcut('2', 'Date presets', () => setChoosingPreset(true))
  const startDate = shortcut('3', 'Start date', () => startInput.current?.focus())
  const endDate = shortcut('4', 'End date', () => endInput.current?.focus())
  const presetBindings = presets.map((preset, index) =>
    shortcut(String(index + 1), preset.label, () => applyPreset(preset), { category: 'action' }))

  useShortcutScope(editorRef, { boundary: true, entry: presetsButton, bindings: [
    searchBy, datePresets, startDate, endDate,
    shortcut('c', 'Clear dates', clearDates, { category: 'action' }),
    shortcut('Ctrl+Enter', 'Save dates', () => onSave(range, fromTomorrow), { field: true, category: 'action' }),
    shortcut('Escape', 'Cancel edit', onBack, { field: true }),
  ] })
  useShortcutScope(chooserRef, { boundary: true, fallback: true, bindings: [
    ...presetBindings,
    shortcut(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'], 'Select preset', movePreset,
      { repeat: true, display: '↑ / ↓ / ← / →' }),
    shortcut('Enter', 'Choose preset', () => applyPreset(presets[0])),
    shortcut('Escape', 'Back to dates', () => setChoosingPreset(false)),
  ] })

  function movePreset(key: string, target: Element) {
    const buttons = presetButtons.current
    const active = buttons.find(button => button === target)
    if (!active) {
      buttons.find(Boolean)?.focus()
      return
    }
    const next = findGridNeighbor({
      items: buttons,
      active,
      horizontal: key === 'ArrowLeft' || key === 'ArrowRight',
      direction: key === 'ArrowLeft' || key === 'ArrowUp' ? -1 : 1,
      getBounds: button => button?.getBoundingClientRect(),
    })
    next?.focus()
  }

  return (
    <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit dates">
      <h3>Dates</h3>
      {choosingPreset ? (
        <section ref={chooserRef} tabIndex={-1} aria-label="Choose date preset">
          <div className="advanced-search-controls">
            {presetBindings.map((binding, index) => (
              <button type="button" key={binding.hint.label} ref={element => { presetButtons.current[index] = element }}
                onClick={() => applyPreset(presets[index]!)}>{numberedLabel(binding)}</button>
            ))}
          </div>
          <button type="button" onClick={() => setChoosingPreset(false)}>Back to dates</button>
        </section>
      ) : (
        <>
          <label className="advanced-search-date-basis">{numberedLabel(searchBy)}
            <select ref={basisSelect} aria-describedby={range.DateFilter === 'StayOverlap' ? overlapHintId : undefined}
              value={range.DateFilter} onChange={event => updateRange({ DateFilter: event.target.value as SearchDates['DateFilter'] })}>
              {Object.entries(dateBasisLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
          </label>
          {range.DateFilter === 'StayOverlap' && <p id={overlapHintId} className="advanced-search-date-summary">
            Includes reservations that overlap any date in the range.
          </p>}
          {fromTomorrow && <p className="advanced-search-date-summary">From tomorrow onward</p>}
          <button type="button" ref={presetsButton} onClick={() => setChoosingPreset(true)}>{numberedLabel(datePresets)}</button>
          <div className="advanced-search-custom-dates">
            <label>{numberedLabel(startDate)}
              <input type="date" ref={startInput} value={range.StartDate}
                onChange={event => updateRange({ StartDate: event.target.value })} />
            </label>
            <label>{numberedLabel(endDate)}
              <input type="date" ref={endInput} value={range.EndDate}
                onChange={event => updateRange({ EndDate: event.target.value })} />
            </label>
          </div>
          <div className="advanced-search-actions">
            <button type="button" onClick={() => onSave(range, fromTomorrow)}>Save dates</button>
            <button type="button" onClick={onBack}>Back</button>
            <button type="button" onClick={clearDates}>Clear dates</button>
            {focusResults && <button type="button" onClick={focusResults}>Focus results</button>}
          </div>
        </>
      )}
    </section>
  )
}
