import { useCallback, useId, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import {
  SearchPropertyReservations,
  type SearchPropertyReservationsResult,
  type PropertyReservationsQuery,
} from '../../../api/properties/search-property-reservations'
import { getPropertyReservationByConfirmationCode } from '../../../api/properties/get-property-reservation-by-confirmation-code'
import { ErrorKind } from '../../../api/api-error'
import { Ok } from '../../../types/result'
import ReservationDetails from '../reservation-details'
import ReservationTable from './reservation-table'
import { numberedLabel, shortcut, useShortcutScope, type ShortcutBinding } from '../../../app/status-bar/shortcut-context'
import './reservation-results.css'

// Each raw edit has its own identity, even when the trimmed text matches an earlier request.
export type QuickFilter = { text: string }

type ReservationResultsProps = {
  businessDate?: string | undefined
  propertyId: string
  query: PropertyReservationsQuery
  quickFilter: QuickFilter
  onFilterChange: (text: string) => void
  registerWorkspaceEntry: (element: HTMLElement | null) => void
  editSearch?: ShortcutBinding
  onDetailsChange?: (open: boolean) => void
  children?: ReactNode
}

type PageRequest = {
  page: number
  filter: QuickFilter
  recoverEmptyPage?: boolean
}

export default function ReservationResults({
  businessDate, propertyId, query, quickFilter, onFilterChange, registerWorkspaceEntry,
  editSearch, onDetailsChange, children,
}: ReservationResultsProps) {
  const [request, setRequest] = useState<PageRequest>({ page: 1, filter: quickFilter })
  const [response, setResponse] = useState<{
    request: PageRequest
    result: SearchPropertyReservationsResult
  } | null>(null)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [openReservationId, setOpenReservationId] = useState<string | null>(null)
  const refreshOnReturn = useRef(false)
  const restoreListFocus = useRef(false)
  const resultsRef = useRef<HTMLElement>(null)
  const listRef = useRef<HTMLTableElement>(null)
  const filterRef = useRef<HTMLInputElement>(null)
  const filterId = useId()
  const filterPending = request.filter !== quickFilter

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

  // Debounce Each Filter Edit
  useLayoutEffect(() => {
    if (!filterPending) return
    const timer = window.setTimeout(() => {
      setSelectedId(null)
      setRequest({ page: 1, filter: quickFilter })
    }, 250)
    return () => window.clearTimeout(timer)
  }, [filterPending, quickFilter])

  // Load the Requested Page
  useLayoutEffect(() => {
    if (filterPending) return
    let ignore = false

    async function fetchPage(page: number): Promise<SearchPropertyReservationsResult> {
      const searchText = request.filter.text.trim()
      if (/^R[0-9]{8}$/i.test(searchText)) {
        const result = await getPropertyReservationByConfirmationCode(propertyId, searchText.toUpperCase())
        if (!result.ok && (result.error.kind !== ErrorKind.Http || result.error.status !== 404)) {
          return result
        }

        return Ok({
          items: result.ok ? [result.value] : [],
          page: 1,
          pageSize: 1,
          hasNextPage: false,
        })
      }

      const membershipNumber = /^M[0-9]{6,19}$/i.test(searchText) ? searchText.toUpperCase() : null
      return SearchPropertyReservations(propertyId, {
        ...query,
        Page: page,
        PageSize: 10,
        ...(membershipNumber
          ? { MembershipNumber: membershipNumber }
          : { SearchText: searchText }),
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
  }, [filterPending, propertyId, query, request])

  const result = !filterPending && response?.request === request ? response.result : null
  const page = result?.ok ? result.value : null
  const currentPage = Number(page?.page ?? request.page)
  const reservations = page?.items ?? []
  const selectedIndex = Math.max(0, reservations.findIndex(reservation => reservation.id === selectedId))
  const selectedReservation = reservations[selectedIndex]
  const canOpen = selectedReservation !== undefined
  const canRefresh = result !== null
  const canGoPrevious = result !== null && currentPage > 1
  const canGoNext = page?.hasNextPage === true
  const hasFilter = quickFilter.text.length > 0

  const openReservation = useCallback((reservationId: string) => {
    setSelectedId(reservationId)
    setOpenReservationId(reservationId)
    onDetailsChange?.(true)
  }, [onDetailsChange])

  const selectedReservationId = selectedReservation?.id
  const openSelectedReservation = useCallback(() => {
    if (selectedReservationId) openReservation(selectedReservationId)
  }, [openReservation, selectedReservationId])

  const focusFilter = shortcut('2', 'Quick filter', () => {
    filterRef.current?.focus()
    filterRef.current?.select()
  })
  const focusGrid = shortcut('3', 'Results grid', () => listRef.current?.focus())
  const next = shortcut(['n', 'PageDown'], 'Next page', () => changePage(1),
    { enabled: canGoNext, display: 'n / PgDn' })
  const previous = shortcut(['p', 'PageUp'], 'Previous page', () => changePage(-1),
    { enabled: canGoPrevious, display: 'p / PgUp' })

  useShortcutScope(resultsRef, {
    entry: listRef,
    bindings: [...(editSearch ? [editSearch] : []), focusFilter, focusGrid],
  })
  useShortcutScope(listRef, { bindings: [
    shortcut(['ArrowUp', 'ArrowDown'], 'Select row', moveRow,
      { enabled: reservations.length > 1, repeat: true, display: '↑ / ↓' }),
    shortcut(['Home', 'End'], 'First / last row', moveRow,
      { enabled: reservations.length > 1, repeat: true }),
    shortcut('Enter', 'Open reservation', openSelectedReservation, { enabled: canOpen }),
    next, previous,
    shortcut('r', 'Refresh', refresh, { enabled: canRefresh, category: 'action' }),
    shortcut('c', 'Clear filter', clearFilter, { enabled: hasFilter, category: 'action' }),
  ] })
  useShortcutScope(filterRef, { bindings: [
    shortcut('Enter', 'Results', () => leaveFilter(true), { field: true }),
    shortcut('Escape', 'Back to results', () => leaveFilter(false), { field: true }),
  ] })

  function selectReservation(reservationId: string) {
    setSelectedId(reservationId)
    if (document.activeElement !== listRef.current) {
      listRef.current?.focus({ preventScroll: true })
    }
  }

  function returnToResults() {
    if (refreshOnReturn.current) {
      refresh()
      refreshOnReturn.current = false
    }
    restoreListFocus.current = true
    setOpenReservationId(null)
    onDetailsChange?.(false)
  }

  function changePage(direction: -1 | 1) {
    if (direction === -1 ? !canGoPrevious : !canGoNext) return
    setSelectedId(null)
    setRequest({ page: currentPage + direction, filter: quickFilter })
  }

  function refresh() {
    if (!canRefresh) return
    const selected = reservations.find(reservation => reservation.id === selectedId) ?? reservations[0]
    setSelectedId(selected?.id ?? null)
    setRequest({ ...request, page: currentPage, recoverEmptyPage: true })
  }

  function clearFilter() {
    onFilterChange('')
  }

  function moveRow(key: string) {
    const last = reservations.length - 1
    const nextIndex = key === 'Home' ? 0 : key === 'End' ? last
      : Math.max(0, Math.min(last, selectedIndex + (key === 'ArrowUp' ? -1 : 1)))
    const nextReservation = reservations[nextIndex]
    if (!nextReservation) return
    selectReservation(nextReservation.id)
    listRef.current?.tBodies[0]?.rows[nextIndex]?.scrollIntoView?.({ block: 'nearest' })
  }

  function leaveFilter(flush: boolean) {
    if (flush && filterPending) {
      setSelectedId(null)
      setRequest({ page: 1, filter: quickFilter })
    }
    listRef.current?.focus()
  }

  return (
    <div className="reservation-results-view">
      <section className="reservation-results" ref={resultsRef}
        aria-label="Reservation results" hidden={openReservationId !== null}>
        {children}
        <div className="reservation-toolbar">
          <button type="button" aria-disabled={!canOpen} onClick={openSelectedReservation}>
            Open reservation
          </button>
          <button type="button" aria-disabled={!canRefresh} onClick={refresh}>
            Refresh
          </button>
          <div className="reservation-filter">
            <label htmlFor={filterId}>{numberedLabel(focusFilter)} by guest name, room number, confirmation code, or membership number</label>
            <div className="reservation-filter-controls">
              <input
                id={filterId}
                ref={filterRef}
                type="text"
                value={quickFilter.text}
                onChange={event => onFilterChange(event.target.value)}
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
          <button type="button" onClick={() => listRef.current?.focus()}>{numberedLabel(focusGrid)}</button>
        </div>
        <div className="reservation-list">
          <ReservationTable
            businessDate={businessDate}
            tableRef={attachList}
            reservations={reservations}
            selectedReservationId={selectedReservationId ?? null}
            onSelectReservation={selectReservation}
            onOpenReservation={openReservation}
            loading={result === null}
          />
          {result === null && <p role="status">Loading reservations…</p>}
          {result?.ok === false && <p role="alert">Could not load reservations.</p>}
          {page && reservations.length === 0 && <p role="status">No matching reservations.</p>}
        </div>
        <nav className="reservation-pages" aria-label="Reservation pages">
          <button type="button" aria-disabled={!previous.enabled} onClick={() => changePage(-1)}>
            Previous
          </button>
          <span aria-live="polite">Page {currentPage}</span>
          <button type="button" aria-disabled={!next.enabled} onClick={() => changePage(1)}>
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
