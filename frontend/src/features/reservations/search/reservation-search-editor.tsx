import { useCallback, useLayoutEffect, useRef, useState, useContext } from 'react'
import { useWorkspaceSectionGrid } from '../../../app/workspace/use-workspace-section-grid'
import { FocusMenuContext, numberedLabel, shortcut, useShortcutScope } from '../../../app/status-bar/shortcut-context'
import ReservationSearchDateEditor from './reservation-search-date-editor'
import { builderPresets } from './reservation-list-presets'
import { dateBasisLabels, draftFromQuery, emptyDraft, hasValidRange, sameCriteria, statusOptions, type ReservationStatus, type SearchDates, type SearchDraft } from './reservation-search-criteria'

type Props = {
  businessDate: string
  draft: SearchDraft
  setDraft: (update: React.SetStateAction<SearchDraft>) => void
  applied: SearchDraft | null
  rootRef: React.RefObject<HTMLElement | null>
  onApply: () => void
  onCancel: () => void
  focusResults?: (() => void) | undefined
}

const sectionOrder = ['presets', 'dates', 'statuses'] as const
type SearchSection = typeof sectionOrder[number]
const editLabels = {
  presets: 'Presets',
  dates: 'Dates',
  statuses: 'Statuses',
} satisfies Record<SearchSection, string>

export default function ReservationSearchEditor({
  businessDate, draft, setDraft, applied, rootRef, onApply, onCancel, focusResults,
}: Props) {
  const focusMenu = useContext(FocusMenuContext)
  const [editorDraft, setEditorDraft] = useState<SearchDraft>(emptyDraft)
  const [editingSection, setEditingSection] = useState<SearchSection | null>(null)
  const [showValidation, setShowValidation] = useState(false)
  const [dateChanges, setDateChanges] = useState(false)
  const editorRef = useRef<HTMLElement>(null)
  const statusRefs = useRef<Array<HTMLInputElement | null>>([])
  const restoreOverviewFocus = useRef(false)
  const valid = hasValidRange(draft) || draft.View === 'Upcoming'

  function applySearch() {
    if (!valid) {
      setShowValidation(true)
      return
    }
    onApply()
  }

  function clearQuery() {
    setDraft(emptyDraft())
    setShowValidation(false)
  }

  const closeEditor = useCallback(() => {
    restoreOverviewFocus.current = true
    setEditingSection(null)
    setDateChanges(false)
  }, [])
  const saveEditor = useCallback(() => {
    setDraft({ ...editorDraft, Statuses: [...editorDraft.Statuses] })
    closeEditor()
  }, [closeEditor, editorDraft, setDraft])
  const openSection = useCallback((section: SearchSection) => {
    setEditorDraft({ ...draft, Statuses: [...draft.Statuses] })
    setEditingSection(section)
  }, [draft])
  const { activeSection, editSection, focusSection, focusProps, bindings, destinations, sectionProps } = useWorkspaceSectionGrid({
    order: sectionOrder,
    editLabels,
    enabled: editingSection === null,
    onEdit: openSection,
  })

  useLayoutEffect(() => {
    if (editingSection && editingSection !== 'dates') {
      editorRef.current?.focus()
    } else if (restoreOverviewFocus.current) {
      restoreOverviewFocus.current = false
      focusSection(activeSection)
    }
  }, [activeSection, editingSection, focusSection])

  const presetBindings = builderPresets.map((preset, index) =>
    shortcut(String(index + 1), preset.label, () => choosePreset(index), { category: 'action' }))
  const statusBindings = statusOptions.map(({ label, value }, index) =>
    shortcut(String(index + 1), label, () => {
      toggleStatus(value)
      statusRefs.current[index]?.focus()
    }, { category: 'action' }))
  const closeSection = shortcut('Escape', 'Cancel edit', closeEditor, { field: true })

  useShortcutScope(rootRef, { boundary: true, entry: editorRef, bindings:
    editingSection === 'presets' ? [...presetBindings, closeSection]
      : editingSection === 'statuses' ? [
        ...statusBindings,
        shortcut(['ArrowUp', 'ArrowDown'], 'Select status', moveStatus, {
          repeat: true, display: '↑ / ↓',
          when: target => target === editorRef.current || target.matches('input[type="checkbox"]'),
        }),
        shortcut('c', 'Clear statuses', clearStatuses, { category: 'action' }),
        shortcut('Ctrl+Enter', 'Save changes', saveEditor, { field: true, category: 'action' }),
        closeSection,
      ] : editingSection === 'dates' ? [] : [
        ...bindings,
        shortcut('c', 'Clear query', clearQuery, { category: 'action' }),
        shortcut('Ctrl+Enter', 'Apply search', applySearch, { field: true, category: 'action' }),
        shortcut('Escape', applied ? 'Cancel search edit' : 'Main menu', applied ? onCancel : focusMenu,
          { field: true }),
      ],
  })

  function moveStatus(key: string, target: Element) {
    const index = target instanceof HTMLInputElement ? statusRefs.current.indexOf(target) : -1
    const nextIndex = Math.max(0, Math.min(statusOptions.length - 1, index + (key === 'ArrowUp' ? -1 : 1)))
    statusRefs.current[nextIndex]?.focus()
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
    <section className="advanced-reservation-search workspace-section-navigation" ref={rootRef} tabIndex={-1} aria-label="Advanced reservation search">
      {!editingSection && <div className="advanced-search-sections workspace-section-grid">
        <section className="advanced-search-section" {...sectionProps('presets')} {...focusProps('presets')}
          aria-labelledby="advanced-search-presets-title">
          <h3 id="advanced-search-presets-title">{numberedLabel(destinations[0]!)}</h3>
          <p>{builderPresets.find(preset => sameCriteria(draftFromQuery(preset.query(businessDate)), draft))?.label ?? 'Custom search'}</p>
          <button type="button" onClick={() => editSection('presets')}>Edit presets</button>
        </section>

        <section className="advanced-search-section" {...sectionProps('dates')} {...focusProps('dates')}
          aria-labelledby="advanced-search-dates-title">
          <h3 id="advanced-search-dates-title">{numberedLabel(destinations[1]!)}</h3>
          <p>{dateBasisLabels[draft.DateFilter]} · {draft.View === 'Upcoming' ? 'From tomorrow onward'
            : draft.StartDate && draft.EndDate ? `${draft.StartDate} – ${draft.EndDate}`
            : draft.StartDate || draft.EndDate ? 'Incomplete date range' : 'No date range'}</p>
          <button type="button" onClick={() => editSection('dates')}>Edit dates</button>
        </section>

        <section className="advanced-search-section" {...sectionProps('statuses')} {...focusProps('statuses')}
          aria-labelledby="advanced-search-statuses-title">
          <h3 id="advanced-search-statuses-title">{numberedLabel(destinations[2]!)}</h3>
          <p>{draft.Statuses.length ? statusOptions.filter(option => draft.Statuses.includes(option.value)).map(option => option.label).join(', ') : 'All statuses'}</p>
          <button type="button" onClick={() => editSection('statuses')}>Edit statuses</button>
        </section>
      </div>}

      {editingSection === 'presets' && <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit presets">
        <h3>{numberedLabel(destinations[0]!)}</h3>
        <div className="advanced-search-controls">
          {presetBindings.map((binding, index) => (
            <button type="button" key={binding.hint.label} onClick={() => choosePreset(index)}>{numberedLabel(binding)}</button>
          ))}
        </div>
      </section>}

      {editingSection === 'dates' && <ReservationSearchDateEditor editorRef={editorRef} businessDate={businessDate}
        dates={draft} upcoming={draft.View === 'Upcoming'} onSave={saveDates} onBack={closeEditor} focusResults={focusResults} onChanges={setDateChanges} />}

      {editingSection === 'statuses' && <section className="advanced-search-editor" ref={editorRef} tabIndex={-1} aria-label="Edit statuses">
        <h3>{numberedLabel(destinations[2]!)}</h3>
        <div className="advanced-search-statuses">
          {statusOptions.map(({ value }, index) => (
            <label key={value}>
              <input type="checkbox" ref={element => { statusRefs.current[index] = element }} checked={editorDraft.Statuses.includes(value) || (value === 'Upcoming' && editorDraft.View === 'Upcoming')} onChange={() => toggleStatus(value)} />
              <span>{numberedLabel(statusBindings[index]!)}</span>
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
        {!editingSection && <>
          <button type="button" onClick={applySearch}>Apply search</button>
          <button type="button" onClick={clearQuery}>Clear query</button>
          {applied && <button type="button" onClick={onCancel}>Cancel</button>}
        </>}
        {focusResults && editingSection !== 'dates' && <button type="button" onClick={focusResults}>Focus results</button>}
        {!editingSection && showValidation && <p role="alert">Enter a start and end date. The end date must be on or after the start date.</p>}
      </div>
      {applied && (!sameCriteria(draft, applied) || dateChanges
        || (editingSection === 'statuses' && !sameCriteria(editorDraft, draft)))
        && <p role="status">Draft changes have not been applied.</p>}
    </section>
  )
}
