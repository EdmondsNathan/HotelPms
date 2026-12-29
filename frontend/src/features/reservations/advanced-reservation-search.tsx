import { useCallback, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import type { PropertyReservationsQuery } from '../../api/properties/search-property-reservations'
import PropertyReservationResults from '../properties/property-reservation-results'
import { isNavigationKeyEvent } from '../workspace/screen-navigation'
import { useWorkspaceSectionGrid } from '../workspace/use-workspace-section-grid'
import { useShortcuts } from '../status-bar/shortcut-context'
import ReservationSearchDateEditor from './reservation-search-date-editor'
import { builderPresets, dateBasisLabels, type SearchDates } from './reservation-list-screens'
import './advanced-reservation-search.css'

type ReservationStatus = NonNullable<PropertyReservationsQuery['Statuses']>[number]
type AdvancedReservationSearchProps = {
  propertyId: string
  businessDate: string
  registerWorkspaceEntry: (element: HTMLElement | null) => void
}

type SearchDraft = SearchDates & {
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
const editLabels = {
  presets: 'Edit presets',
  dates: 'Edit dates',
  statuses: 'Edit statuses',
} satisfies Record<SearchSection, string>

const resultsHint = { keys: '4', label: 'Focus results' }
const sectionNumberHints = sectionOrder.map((section, index) => ({ keys: String(index + 1), label: editLabels[section] }))

function emptyDraft(): SearchDraft {
  return { StartDate: '', EndDate: '', DateFilter: 'StayOverlap', Statuses: [] }
}

function draftFromQuery(query: PropertyReservationsQuery): SearchDraft {
  return {
    StartDate: query.StartDate ?? '',
    EndDate: query.EndDate ?? '',
    DateFilter: query.DateFilter ?? (query.View === 'Upcoming' ? 'DateIn' : 'StayOverlap'),
    Statuses: query.View === 'Upcoming' ? ['Upcoming'] : [...(query.Statuses ?? [])],
    View: query.View,
    OrderBy: query.OrderBy,
    Descending: query.Descending,
  }
}

function toQuery(draft: SearchDraft): PropertyReservationsQuery {
  return {
    ...(!draft.View ? { StartDate: draft.StartDate, EndDate: draft.EndDate, DateFilter: draft.DateFilter } : {}),
    ...(draft.Statuses.length && draft.View !== 'Upcoming' ? { Statuses: draft.Statuses } : {}),
    ...(draft.View ? { View: draft.View } : {}),
    ...(draft.OrderBy ? { OrderBy: draft.OrderBy } : {}),
    ...(draft.Descending !== undefined ? { Descending: draft.Descending } : {}),
    Page: 1,
  }
}

function hasValidRange({ StartDate, EndDate }: SearchDates) {
  return Boolean(StartDate && EndDate && StartDate <= EndDate)
}

export default function AdvancedReservationSearch({ propertyId, businessDate, registerWorkspaceEntry }: AdvancedReservationSearchProps) {
  const [draft, setDraft] = useState<SearchDraft>(emptyDraft)
  const [editorDraft, setEditorDraft] = useState<SearchDraft>(emptyDraft)
  const [applied, setApplied] = useState<PropertyReservationsQuery | null>(null)
  const [applyVersion, setApplyVersion] = useState(0)
  const [editingSection, setEditingSection] = useState<SearchSection | null>(null)
  const [showValidation, setShowValidation] = useState(false)
  const rootRef = useRef<HTMLElement>(null)
  const editorRef = useRef<HTMLElement>(null)
  const resultsEntryRef = useRef<HTMLElement>(null)
  const statusRefs = useRef<Array<HTMLInputElement | null>>([])
  const restoreOverviewFocus = useRef(false)
  const focusAppliedResults = useRef(false)
  const valid = hasValidRange(draft) || draft.View === 'Upcoming'

  useLayoutEffect(() => {
    registerWorkspaceEntry(rootRef.current)
    return () => registerWorkspaceEntry(null)
  }, [registerWorkspaceEntry])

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
    resultsEntryRef.current = element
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
    setEditorDraft({ ...draft, Statuses: [...draft.Statuses] })
    setEditingSection(section)
  }, [draft])
  const { activeSection, editSection, focusSection, focusProps, handleKeyDown: handleSectionKeyDown, hints, sectionProps } = useWorkspaceSectionGrid({
    order: sectionOrder,
    editLabels,
    enabled: editingSection === null,
    onEdit: openSection,
  })

  useLayoutEffect(() => {
    if (editingSection) {
      editorRef.current?.focus()
    } else if (restoreOverviewFocus.current) {
      restoreOverviewFocus.current = false
      focusSection(activeSection)
    }
  }, [activeSection, editingSection, focusSection])

  const shortcuts = useMemo(() => {
    if (!editingSection) return [
      ...hints,
      ...(applied ? [resultsHint] : []),
      { keys: 'c', label: 'Clear query' },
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
        { keys: 'c', label: 'Clear statuses' },
      ] : []),
      { keys: 'Ctrl+Enter', label: 'Save changes' },
      cancel,
    ]
  }, [applied, editingSection, hints])
  useShortcuts(rootRef, shortcuts)

  function handleDestinationKey(event: KeyboardEvent<HTMLElement>) {
    if (editingSection || !isNavigationKeyEvent(event)) return
    if (event.key === '4' && applied) {
      event.preventDefault()
      if (!event.repeat) resultsEntryRef.current?.focus()
    }
  }

  const builderNavigation = {
    onBack: () => {
      if (editingSection) editorRef.current?.focus()
      else focusSection(activeSection)
    },
    onKeyDown: (event: KeyboardEvent<HTMLTableElement>) => {
      handleDestinationKey(event)
      if (editingSection || !isNavigationKeyEvent(event)) return
      const section = /^[1-3]$/.test(event.key) ? sectionOrder[Number(event.key) - 1] : undefined
      if (!section) return
      event.preventDefault()
      if (!event.repeat) editSection(section)
    },
    hints: editingSection ? [] : [...sectionNumberHints, resultsHint],
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing || event.altKey || event.metaKey || event.shiftKey) return
    if (applied && event.target instanceof Element && event.target.closest('.property-reservations')) return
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
    if (editingSection === 'statuses' && event.key === 'c') {
      event.preventDefault()
      if (!event.repeat) clearStatuses()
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
    if (!editingSection && event.key === 'c' && isNavigationKeyEvent(event)) {
      event.preventDefault()
      if (!event.repeat) {
        setDraft(emptyDraft())
        setShowValidation(false)
      }
      return
    }
    handleDestinationKey(event)
    handleSectionKeyDown(event)
  }

  function choosePreset(index: number) {
    const preset = builderPresets[index]
    if (!preset) return
    const presetDraft = draftFromQuery(preset.query(businessDate))
    setDraft(presetDraft)
    setShowValidation(false)
    closeEditor()
  }

  function saveDates(dates: SearchDates, upcoming: boolean) {
    setDraft(current => ({ ...current, ...dates, View: upcoming ? current.View : undefined }))
    setShowValidation(false)
    closeEditor()
  }

  function clearStatuses() {
    setEditorDraft(current => ({ ...current, View: undefined, Statuses: [] }))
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
      {!editingSection && <div className="advanced-search-sections workspace-section-grid">
        <section className="advanced-search-section" {...sectionProps('presets')} {...focusProps('presets')}
          aria-labelledby="advanced-search-presets-title">
          <h3 id="advanced-search-presets-title">1. Presets</h3>
          <p>{builderPresets.find(preset => JSON.stringify(draftFromQuery(preset.query(businessDate))) === JSON.stringify(draft))?.label ?? 'Custom search'}</p>
          <button type="button" onClick={() => editSection('presets')}>Edit presets</button>
        </section>

        <section className="advanced-search-section" {...sectionProps('dates')} {...focusProps('dates')}
          aria-labelledby="advanced-search-dates-title">
          <h3 id="advanced-search-dates-title">2. Dates</h3>
          <p>{dateBasisLabels[draft.DateFilter]} · {draft.View === 'Upcoming' ? 'From tomorrow onward'
            : draft.StartDate && draft.EndDate ? `${draft.StartDate} – ${draft.EndDate}`
            : draft.StartDate || draft.EndDate ? 'Incomplete date range' : 'No date range'}</p>
          <button type="button" onClick={() => editSection('dates')}>Edit dates</button>
        </section>

        <section className="advanced-search-section" {...sectionProps('statuses')} {...focusProps('statuses')}
          aria-labelledby="advanced-search-statuses-title">
          <h3 id="advanced-search-statuses-title">3. Statuses</h3>
          <p>{draft.Statuses.length ? statusOptions.filter(option => draft.Statuses.includes(option.value)).map(option => option.label).join(', ') : 'All statuses'}</p>
          <button type="button" onClick={() => editSection('statuses')}>Edit statuses</button>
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

      {editingSection === 'dates' && <ReservationSearchDateEditor editorRef={editorRef} businessDate={businessDate}
        dates={draft} upcoming={draft.View === 'Upcoming'} onSave={saveDates} onBack={closeEditor} />}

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
        {editingSection && editingSection !== 'dates' && <>
          {editingSection !== 'presets' && <button type="button" onClick={saveEditor}>Save changes</button>}
          <button type="button" onClick={closeEditor}>Cancel</button>
          {editingSection === 'statuses' && <button type="button" onClick={clearStatuses}>Clear statuses</button>}
        </>}
        {!editingSection && <button type="button" onClick={applySearch}>Apply search</button>}
        {!editingSection && showValidation && <p role="alert">Enter a start and end date. The end date must be on or after the start date.</p>}
      </div>
      {applied && JSON.stringify(toQuery(draft)) !== JSON.stringify(applied) && <p role="status">Draft changes have not been applied.</p>}
      {applied && <PropertyReservationResults key={`${JSON.stringify(applied)}-${applyVersion}`} propertyId={propertyId} query={applied} businessDate={businessDate} registerWorkspaceEntry={registerResultsEntry}
        builderNavigation={builderNavigation} />}
    </section>
  )
}
