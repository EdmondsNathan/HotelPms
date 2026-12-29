import { useCallback, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import type { PropertyReservationsQuery } from '../../api/properties/search-property-reservations'
import PropertyReservationResults from '../properties/property-reservation-results'
import { isNavigationKeyEvent } from '../workspace/screen-navigation'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { useShortcuts } from '../status-bar/shortcut-context'
import { builderPresets, shiftBusinessDate } from './reservation-list-screens'
import './advanced-reservation-search.css'

type ReservationStatus = NonNullable<PropertyReservationsQuery['Statuses']>[number]
type AdvancedReservationSearchProps = {
  propertyId: string
  businessDate: string
  registerWorkspaceEntry: (element: HTMLElement | null) => void
}

type SearchDraft = {
  ArrivalFrom: string
  ArrivalThrough: string
  DepartureFrom: string
  DepartureThrough: string
  Statuses: ReservationStatus[]
  View?: PropertyReservationsQuery['View']
  OrderBy?: PropertyReservationsQuery['OrderBy']
  Descending?: PropertyReservationsQuery['Descending']
}

const statusOptions: { label: string; value: ReservationStatus }[] = [
  { label: 'Upcoming', value: 'Upcoming' },
  { label: 'In house', value: 'InHouse' },
  { label: 'Checked out', value: 'CheckedOut' },
  { label: 'Cancelled', value: 'Cancelled' },
  { label: 'No show', value: 'NoShow' },
]
const sectionOrder = ['presets', 'dates', 'statuses'] as const
type SearchSection = typeof sectionOrder[number]
const navigationHints = [
  { keys: '↑ / ↓ / ← / →', label: 'Select section' },
  { keys: '1–3 / Enter', label: 'Edit section' },
]
const dateShortcutLabels = ['Today', 'Tomorrow', 'Yesterday', 'Next 7', 'Last 7', 'Next 30', 'Last 30'] as const

function emptyDraft(): SearchDraft {
  return { ArrivalFrom: '', ArrivalThrough: '', DepartureFrom: '', DepartureThrough: '', Statuses: [] }
}

function draftFromQuery(query: PropertyReservationsQuery): SearchDraft {
  return {
    ArrivalFrom: query.ArrivalFrom ?? '',
    ArrivalThrough: query.ArrivalThrough ?? '',
    DepartureFrom: query.DepartureFrom ?? '',
    DepartureThrough: query.DepartureThrough ?? '',
    Statuses: query.View === 'Upcoming' ? ['Upcoming'] : [...(query.Statuses ?? [])],
    View: query.View,
    OrderBy: query.OrderBy,
    Descending: query.Descending,
  }
}

function toQuery(draft: SearchDraft): PropertyReservationsQuery {
  return {
    ...(draft.ArrivalFrom ? { ArrivalFrom: draft.ArrivalFrom } : {}),
    ...(draft.ArrivalThrough ? { ArrivalThrough: draft.ArrivalThrough } : {}),
    ...(draft.DepartureFrom ? { DepartureFrom: draft.DepartureFrom } : {}),
    ...(draft.DepartureThrough ? { DepartureThrough: draft.DepartureThrough } : {}),
    ...(draft.Statuses.length && draft.View !== 'Upcoming' ? { Statuses: draft.Statuses } : {}),
    ...(draft.View ? { View: draft.View } : {}),
    ...(draft.OrderBy ? { OrderBy: draft.OrderBy } : {}),
    ...(draft.Descending !== undefined ? { Descending: draft.Descending } : {}),
    Page: 1,
  }
}

function hasValidRanges(draft: SearchDraft) {
  const arrivalAny = Boolean(draft.ArrivalFrom || draft.ArrivalThrough)
  const departureAny = Boolean(draft.DepartureFrom || draft.DepartureThrough)
  const arrivalComplete = Boolean(draft.ArrivalFrom && draft.ArrivalThrough)
  const departureComplete = Boolean(draft.DepartureFrom && draft.DepartureThrough)
  const arrivalOrdered = !arrivalComplete || draft.ArrivalFrom <= draft.ArrivalThrough
  const departureOrdered = !departureComplete || draft.DepartureFrom <= draft.DepartureThrough
  return (arrivalComplete || departureComplete)
    && (!arrivalAny || arrivalComplete) && (!departureAny || departureComplete)
    && arrivalOrdered && departureOrdered
}

export default function AdvancedReservationSearch({ propertyId, businessDate, registerWorkspaceEntry }: AdvancedReservationSearchProps) {
  const [draft, setDraft] = useState<SearchDraft>(emptyDraft)
  const [editorDraft, setEditorDraft] = useState<SearchDraft>(emptyDraft)
  const [applied, setApplied] = useState<PropertyReservationsQuery | null>(null)
  const [applyVersion, setApplyVersion] = useState(0)
  const [activeSection, setActiveSection] = useState<SearchSection>('presets')
  const [editingSection, setEditingSection] = useState<SearchSection | null>(null)
  const [showValidation, setShowValidation] = useState(false)
  const rootRef = useRef<HTMLElement>(null)
  const editorRef = useRef<HTMLElement>(null)
  const sectionRefs = useRef<Partial<Record<SearchSection, HTMLElement | null>>>({})
  const statusRefs = useRef<Array<HTMLInputElement | null>>([])
  const restoreOverviewFocus = useRef(false)
  const focusAppliedResults = useRef(false)
  const valid = hasValidRanges(draft) || draft.View === 'Upcoming'

  useLayoutEffect(() => {
    registerWorkspaceEntry(rootRef.current)
    return () => registerWorkspaceEntry(null)
  }, [registerWorkspaceEntry])

  useLayoutEffect(() => {
    if (editingSection) {
      editorRef.current?.focus()
    } else if (restoreOverviewFocus.current) {
      sectionRefs.current[activeSection]?.focus()
      restoreOverviewFocus.current = false
    }
  }, [activeSection, editingSection])

  const applySearch = useCallback(() => {
    if (!valid) {
      setShowValidation(true)
      return
    }
    setShowValidation(false)
    focusAppliedResults.current = true
    setApplied(toQuery(draft))
    setApplyVersion(version => version + 1)
  }, [draft, valid])
  const registerResultsEntry = useCallback((element: HTMLElement | null) => {
    registerWorkspaceEntry(element ?? rootRef.current)
    if (element && focusAppliedResults.current) {
      focusAppliedResults.current = false
      element.focus()
    }
  }, [registerWorkspaceEntry])

  const closeEditor = useCallback(() => {
    restoreOverviewFocus.current = true
    setEditingSection(null)
  }, [])
  const saveEditor = useCallback(() => {
    setDraft({ ...editorDraft, Statuses: [...editorDraft.Statuses] })
    closeEditor()
  }, [closeEditor, editorDraft])
  const openSection = useCallback((section: SearchSection) => {
    setActiveSection(section)
    setEditorDraft({ ...draft, Statuses: [...draft.Statuses] })
    setEditingSection(section)
  }, [draft])
  const shortcuts = useMemo(() => {
    if (!editingSection) return [
      ...navigationHints,
      { keys: 'Ctrl+Enter', label: 'Apply search' },
      { keys: 'Esc', label: 'Main menu' },
    ]

    const cancel = { keys: 'Esc', label: 'Cancel edit' }
    if (editingSection === 'presets') return [
      { keys: `1–${builderPresets.length}`, label: 'Choose preset' },
      cancel,
    ]

    return [
      ...(editingSection === 'statuses' ? [
        { keys: '1–5 / Space / Enter', label: 'Toggle status' },
        { keys: '↑ / ↓', label: 'Select status' },
      ] : []),
      { keys: 'Ctrl+Enter', label: 'Save changes' },
      cancel,
    ]
  }, [editingSection])
  useShortcuts(rootRef, shortcuts)

  function focusSection(section: SearchSection) {
    setActiveSection(section)
    setEditingSection(null)
    sectionRefs.current[section]?.focus()
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing || event.altKey || event.metaKey || event.shiftKey) return
    if (applied && event.target instanceof Element && event.target.closest('.property-reservation-results')) return
    if (event.ctrlKey && event.key === 'Enter') {
      event.preventDefault()
      if (event.repeat || editingSection === 'presets') return
      if (editingSection) saveEditor()
      else applySearch()
      return
    }
    if (event.ctrlKey) return
    if (editingSection === 'presets' && /^[1-9]$/.test(event.key) && Number(event.key) <= builderPresets.length) {
      event.preventDefault()
      if (!event.repeat) choosePreset(Number(event.key) - 1)
      return
    }
    if (editingSection === 'statuses' && /^[1-5]$/.test(event.key)) {
      const statusIndex = Number(event.key) - 1
      const status = statusOptions[statusIndex]?.value
      if (!status) return
      event.preventDefault()
      if (!event.repeat) {
        toggleStatus(status)
        statusRefs.current[statusIndex]?.focus()
      }
      return
    }
    if (editingSection === 'statuses') {
      const currentIndex = event.target instanceof HTMLInputElement ? statusRefs.current.indexOf(event.target) : -1
      if (event.key === 'Enter' && currentIndex >= 0) {
        event.preventDefault()
        const status = statusOptions[currentIndex]?.value
        if (!event.repeat && status) {
          toggleStatus(status)
          statusRefs.current[currentIndex]?.focus()
        }
        return
      }
      if ((currentIndex >= 0 || event.target === editorRef.current)
        && (event.key === 'ArrowUp' || event.key === 'ArrowDown')) {
        const nextIndex = Math.max(0, Math.min(statusOptions.length - 1, currentIndex + (event.key === 'ArrowUp' ? -1 : 1)))
        event.preventDefault()
        statusRefs.current[nextIndex]?.focus()
        return
      }
    }
    if (event.key === 'Escape' && editingSection) {
      event.preventDefault()
      if (!event.repeat) closeEditor()
      return
    }
    if (editingSection || !isNavigationKeyEvent(event)) return
    const key = normalizeNavigationKey(event.key)
    if (key === 'Enter' && !(event.target instanceof Element && event.target.closest('button'))) {
      event.preventDefault()
      if (!event.repeat) openSection(activeSection)
      return
    }
    if (/^[1-3]$/.test(key)) {
      event.preventDefault()
      const section = sectionOrder[Number(key) - 1]
      if (!event.repeat && section) openSection(section)
      return
    }
    const horizontal = key === 'ArrowLeft' || key === 'ArrowRight'
    const direction = key === 'ArrowLeft' || key === 'ArrowUp' ? -1
      : key === 'ArrowRight' || key === 'ArrowDown' ? 1 : 0
    if (!direction) return
    event.preventDefault()
    const cards = sectionOrder.flatMap(section => {
      const rect = sectionRefs.current[section]?.getBoundingClientRect()
      return rect ? [{ section, top: rect.top, center: rect.left + rect.width / 2 }] : []
    })
    const current = cards.find(card => card.section === activeSection)
    const next = current && (horizontal
      ? cards.filter(card => card.top === current.top && (card.center - current.center) * direction > 0)
        .sort((a, b) => (a.center - b.center) * direction)[0]?.section
      : cards.filter(card => (card.top - current.top) * direction > 0)
        .sort((a, b) => (a.top - b.top) * direction || Math.abs(a.center - current.center) - Math.abs(b.center - current.center))[0]?.section)
    if (next) focusSection(next)
  }

  function choosePreset(index: number) {
    const preset = builderPresets[index]
    if (!preset) return
    const presetDraft = draftFromQuery(preset.query(businessDate))
    setDraft(presetDraft)
    setShowValidation(false)
    closeEditor()
  }

  function chooseDateShortcut(label: typeof dateShortcutLabels[number], range: 'Arrival' | 'Departure') {
    const offsets: Record<typeof dateShortcutLabels[number], [number, number]> = {
      Today: [0, 0], Tomorrow: [1, 1], Yesterday: [-1, -1],
      'Next 7': [0, 6], 'Last 7': [-6, 0], 'Next 30': [0, 29], 'Last 30': [-29, 0],
    }
    const [from, through] = offsets[label]
    setEditorDraft(current => ({
      ...current,
      [`${range}From`]: shiftBusinessDate(businessDate, from),
      [`${range}Through`]: shiftBusinessDate(businessDate, through),
      View: undefined,
    }))
    setShowValidation(false)
  }

  function updateDate(field: keyof Pick<SearchDraft, 'ArrivalFrom' | 'ArrivalThrough' | 'DepartureFrom' | 'DepartureThrough'>, value: string) {
    setEditorDraft(current => ({ ...current, [field]: value, View: undefined }))
    setShowValidation(false)
  }

  function toggleStatus(status: ReservationStatus) {
    setEditorDraft(current => ({
      ...current,
      View: undefined,
      Statuses: current.Statuses.includes(status)
        ? current.Statuses.filter(value => value !== status)
        : [...current.Statuses, status],
    }))
    setShowValidation(false)
  }

  return (
    <section className="advanced-reservation-search workspace-section-navigation" ref={rootRef} tabIndex={-1} aria-label="Advanced reservation search" onKeyDown={handleKeyDown}>
      {!editingSection && <div className="advanced-search-sections">
        <section className="advanced-search-section" data-active={activeSection === 'presets' ? '' : undefined}
          ref={element => { sectionRefs.current.presets = element }} tabIndex={-1} aria-labelledby="advanced-search-presets-title"
          onFocus={() => setActiveSection('presets')} onClick={event => { if (!(event.target instanceof Element) || !event.target.closest('button')) focusSection('presets') }}>
          <h3 id="advanced-search-presets-title">1. Presets</h3>
          <p>{builderPresets.find(preset => JSON.stringify(draftFromQuery(preset.query(businessDate))) === JSON.stringify(draft))?.label ?? 'Custom search'}</p>
          <button type="button" onClick={() => openSection('presets')}>Edit presets</button>
        </section>

        <section className="advanced-search-section" data-active={activeSection === 'dates' ? '' : undefined}
          ref={element => { sectionRefs.current.dates = element }} tabIndex={-1} aria-labelledby="advanced-search-dates-title"
          onFocus={() => setActiveSection('dates')} onClick={event => { if (!(event.target instanceof Element) || !event.target.closest('button')) focusSection('dates') }}>
          <h3 id="advanced-search-dates-title">2. Dates</h3>
          <p>{draft.View === 'Upcoming' ? 'From tomorrow onward' : ([
            draft.ArrivalFrom && `Arrival ${draft.ArrivalFrom}–${draft.ArrivalThrough}`,
            draft.DepartureFrom && `Scheduled departure ${draft.DepartureFrom}–${draft.DepartureThrough}`,
          ].filter(Boolean).join(' · ') || 'No date range')}</p>
          <button type="button" onClick={() => openSection('dates')}>Edit dates</button>
        </section>

        <section className="advanced-search-section" data-active={activeSection === 'statuses' ? '' : undefined}
          ref={element => { sectionRefs.current.statuses = element }} tabIndex={-1} aria-labelledby="advanced-search-statuses-title"
          onFocus={() => setActiveSection('statuses')} onClick={event => { if (!(event.target instanceof Element) || !event.target.closest('button')) focusSection('statuses') }}>
          <h3 id="advanced-search-statuses-title">3. Statuses</h3>
          <p>{draft.Statuses.length ? statusOptions.filter(option => draft.Statuses.includes(option.value)).map(option => option.label).join(', ') : 'All statuses'}</p>
          <button type="button" onClick={() => openSection('statuses')}>Edit statuses</button>
        </section>
      </div>}

      {editingSection === 'presets' && <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit presets">
        <h3>1. Presets</h3>
        <div className="advanced-search-controls">
          {builderPresets.map((preset, index) => (
            <button type="button" key={preset.label} onClick={() => choosePreset(index)}>{index + 1}. {preset.label}</button>
          ))}
        </div>
      </section>}

      {editingSection === 'dates' && <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit dates">
        <h3>2. Dates</h3>
        <div className="advanced-search-date-ranges">
          {(['Arrival', 'Departure'] as const).map(range => (
            <fieldset key={range}>
              <legend>{range} range</legend>
              <div className="advanced-search-controls" aria-label={`${range} date shortcuts`}>
                {dateShortcutLabels.map(label => <button type="button" key={label} onClick={() => chooseDateShortcut(label, range)}>{label}</button>)}
              </div>
              <label>From<input type="date" value={editorDraft[`${range}From`]} onChange={event => updateDate(`${range}From`, event.target.value)} /></label>
              <label>Through<input type="date" value={editorDraft[`${range}Through`]} onChange={event => updateDate(`${range}Through`, event.target.value)} /></label>
            </fieldset>
          ))}
        </div>
      </section>}

      {editingSection === 'statuses' && <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit statuses">
        <h3>3. Statuses</h3>
        <div className="advanced-search-statuses">
            {statusOptions.map(({ label, value }, index) => (
              <label key={value}>
                <input type="checkbox" ref={element => { statusRefs.current[index] = element }} checked={editorDraft.Statuses.includes(value) || (value === 'Upcoming' && editorDraft.View === 'Upcoming')} onChange={() => toggleStatus(value)} />
                <span>{index + 1}. {label}</span>
              </label>
            ))}
          </div>
      </section>}

      <div className="advanced-search-actions">
        {editingSection && <>
          {editingSection !== 'presets' && <button type="button" onClick={saveEditor}>Save changes</button>}
          <button type="button" onClick={closeEditor}>Cancel</button>
        </>}
        {!editingSection && <button type="button" onClick={applySearch}>Apply search</button>}
        {!editingSection && showValidation && <p role="alert">Complete at least one date range and check that each end date is on or after its start date.</p>}
      </div>
      {applied && JSON.stringify(toQuery(draft)) !== JSON.stringify(applied) && <p role="status">Draft changes have not been applied.</p>}
      {applied && <PropertyReservationResults key={`${JSON.stringify(applied)}-${applyVersion}`} propertyId={propertyId} query={applied} businessDate={businessDate} registerWorkspaceEntry={registerResultsEntry} />}
    </section>
  )
}
