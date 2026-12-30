import { useCallback, useLayoutEffect, useMemo, useRef, useState } from 'react'
import type { Destination } from '../../../app/destination'
import { numberedLabel, shortcut } from '../../../app/status-bar/shortcut-context'
import { builderPresets, reservationListScreens } from './reservation-list-presets'
import ReservationResults, { type QuickFilter } from './reservation-results'
import { dateBasisLabels, draftFromQuery, emptyDraft, sameCriteria, statusOptions, toQuery, type SearchDraft } from './reservation-search-criteria'
import ReservationSearchEditor from './reservation-search-editor'
import './reservation-search.css'

type Props = {
  propertyId: string
  businessDate: string
  destination: Destination
  registerWorkspaceEntry: (element: HTMLElement | null) => void
}

export default function ReservationSearch({ propertyId, businessDate, destination, registerWorkspaceEntry }: Props) {
  const [applied, setApplied] = useState<SearchDraft | null>(() => {
    const definition = reservationListScreens.find(item => item.screen === destination)
    return definition ? draftFromQuery(definition.query(businessDate)) : null
  })
  const [draft, setDraft] = useState(() => applied ?? emptyDraft())
  const [editorOpen, setEditorOpen] = useState(!applied)
  const [detailsOpen, setDetailsOpen] = useState(false)
  const [applyVersion, setApplyVersion] = useState(0)
  const [quickFilter, setQuickFilter] = useState<QuickFilter>({ text: '' })
  const editorEntry = useRef<HTMLElement>(null)
  const lastEditorFocus = useRef<HTMLElement | null>(null)
  const resultsEntry = useRef<HTMLElement | null>(null)
  const focusAppliedResults = useRef(false)
  const focusEditorOnOpen = useRef(false)
  const query = useMemo(() => applied && toQuery(applied), [applied])

  useLayoutEffect(() => {
    if (query) return
    registerWorkspaceEntry(editorEntry.current)
    return () => registerWorkspaceEntry(null)
  }, [query, registerWorkspaceEntry])

  useLayoutEffect(() => {
    if (editorOpen && focusEditorOnOpen.current) {
      editorEntry.current?.focus()
      focusEditorOnOpen.current = false
    }
  }, [editorOpen])

  const registerResultsEntry = useCallback((element: HTMLElement | null) => {
    resultsEntry.current = element
    registerWorkspaceEntry(element)
    if (element && focusAppliedResults.current) {
      focusAppliedResults.current = false
      element.focus()
    }
  }, [registerWorkspaceEntry])

  function openSearchEditor() {
    if (editorOpen) {
      const previous = lastEditorFocus.current
      if (previous && editorEntry.current?.contains(previous)) previous.focus()
      else editorEntry.current?.focus()
    } else {
      focusEditorOnOpen.current = true
      setEditorOpen(true)
    }
  }

  const editSearch = shortcut('1', 'Edit search', openSearchEditor)
  const focusResults = useCallback(() => resultsEntry.current?.focus(), [])

  function applySearch() {
    focusAppliedResults.current = true
    setApplied(draft)
    setEditorOpen(false)
    setApplyVersion(version => version + 1)
  }

  function cancelEdit() {
    if (!applied) return
    setDraft(applied)
    setEditorOpen(false)
    resultsEntry.current?.focus()
  }

  return (
    <>
      {editorOpen && (
        <div hidden={detailsOpen} onFocus={event => { lastEditorFocus.current = event.target }}>
          <ReservationSearchEditor businessDate={businessDate} draft={draft} setDraft={setDraft}
            applied={applied} rootRef={editorEntry} onApply={applySearch} onCancel={cancelEdit}
            focusResults={applied ? focusResults : undefined} />
        </div>
      )}
      {applied && query && (
        <ReservationResults key={applyVersion} propertyId={propertyId} businessDate={businessDate} query={query}
          quickFilter={quickFilter} onFilterChange={text => setQuickFilter({ text })}
          registerWorkspaceEntry={registerResultsEntry} onDetailsChange={setDetailsOpen} editSearch={editSearch}>
          <div className="reservation-search-summary">
            <p><strong>Applied search</strong> · {describeSearch(applied, businessDate)}</p>
            <button type="button" onClick={openSearchEditor}>{numberedLabel(editSearch)}</button>
          </div>
        </ReservationResults>
      )}
    </>
  )
}

function describeSearch(criteria: SearchDraft, businessDate: string) {
  const preset = builderPresets.find(item => sameCriteria(draftFromQuery(item.query(businessDate)), criteria))
  const range = criteria.View === 'Upcoming' ? 'From tomorrow onward'
    : `${dateBasisLabels[criteria.DateFilter]} · ${criteria.StartDate} – ${criteria.EndDate}`
  const statuses = statusOptions.filter(option => criteria.Statuses.includes(option.value))
    .map(option => option.label).join(', ') || 'All statuses'
  return [preset?.label, range, statuses].filter(Boolean).join(' · ')
}
