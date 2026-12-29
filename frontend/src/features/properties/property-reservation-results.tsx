import { useCallback, useEffect, useId, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import {
  SearchPropertyReservations,
  type SearchPropertyReservationsResult,
  type PropertyReservationsQuery,
} from '../../api/properties/search-property-reservations'
import ReservationDetails from '../reservations/reservation-details'
import ReservationTable from '../reservations/reservation-table'
import { createScreenNavigation } from '../workspace/screen-navigation'
import { useShortcuts, type ShortcutHint } from '../status-bar/shortcut-context'
import './property-reservation-results.css'

type PropertyReservationResultsProps = {
  businessDate?: string | undefined
  propertyId: string
  query: PropertyReservationsQuery
  registerWorkspaceEntry: (element: HTMLElement | null) => void
  builderNavigation?: {
    onBack: () => void
    onKeyDown: (event: KeyboardEvent<HTMLTableElement>) => void
    hints: readonly ShortcutHint[]
  }
}

type PageRequest = {
  page: number
  searchText: string
  recoverEmptyPage?: boolean
}

const filterShortcuts: ShortcutHint[] = [
  { keys: 'Enter', label: 'Results' },
  { keys: 'Esc', label: 'Back to results' },
]

export default function PropertyReservationResults(props: PropertyReservationResultsProps) {
  return (
    <PaginatedReservationResults
      key={JSON.stringify([props.propertyId, props.query])}
      {...props}
    />
  )
}

function PaginatedReservationResults({ businessDate, propertyId, query, registerWorkspaceEntry, builderNavigation }: PropertyReservationResultsProps) {
  const [filter, setFilter] = useState(query.SearchText ?? '')
  const [request, setRequest] = useState<PageRequest>({ page: Number(query.Page ?? 1), searchText: filter.trim() })
  const [response, setResponse] = useState<{
    request: PageRequest
    result: SearchPropertyReservationsResult
  } | null>(null)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [openReservationId, setOpenReservationId] = useState<string | null>(null)
  const refreshOnReturn = useRef(false)
  const restoreListFocus = useRef(false)
  const listRef = useRef<HTMLTableElement>(null)
  const filterRef = useRef<HTMLInputElement>(null)
  const filterId = useId()
  const searchText = filter.trim()

  const attachList = useCallback((element: HTMLTableElement | null) => {
    listRef.current = element
  }, [])

  useLayoutEffect(() => {
    if (openReservationId) return
    registerWorkspaceEntry(listRef.current)
    if (restoreListFocus.current) {
      listRef.current?.focus()
      restoreListFocus.current = false
    }
    return () => registerWorkspaceEntry(null)
  }, [openReservationId, registerWorkspaceEntry])

  // Apply Search After Typing
  useEffect(() => {
    if (searchText === request.searchText) return

    const timer = window.setTimeout(() => {
      setSelectedId(null)
      setRequest({ page: 1, searchText })
    }, 250)
    return () => window.clearTimeout(timer)
  }, [searchText, request.searchText])

  // Load the Requested Page
  useEffect(() => {
    let ignore = false

    function fetchPage(page: number) {
      return SearchPropertyReservations(propertyId, {
        ...query,
        Page: page,
        SearchText: request.searchText,
      })
    }

    async function loadPage() {
      let page = request.page
      let result = await fetchPage(page)

      while (!ignore && request.recoverEmptyPage && page > 1 && result.ok && result.value.items.length === 0) {
        page -= 1
        result = await fetchPage(page)
      }

      if (!ignore) setResponse({ request, result })
    }

    void loadPage()
    return () => { ignore = true }
  }, [propertyId, query, request])

  const result = searchText === request.searchText && response?.request === request ? response.result : null
  const page = result?.ok ? result.value : null
  const currentPage = Number(page?.page ?? request.page)
  const reservations = page?.items ?? []
  const selectedReservation = reservations.find(reservation => reservation.id === selectedId) ?? reservations[0]
  const canOpen = selectedReservation !== undefined
  const canRefresh = result !== null
  const canGoPrevious = result !== null && currentPage > 1
  const canGoNext = page?.hasNextPage === true
  const hasFilter = filter.length > 0

  const openReservation = useCallback((reservationId: string) => {
    setSelectedId(reservationId)
    setOpenReservationId(reservationId)
  }, [])

  const selectedReservationId = selectedReservation?.id
  const openSelectedReservation = useCallback(() => {
    if (selectedReservationId) openReservation(selectedReservationId)
  }, [openReservation, selectedReservationId])

  const navigation = useMemo(() => createScreenNavigation({
    back: builderNavigation ? { label: 'Back to search builder', run: builderNavigation.onBack } : undefined,
    activate: canOpen ? { label: 'Open reservation', run: openSelectedReservation } : undefined,
  }), [builderNavigation, canOpen, openSelectedReservation])

  const listShortcuts = useMemo<ShortcutHint[]>(() => [
    ...(reservations.length > 1 ? [
      { keys: '↑ / ↓', label: 'Select row' },
      { keys: 'Home / End', label: 'First / last row' },
    ] : []),
    ...navigation.hints,
    ...(canGoNext ? [{ keys: 'n / PgDn', label: 'Next page' }] : []),
    ...(canGoPrevious ? [{ keys: 'p / PgUp', label: 'Previous page' }] : []),
    ...(canRefresh ? [{ keys: 'r', label: 'Refresh' }] : []),
    { keys: '/', label: 'Filter' },
    ...(hasFilter ? [{ keys: 'c', label: 'Clear filter' }] : []),
    ...(builderNavigation?.hints ?? [{ keys: 'Esc', label: 'Main menu' }]),
  ], [reservations.length, navigation, canGoNext, canGoPrevious, canRefresh, hasFilter, builderNavigation])
  useShortcuts(listRef, listShortcuts)
  useShortcuts(filterRef, filterShortcuts)

  const reservationActions = {
    selectReservation: (reservationId: string) => {
      setSelectedId(reservationId)
      if (document.activeElement !== listRef.current) {
        listRef.current?.focus({ preventScroll: true })
      }
    },
  }

  function returnToResults() {
    if (refreshOnReturn.current) {
      refresh()
      refreshOnReturn.current = false
    }
    restoreListFocus.current = true
    setOpenReservationId(null)
  }

  function changePage(direction: -1 | 1) {
    if (direction === -1 ? !canGoPrevious : !canGoNext) return
    setSelectedId(null)
    setRequest({ page: currentPage + direction, searchText: request.searchText })
  }

  function refresh() {
    if (!canRefresh) return
    const selected = reservations.find(reservation => reservation.id === selectedId) ?? reservations[0]
    setSelectedId(selected?.id ?? null)
    setRequest({ ...request, page: currentPage, recoverEmptyPage: true })
  }

  function clearFilter() {
    setFilter('')
    setSelectedId(null)
    setRequest({ page: 1, searchText: '' })
  }

  function handleListKeyDown(event: KeyboardEvent<HTMLTableElement>) {
    if (navigation.handleKeyDown(event)) return
    builderNavigation?.onKeyDown(event)
    if (event.defaultPrevented) return

    switch (event.key) {
      case '/':
        event.preventDefault()
        filterRef.current?.focus()
        filterRef.current?.select()
        break
      case 'n':
      case 'PageDown':
        event.preventDefault()
        if (!event.repeat) changePage(1)
        break
      case 'p':
      case 'PageUp':
        event.preventDefault()
        if (!event.repeat) changePage(-1)
        break
      case 'r':
        event.preventDefault()
        if (!event.repeat) refresh()
        break
      case 'c':
        if (!hasFilter) return
        event.preventDefault()
        if (!event.repeat) clearFilter()
        break
    }
  }

  function handleFilterKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing) return
    if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return
    if (event.key !== 'Enter' && event.key !== 'Escape') return

    event.preventDefault()
    if (event.repeat) return
    if (event.key === 'Enter') {
      setSelectedId(null)
      if (searchText !== request.searchText) setRequest({ page: 1, searchText })
    }
    listRef.current?.focus()
  }

  return (
    <div className="property-reservations">
      <section className={builderNavigation ? 'property-reservation-results reservation-builder-results' : 'property-reservation-results'}
        aria-label="Reservation results" hidden={openReservationId !== null}>
        {builderNavigation && <h3 className="reservation-results-heading">4. Results</h3>}
        <div className="reservation-toolbar">
          <button type="button" aria-disabled={!canOpen} onClick={openSelectedReservation}>
            Open reservation
          </button>
          <button type="button" aria-disabled={!canRefresh} onClick={refresh}>
            Refresh
          </button>
          <div className="reservation-filter">
            <label htmlFor={filterId}>Filter by guest name or room number</label>
            <div className="reservation-filter-controls">
              <input
                id={filterId}
                ref={filterRef}
                type="text"
                value={filter}
                onChange={event => setFilter(event.target.value)}
                onKeyDown={handleFilterKeyDown}
              />
              {hasFilter && (
                <button type="button" onClick={() => {
                  filterRef.current?.focus()
                  clearFilter()
                }}>
                  Clear filter
                </button>
              )}
            </div>
          </div>
        </div>
        <div className="reservation-list">
          <ReservationTable
            businessDate={businessDate}
            tableRef={attachList}
            reservations={reservations}
            selectedReservationId={selectedId}
            onSelectReservation={reservationActions.selectReservation}
            onOpenReservation={openReservation}
            onListKeyDown={handleListKeyDown}
            loading={result === null}
          />
          {result === null && <p role="status">Loading reservations…</p>}
          {result?.ok === false && <p role="alert">Could not load reservations.</p>}
          {page && reservations.length === 0 && <p role="status">No matching reservations.</p>}
        </div>
        <nav className="reservation-pages" aria-label="Reservation pages">
          <button type="button" aria-disabled={!canGoPrevious} onClick={() => changePage(-1)}>
            Previous
          </button>
          <span aria-live="polite">Page {currentPage}</span>
          <button type="button" aria-disabled={!canGoNext} onClick={() => changePage(1)}>
            Next
          </button>
        </nav>
      </section>
      {openReservationId && (
        <ReservationDetails
          businessDate={businessDate}
          key={openReservationId}
          reservationId={openReservationId}
          propertyId={propertyId}
          registerWorkspaceEntry={registerWorkspaceEntry}
          onBack={returnToResults}
          onSaved={() => { refreshOnReturn.current = true }}
        />
      )}
    </div>
  )
}
