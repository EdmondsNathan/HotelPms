// @vitest-environment jsdom

import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, it, vi } from 'vitest'
import { ErrorKind } from '../../../src/api/api-error'
import {
  SearchPropertyReservations,
  type PropertyReservationsQuery,
  type PropertyReservationsResponse,
} from '../../../src/api/properties/search-property-reservations'
import PropertyReservationResults from '../../../src/features/properties/property-reservation-results'
import { useShortcutFocus } from '../../../src/features/status-bar/shortcut-context'
import { ShortcutProvider } from '../../../src/features/status-bar/shortcut-provider'
import StatusBar from '../../../src/features/status-bar/status-bar'
import { Err, Ok } from '../../../src/types/result'

vi.mock('../../../src/api/properties/search-property-reservations')

const searchReservations = vi.mocked(SearchPropertyReservations)
const propertyId = 'test-property'
const query = { StartDate: '2026-12-10', EndDate: '2026-12-20' }
const reservation: PropertyReservationsResponse['items'][number] = {
  id: 'reservation-1',
  guestId: 'guest-1',
  guestName: 'Ada Lovelace',
  dateIn: '2026-12-12',
  dateOut: '2026-12-14',
  roomId: 'room-1',
  roomTypeId: 'room-type-1',
  roomNumber: '101',
  reservationStatus: 'Upcoming',
  rates: [],
}

function reservationPage(
  page: number,
  items: PropertyReservationsResponse['items'],
  hasNextPage = false,
) {
  return Ok({ page, items, pageSize: 1, hasNextPage })
}

function ResultsWithShortcuts() {
  const setShortcutFocus = useShortcutFocus()

  return (
    <div onFocusCapture={(event) => setShortcutFocus(event.target)}>
      <PropertyReservationResults
        propertyId={propertyId}
        query={query}
        registerWorkspaceEntry={() => {}}
      />
      <StatusBar />
    </div>
  )
}

function renderResults() {
  render(
    <ShortcutProvider>
      <ResultsWithShortcuts />
    </ShortcutProvider>,
  )
}

beforeEach(() => {
  searchReservations.mockReset()
})

it('returns to page one when filtering from a later page', async () => {
  const user = userEvent.setup()
  const secondReservation = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [secondReservation]))
    .mockResolvedValueOnce(reservationPage(1, [reservation]))

  renderResults()
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await within(grid).findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Next' }))

  const secondGuest = await within(grid).findByText('Grace Hopper')
  expect(screen.getByText('Page 2')).toBeTruthy()
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, {
    ...query, Page: 2, SearchText: '',
  } satisfies PropertyReservationsQuery)

  await user.click(secondGuest)
  await user.keyboard('/')
  await user.keyboard('Ada')

  await within(grid).findByText('Ada Lovelace')
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, {
    ...query, Page: 1, SearchText: 'Ada',
  } satisfies PropertyReservationsQuery)
  expect(screen.getByText('Page 1')).toBeTruthy()
  expect(within(grid).queryByText('Grace Hopper')).toBeNull()
})

it('updates focus and shortcut hints when opening and leaving the filter', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  renderResults()

  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await user.click(await within(grid).findByText('Ada Lovelace'))
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(document.activeElement).toBe(grid)
  expect(shortcuts.getByText('Filter')).toBeTruthy()

  await user.keyboard('/')

  expect(document.activeElement).toBe(screen.getByRole('textbox', { name: /filter by guest name/i }))
  expect(shortcuts.getByText('Enter / Esc')).toBeTruthy()

  await user.keyboard('{Escape}')

  expect(document.activeElement).toBe(grid)
  expect(shortcuts.getByText('Filter')).toBeTruthy()
  expect(shortcuts.queryByText('Enter / Esc')).toBeNull()
})

it('shows an empty state when no reservations match', async () => {
  searchReservations.mockResolvedValue(reservationPage(1, []))
  renderResults()

  const message = await screen.findByText('No matching reservations.')
  expect(message.getAttribute('role')).toBe('status')
})

it('shows an alert when the reservation request fails', async () => {
  searchReservations.mockResolvedValue(Err({ kind: ErrorKind.Http, status: 500 }))
  renderResults()

  expect((await screen.findByRole('alert')).textContent).toBe('Could not load reservations.')
})
