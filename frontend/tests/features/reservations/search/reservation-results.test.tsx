// @vitest-environment jsdom

import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import App from '../../../../src/app/app'
import { getProperty } from '../../../../src/api/properties/get-property'
import { ErrorKind } from '../../../../src/api/api-error'
import { getGuest, updateGuest, type GuestResponse } from '../../../../src/api/guests/guest-details'
import {
  SearchPropertyReservations,
  type PropertyReservationsQuery,
  type PropertyReservationsResponse,
  type SearchPropertyReservationsResult,
} from '../../../../src/api/properties/search-property-reservations'
import { getPropertyReservationByConfirmationCode } from '../../../../src/api/properties/get-property-reservation-by-confirmation-code'
import { getPropertyRoomOptions } from '../../../../src/api/properties/get-property-room-options'
import { getReservation, type ReservationDetailsResponse } from '../../../../src/api/reservations/get-reservation'
import { updateReservation } from '../../../../src/api/reservations/update-reservation'
import { useState } from 'react'
import ReservationResults from '../../../../src/features/reservations/search/reservation-results'
import { ShortcutProvider } from '../../../../src/app/status-bar/shortcut-provider'
import StatusBar from '../../../../src/app/status-bar/status-bar'
import { Err, Ok } from '../../../../src/types/result'

vi.mock('../../../../src/api/properties/get-property')
vi.mock('../../../../src/api/guests/guest-details')
vi.mock('../../../../src/api/properties/search-property-reservations')
vi.mock('../../../../src/api/properties/get-property-room-options')
vi.mock('../../../../src/api/properties/get-property-reservation-by-confirmation-code')
vi.mock('../../../../src/api/reservations/get-reservation')
vi.mock('../../../../src/api/reservations/update-reservation')

const searchReservations = vi.mocked(SearchPropertyReservations)
const propertyId = 'test-property'
const query = { StartDate: '2026-12-10', EndDate: '2026-12-20' }
const reservation: PropertyReservationsResponse['items'][number] = {
  id: 'reservation-1',
  confirmationCode: 'R04721863',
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

const reservationDetails: ReservationDetailsResponse = {
  ...reservation,
  guest: { name: reservation.guestName, email: 'ada@example.test', phone: null },
  reservationStatus: 'InHouse',
  roomTypeName: 'King',
  rates: [
    { date: '2026-12-13', money: { amount: 82, currency: 'USD' } },
    { date: '2026-12-12', money: { amount: 80, currency: 'USD' } },
  ],
}

const guestDetails: GuestResponse = {
  id: reservation.guestId,
  name: { firstName: 'Ada', lastName: 'Lovelace' },
  contactInfo: {
    phoneNumber: { value: '555-0100' },
    emailAddress: { value: 'ada@example.test' },
    address: null,
  },
  membershipId: null,
}

function reservationPage(
  page: number,
  items: PropertyReservationsResponse['items'],
  hasNextPage = false,
) {
  return Ok({ page, items, pageSize: 1, hasNextPage })
}

function ResultsWithShortcuts() {
  const [quickFilter, setQuickFilter] = useState({ text: '' })

  return (
    <div>
      <ReservationResults
        propertyId={propertyId}
        query={query}
        quickFilter={quickFilter}
        onFilterChange={text => setQuickFilter({ text })}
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
  vi.mocked(getPropertyReservationByConfirmationCode).mockReset()
  vi.mocked(getReservation).mockReset()
  vi.mocked(getPropertyRoomOptions).mockReset()
  vi.mocked(updateReservation).mockReset()
  vi.mocked(getGuest).mockReset().mockResolvedValue(Ok(guestDetails))
  vi.mocked(updateGuest).mockReset()
})

it('looks up a normalized confirmation directly and opens its GUID details', async () => {
  const user = userEvent.setup()
  const oldReservation = { ...reservation, dateIn: '2026-12-03', reservationStatus: 'Cancelled' } as const
  searchReservations.mockResolvedValue(reservationPage(1, []))
  vi.mocked(getPropertyReservationByConfirmationCode).mockResolvedValue(Ok(oldReservation))
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, ...oldReservation }))
  renderResults()
  await screen.findByText('No matching reservations.')

  fireEvent.change(screen.getByRole('textbox', { name: /filter by guest name/i }), {
    target: { value: ' r04721863 ' },
  })
  await screen.findByRole('cell', { name: 'R04721863' })

  expect(getPropertyReservationByConfirmationCode).toHaveBeenCalledWith(propertyId, 'R04721863')
  expect(searchReservations).toHaveBeenCalledTimes(1)
  await user.click(screen.getByRole('button', { name: /open reservation/i }))
  await waitFor(() => expect(getReservation).toHaveBeenCalledWith(reservation.id))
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
    ...query, PageSize: 10, Page: 2, SearchText: '',
  } satisfies PropertyReservationsQuery)

  await user.click(secondGuest)
  await user.keyboard('2')
  await user.keyboard('Ada')

  await within(grid).findByText('Ada Lovelace')
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, {
    ...query, PageSize: 10, Page: 1, SearchText: 'Ada',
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
  expect(shortcuts.getByText('Quick filter')).toBeTruthy()

  await user.keyboard('2')

  expect(document.activeElement).toBe(screen.getByRole('textbox', { name: /filter by guest name/i }))
  expect(shortcuts.getByText('Results')).toBeTruthy()

  await user.keyboard('{Enter}')

  expect(document.activeElement).toBe(grid)
  expect(shortcuts.getByText('Quick filter')).toBeTruthy()
  expect(shortcuts.queryByText('Results')).toBeNull()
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

it.each(['Enter', 'double-click'])('opens a reservation with %s and restores its results page and focus', async (action) => {
  const user = userEvent.setup()
  const secondReservation = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [secondReservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok({
    ...reservationDetails, id: secondReservation.id,
    guest: { ...reservationDetails.guest, name: secondReservation.guestName },
  }))

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Next' }))
  const row = await screen.findByText('Grace Hopper')
  if (action === 'Enter') {
    await user.click(row)
    expect(getReservation).not.toHaveBeenCalled()
    await user.keyboard('{Enter}')
  } else {
    await user.dblClick(row)
  }

  const details = screen.getByRole('region', { name: 'Reservation details' })
  await within(details).findByRole('heading', { name: 'Grace Hopper' })
  expect(getReservation).toHaveBeenCalledWith(secondReservation.id)
  expect(document.activeElement).toBe(details)
  expect(screen.queryByRole('grid')).toBeNull()
  expect(within(details).getByText('ada@example.test')).toBeTruthy()
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('Back to results')).toBeTruthy()

  const rateTable = within(details).getByRole('table', { name: 'Nightly rates' })
  expect(within(rateTable).queryByRole('button')).toBeNull()
  const rateRows = within(rateTable).getAllByRole('row')
  expect(rateRows.slice(1).map(row => within(row).getAllByRole('cell')[0]?.textContent))
    .toEqual(['2026-12-12', '2026-12-13'])

  await user.keyboard('{Escape}')
  const grid = screen.getByRole('grid')
  expect(document.activeElement).toBe(grid)
  expect(screen.getByText('Page 2')).toBeTruthy()
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')
  expect(shortcuts.getByText('Open reservation')).toBeTruthy()
  expect(searchReservations).toHaveBeenCalledTimes(2)
})

it('shares reservation shortcut actions with the editor buttons', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Open reservation' }))
  const rates = await screen.findByRole('heading', { name: '3. Nightly rates' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('2')).toBeTruthy()
  expect(shortcuts.queryByText('3')).toBeNull()

  await user.click(rates)
  expect(document.activeElement).toBe(rates)
  expect(fireEvent.keyDown(rates, { key: '3' })).toBe(false)
  expect(screen.queryByRole('button', { name: 'Edit nightly rates' })).toBeNull()

  await user.keyboard('1')
  expect(document.activeElement).toBe(screen.getByLabelText('Arrival'))
  expect(shortcuts.queryByText('2')).toBeNull()
  fireEvent.keyDown(screen.getByLabelText('Arrival'), { key: '2' })
  expect(getGuest).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Cancel' }))
  expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Edit stay' }))
})

it('keeps an In House room change after a conflict and reloads details and results on retry', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  const updated = {
    ...reservationDetails, roomTypeId: 'room-type-2', roomId: 'room-3', roomTypeName: 'Queen', roomNumber: '203',
  }
  vi.mocked(getReservation).mockResolvedValueOnce(Ok(reservationDetails)).mockResolvedValueOnce(Ok(updated))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({
    roomTypes: [
      { id: 'room-type-1', name: 'King', description: '', maxOccupancy: 2, propertyId },
      { id: 'room-type-2', name: 'Queen', description: '', maxOccupancy: 2, propertyId },
    ],
    rooms: [
      { id: 'room-1', roomTypeId: 'room-type-1', roomNumber: '101', housekeepingStatus: 'Clean', propertyId },
      { id: 'room-2', roomTypeId: 'room-type-2', roomNumber: '202', housekeepingStatus: 'Clean', propertyId },
      { id: 'room-3', roomTypeId: 'room-type-2', roomNumber: '203', housekeepingStatus: 'Clean', propertyId },
    ],
  })
  vi.mocked(updateReservation)
    .mockResolvedValueOnce(Err({
      kind: ErrorKind.Http, status: 409, problem: { code: 'room_unavailable' },
    }))
    .mockResolvedValueOnce(Ok(updated))

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Open reservation' }))
  await user.click(await screen.findByRole('button', { name: 'Edit stay' }))
  await screen.findByRole('option', { name: 'Queen' })
  await user.selectOptions(screen.getByRole('combobox', { name: 'Room type' }), 'room-type-2')

  const save = screen.getByRole<HTMLButtonElement>('button', { name: 'Save stay' })
  expect(save.disabled).toBe(true)
  const room = screen.getByRole<HTMLSelectElement>('combobox', { name: 'Room' })
  await user.selectOptions(room, 'room-2')
  await user.keyboard('{Control>}{Enter}{/Control}')

  expect((await screen.findByRole('alert')).textContent).toBe('The room is unavailable for the requested dates.')
  expect(room.value).toBe('room-2')
  expect(updateReservation).toHaveBeenNthCalledWith(1, reservation.id, {
    roomTypeId: 'room-type-2', roomId: 'room-2',
  })

  await user.selectOptions(room, 'room-3')
  await user.click(save)

  expect(await screen.findByText('203')).toBeTruthy()
  expect(updateReservation).toHaveBeenNthCalledWith(2, reservation.id, {
    roomTypeId: 'room-type-2', roomId: 'room-3',
  })
  expect(searchReservations).toHaveBeenCalledTimes(1)

  await user.click(screen.getByRole('button', { name: 'Back to results' }))
  await waitFor(() => expect(searchReservations).toHaveBeenCalledTimes(2))
  expect(document.activeElement).toBe(screen.getByRole('grid'))
})

it('prefills the guest form and saves a name edit without replacing contact details', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getGuest).mockResolvedValue(Ok(guestDetails))
  vi.mocked(updateGuest).mockResolvedValue(Ok(guestDetails))

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Open reservation' }))
  await screen.findByRole('button', { name: 'Edit guest' })
  await user.keyboard('2')

  const firstName = await screen.findByLabelText<HTMLInputElement>('First name')
  expect(document.activeElement).toBe(firstName)
  expect(firstName.value).toBe('Ada')
  expect(screen.getByLabelText<HTMLInputElement>('Phone').value).toBe('555-0100')
  const lastName = screen.getByLabelText('Last name')
  await user.clear(lastName)
  await user.type(lastName, 'Byron')
  await user.keyboard('{Control>}{Enter}{/Control}')
  expect(updateGuest).toHaveBeenCalledWith(reservation.guestId, {
    name: { firstName: 'Ada', lastName: 'Byron' },
  })
  const edit = await screen.findByRole('button', { name: 'Edit guest' })
  expect(document.activeElement).toBe(edit)
})

it('replaces the full contact block when clearing one contact field', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getGuest).mockResolvedValue(Ok(guestDetails))
  vi.mocked(updateGuest).mockResolvedValue(Err({
    kind: ErrorKind.Http,
    status: 400,
    problem: { code: 'validation_failed', errors: { 'contactInfo.emailAddress': ['Check the email.'] } },
  }))

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Open reservation' }))
  await user.click(await screen.findByRole('button', { name: 'Edit guest' }))
  await user.clear(await screen.findByLabelText('Phone'))
  await user.click(screen.getByRole('button', { name: 'Save guest' }))

  expect(updateGuest).toHaveBeenCalledWith(reservation.guestId, {
    contactInfo: { phoneNumber: null, emailAddress: 'ada@example.test', address: null },
  })
  expect((await screen.findByRole('alert')).textContent).toBe('Check the email.')
  expect(screen.getByLabelText('Email').getAttribute('aria-invalid')).toBe('true')
})

it('sends explicit null when unassigning an Upcoming reservation', async () => {
  const user = userEvent.setup()
  const upcoming = { ...reservationDetails, reservationStatus: 'Upcoming' as const }
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(upcoming))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({
    roomTypes: [{ id: 'room-type-1', name: 'King', description: '', maxOccupancy: 2, propertyId }],
    rooms: [{ id: 'room-1', roomTypeId: 'room-type-1', roomNumber: '101', housekeepingStatus: 'Clean', propertyId }],
  })
  vi.mocked(updateReservation).mockResolvedValue(Ok({ ...upcoming, roomId: null }))

  renderResults()
  await screen.findByText('Ada Lovelace')
  await user.click(screen.getByRole('button', { name: 'Open reservation' }))
  await user.click(await screen.findByRole('button', { name: 'Edit stay' }))
  await screen.findByRole('option', { name: 'Unassigned' })
  await user.selectOptions(screen.getByRole('combobox', { name: 'Room' }), '')
  await user.click(screen.getByRole('button', { name: 'Save stay' }))

  expect(updateReservation).toHaveBeenCalledWith(reservation.id, { roomId: null })
})

async function renderApp() {
  vi.mocked(getProperty).mockResolvedValue(Ok({
    id: propertyId,
    name: 'Test Hotel',
    businessDate: '2026-12-12',
    timeZoneId: 'America/Chicago',
  }))
  render(<ShortcutProvider><App /></ShortcutProvider>)
  await screen.findByRole('heading', { name: 'Test Hotel' })
}

async function openArrivalsInApp(user: ReturnType<typeof userEvent.setup>) {
  await renderApp()
  await user.click(screen.getByRole('button', { name: /reservations/i }))
  await user.click(screen.getByRole('button', { name: /^2\.\s*Search$/i }))
  await user.click(screen.getByRole('button', { name: /arrivals/i }))
  await user.dblClick(await screen.findByText('Ada Lovelace'))
  return screen.findByRole('region', { name: 'Reservation details' })
}

it('reloads Arrivals when selected again from the menu with a reservation open', async () => {
  const user = userEvent.setup()
  const nextReservation = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations
    .mockResolvedValueOnce(reservationPage(1, [reservation]))
    .mockResolvedValueOnce(reservationPage(1, [nextReservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))

  const details = await openArrivalsInApp(user)
  await within(details).findByRole('heading', { name: 'Ada Lovelace' })
  await user.click(screen.getByRole('button', { name: /reservations/i }))
  await user.click(screen.getByRole('button', { name: /^2\.\s*Search$/i }))
  await user.click(screen.getByRole('button', { name: /arrivals/i }))

  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await within(grid).findByText('Grace Hopper')
  expect(screen.queryByRole('region', { name: 'Reservation details' })).toBeNull()
  expect(searchReservations).toHaveBeenCalledTimes(2)
  expect(document.activeElement).toBe(grid)
})

it('only reloads Arrivals after staff confirm discarding a dirty stay edit', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })
  const confirm = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true)

  const details = await openArrivalsInApp(user)
  await user.click(await within(details).findByRole('button', { name: 'Edit stay' }))
  const departure = screen.getByLabelText<HTMLInputElement>('Departure')
  fireEvent.change(departure, { target: { value: '2026-12-15' } })

  await user.click(screen.getByRole('button', { name: /reservations/i }))
  await user.click(screen.getByRole('button', { name: /^2\.\s*Search$/i }))
  await user.click(screen.getByRole('button', { name: /arrivals/i }))
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(screen.getByLabelText<HTMLInputElement>('Departure').value).toBe('2026-12-15')
  expect(searchReservations).toHaveBeenCalledTimes(1)

  await user.click(screen.getByRole('button', { name: /arrivals/i }))
  await within(screen.getByRole('grid')).findByText('Ada Lovelace')
  expect(confirm).toHaveBeenCalledTimes(2)
  expect(searchReservations).toHaveBeenCalledTimes(2)
  expect(screen.queryByRole('region', { name: 'Reservation details' })).toBeNull()
})

it('uses Enter and Escape to change screens and limits arrows and aliases to movement', async () => {
  const user = userEvent.setup()
  const next = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations.mockResolvedValue(reservationPage(1, [reservation, next]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))

  await renderApp()
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('→').parentElement?.textContent).toContain('Open submenu')
  await user.keyboard('{ArrowRight}')
  await user.keyboard('{ArrowDown}')
  const searchMenu = screen.getByRole('button', { name: /^2\.\s*Search$/i })
  expect(document.activeElement).toBe(searchMenu)
  await user.keyboard('l')
  expect(document.activeElement).toBe(searchMenu)
  await user.keyboard('{ArrowRight}')
  const today = screen.getByRole('button', { name: /today/i })
  await user.keyboard('{ArrowRight}')
  expect(document.activeElement).toBe(today)
  expect(shortcuts.getByText('Esc / ←').parentElement?.textContent).toContain('Back to parent menu')
  await user.keyboard('{ArrowRight}l')
  expect(document.activeElement).toBe(today)
  expect(screen.queryByRole('grid')).toBeNull()
  await user.keyboard('h')
  expect(document.activeElement).toBe(today)
  await user.keyboard('{ArrowLeft}')
  expect(document.activeElement).toBe(searchMenu)
  await user.keyboard('{ArrowLeft}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  await user.keyboard('{ArrowRight}{ArrowDown}{ArrowRight}{ArrowDown}{Enter}')
  const grid = screen.getByRole('grid')
  await within(grid).findByText('Grace Hopper')
  for (const row of within(grid).getAllByRole('row')) {
    Object.assign(row, { scrollIntoView: vi.fn() })
  }

  await user.keyboard('{ArrowDown}khjl')
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')
  await user.keyboard('{ArrowLeft}h{ArrowRight}l')
  expect(document.activeElement).toBe(grid)
  expect(getReservation).not.toHaveBeenCalled()
  await user.keyboard('{Enter}')
  const details = screen.getByRole('region', { name: 'Reservation details' })
  expect(getReservation).toHaveBeenCalledWith(next.id)
  expect(shortcuts.getByText('Back to results')).toBeTruthy()

  await user.keyboard('{F2}{Enter}{ArrowDown}')
  const reopenedSubmenu = screen.getByRole('button', { name: /^2\.\s*Search$/i })
  expect(document.activeElement).toBe(reopenedSubmenu)
  expect(shortcuts.getByText('Resume workspace')).toBeTruthy()
  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(details)
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(grid)
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')
  expect(shortcuts.getByText('Enter')).toBeTruthy()
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(reopenedSubmenu)
  expect(searchReservations).toHaveBeenCalledTimes(1)
})

it('returns from the filter to the results before Escape switches to the menu', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))

  await openArrivalsInApp(user)
  await user.keyboard('{Escape}2hjkl{ArrowLeft}')
  const filter = screen.getByRole<HTMLInputElement>('textbox', { name: /filter by guest name/i })
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(document.activeElement).toBe(filter)
  expect(filter.selectionStart).toBe(3)
  expect(shortcuts.getByText('Esc').parentElement?.textContent).toContain('Back to results')

  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(grid)
  expect(filter.value).toBe('hjkl')
  expect(shortcuts.getByText('Esc').parentElement?.textContent).toContain('Main menu')

  await user.keyboard('{Escape}')
  expect(shortcuts.getByText('F2').parentElement?.textContent).toContain('Resume workspace')
  await user.keyboard('{F2}2')
  expect(document.activeElement).toBe(filter)
  expect(filter.value).toBe('hjkl')
})

it('does not open details with Enter when the results are empty', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))

  await renderApp()
  await user.keyboard('121')
  await screen.findByText('No matching reservations.')
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(screen.getByRole('grid'))
  expect(getReservation).not.toHaveBeenCalled()
  expect(within(screen.getByRole('contentinfo')).queryByText('Open reservation')).toBeNull()
})

it('resumes at the detail entry when a save finishes while the menu has focus', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })
  type SaveResult = Awaited<ReturnType<typeof updateReservation>>
  let finishSave!: (result: SaveResult) => void
  vi.mocked(updateReservation).mockReturnValue(new Promise(resolve => { finishSave = resolve }))

  const details = await openArrivalsInApp(user)
  await user.click(await within(details).findByRole('button', { name: 'Edit stay' }))
  const departure = screen.getByLabelText('Departure')
  fireEvent.change(departure, { target: { value: '2026-12-15' } })
  await user.keyboard('{Control>}{Enter}{/Control}')
  expect(updateReservation).toHaveBeenCalled()
  await user.keyboard('{F2}')
  const menuEntry = screen.getByRole('button', { name: /reservations/i })
  expect(document.activeElement).toBe(menuEntry)

  await act(async () => finishSave(Ok(reservationDetails)))
  expect(departure.isConnected).toBe(false)
  expect(document.activeElement).toBe(menuEntry)
  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(details)
})

it('moves between reservation sections with arrows and edits the selected section', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })

  const details = await openArrivalsInApp(user)
  await within(details).findByRole('button', { name: 'Edit stay' })
  const guestHeading = within(details).getByRole('heading', { name: '2. Guest' })
  const ratesHeading = within(details).getByRole('heading', { name: '3. Nightly rates' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  const enterHint = () => shortcuts.queryByText('Enter')?.parentElement?.textContent

  const stayHeading = within(details).getByRole('heading', { name: '1. Stay and room' })
  const bounds = [stayHeading, guestHeading, ratesHeading].map(heading => (
    vi.spyOn(heading.closest('section')!, 'getBoundingClientRect')
  ))
  function setCardPositions(positions: [number, number][]) {
    positions.forEach(([x, y], index) => bounds[index]!.mockReturnValue(new DOMRect(x, y, 288, 180)))
  }

  setCardPositions([[0, 0], [304, 0], [608, 0]])
  expect(enterHint()).toContain('Edit stay')
  await user.keyboard('{ArrowLeft}h')
  expect(document.activeElement).toBe(details)
  await user.keyboard('{ArrowRight}l{ArrowRight}{ArrowDown}')
  expect(document.activeElement).toBe(ratesHeading)
  expect(within(details).queryByRole('status')).toBeNull()
  await user.keyboard('hjkl')
  expect(document.activeElement).toBe(ratesHeading)
  await user.keyboard('{ArrowLeft}{ArrowLeft}')
  expect(document.activeElement).toBe(stayHeading)
  await user.keyboard('{Enter}')
  const arrival = within(details).getByLabelText('Arrival')
  expect(document.activeElement).toBe(arrival)
  await user.keyboard('{ArrowDown}')
  expect(document.activeElement).toBe(arrival)
  expect(shortcuts.queryByText('Select section')).toBeNull()
  await user.click(within(details).getByRole('button', { name: 'Cancel' }))
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit stay' }))

  setCardPositions([[0, 0], [304, 0], [0, 196]])
  await user.keyboard('{ArrowRight}{ArrowRight}')
  expect(document.activeElement).toBe(guestHeading)
  await user.keyboard('{ArrowDown}')
  expect(document.activeElement).toBe(ratesHeading)
  await user.keyboard('{ArrowUp}')
  expect(document.activeElement).toBe(stayHeading)
  await user.keyboard('l')
  expect(document.activeElement).toBe(stayHeading)
  await user.keyboard('{ArrowRight}')
  expect(document.activeElement).toBe(guestHeading)
  expect(enterHint()).toContain('Edit guest')
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(await within(details).findByLabelText('First name'))
  expect(shortcuts.queryByText('Select section')).toBeNull()
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit guest' }))

  setCardPositions([[0, 0], [0, 196], [0, 392]])
  await user.keyboard('{ArrowRight}lj')
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit guest' }))
  await user.keyboard('{ArrowDown}')
  expect(document.activeElement).toBe(ratesHeading)
  expect(enterHint()).toBeUndefined()
  await user.keyboard('{Enter}3')
  expect(document.activeElement).toBe(ratesHeading)

  await user.keyboard('{F2}{F2}')
  expect(document.activeElement).toBe(ratesHeading)
  expect(enterHint()).toBeUndefined()
  await user.keyboard('kkk{ArrowUp}{ArrowUp}')
  expect(document.activeElement).toBe(within(details).getByRole('heading', { name: '1. Stay and room' }))
  expect(enterHint()).toContain('Edit stay')
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(within(details).getByLabelText('Arrival'))
})

it('tracks the active reservation section when using Tab and clicking section content', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))

  const details = await openArrivalsInApp(user)
  const guest = await within(details).findByRole('button', { name: 'Edit guest' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))

  await user.tab()
  await user.tab()
  await user.tab()
  expect(document.activeElement).toBe(guest)
  expect(shortcuts.queryByText('Enter')).toBeNull()
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(await within(details).findByLabelText('First name'))
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit guest' }))

  await user.click(within(details).getByText(/Room rate subtotal/))
  expect(document.activeElement).toBe(within(details).getByRole('heading', { name: '3. Nightly rates' }))
  expect(shortcuts.queryByText('Enter')).toBeNull()
  await user.keyboard('2')
  expect(document.activeElement).toBe(await within(details).findByLabelText('First name'))
})

it('cancels a stay edit from a field with Escape and confirms a dirty draft', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })
  const confirm = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true)

  const details = await openArrivalsInApp(user)
  await user.click(await within(details).findByRole('button', { name: 'Edit stay' }))
  expect(document.activeElement).toBe(within(details).getByLabelText('Arrival'))
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('Esc').parentElement?.textContent).toContain('Cancel edit')
  await user.keyboard('{Control>}.{/Control}')
  expect(document.activeElement).toBe(within(details).getByLabelText('Arrival'))
  await user.keyboard('{Escape}')

  const editStay = within(details).getByRole('button', { name: 'Edit stay' })
  expect(document.activeElement).toBe(editStay)
  expect(confirm).not.toHaveBeenCalled()
  expect(shortcuts.getByText('Esc').parentElement?.textContent).toContain('Back to results')

  await user.click(editStay)
  const departure = within(details).getByLabelText<HTMLInputElement>('Departure')
  await user.click(departure)
  fireEvent.change(departure, { target: { value: '2026-12-15' } })
  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  expect(confirm).not.toHaveBeenCalled()
  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(departure)
  expect(departure.value).toBe('2026-12-15')

  await user.keyboard('{Escape}')
  expect(confirm).toHaveBeenCalledTimes(1)
  expect(document.activeElement).toBe(departure)
  expect(departure.value).toBe('2026-12-15')

  await user.keyboard('{Escape}')
  expect(confirm).toHaveBeenCalledTimes(2)
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit stay' }))
  expect(updateReservation).not.toHaveBeenCalled()
})

it('opens the Upcoming and No-Shows presets directly in the results workspace', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()

  await user.keyboard('127')
  await screen.findByRole('heading', { name: 'Upcoming' })
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ View: 'Upcoming' }))

  await user.keyboard('{F2}128')
  await screen.findByRole('heading', { name: 'No-Shows' })
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({
    Statuses: ['NoShow'], StartDate: '2026-12-06', EndDate: '2026-12-12', DateFilter: 'DateIn',
  }))
})

it('displays Due Out in both the Today list and the reservation details', async () => {
  const user = userEvent.setup()
  const dueOut = { ...reservation, reservationStatus: 'InHouse' as const, dateOut: '2026-12-12' }
  searchReservations.mockResolvedValue(reservationPage(1, [dueOut]))
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, dateOut: dueOut.dateOut }))
  await renderApp()

  await user.keyboard('121')
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await within(grid).findByText('Due Out')
  expect(searchReservations).toHaveBeenCalledWith(propertyId, expect.objectContaining({ DateFilter: 'StayOverlap', Statuses: ['Upcoming', 'InHouse'], PageSize: 10 }))
  await user.keyboard('{Enter}')
  await within(screen.getByRole('region', { name: 'Reservation details' })).findByText('Due Out')
})

it('opens Advanced Search without running a query and resumes it with F2', async () => {
  const user = userEvent.setup()
  await renderApp()
  await user.keyboard('129')

  const builder = screen.getByRole('region', { name: 'Advanced reservation search' })
  expect(document.activeElement).toBe(builder)
  expect(builder.classList.contains('workspace-section-navigation')).toBe(true)
  expect(within(builder).getByRole('region', { name: '1. Presets' }).hasAttribute('data-active')).toBe(true)
  expect(searchReservations).not.toHaveBeenCalled()

  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  await user.keyboard('{F2}')
  expect(document.activeElement).toBe(builder)
})

it('uses an Advanced Search preset as a draft and applies only the saved section changes', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()

  await user.keyboard('12916')
  expect(searchReservations).not.toHaveBeenCalled()

  await user.keyboard('223{Control>}{Enter}{/Control}')
  expect(searchReservations).not.toHaveBeenCalled()

  await user.keyboard('3')
  await user.keyboard('15{Escape}')
  await user.keyboard('{Control>}{Enter}{/Control}')

  await screen.findByText('No matching reservations.')
  expect(searchReservations).toHaveBeenCalledExactlyOnceWith(propertyId, expect.objectContaining({
    StartDate: '2026-12-11',
    EndDate: '2026-12-11',
    DateFilter: 'DateIn',
    Statuses: ['NoShow'],
    Page: 1,
  }))
})

it('opens the New reservation placeholder with the first Reservations shortcut', async () => {
  const user = userEvent.setup()
  await renderApp()
  await user.keyboard('1')

  expect(document.activeElement).toBe(screen.getByRole('button', { name: /^1\.\s*New$/i }))
  await user.keyboard('1')
  const workspace = screen.getByRole('main', { name: 'New' })
  expect(within(workspace).getByText('This screen is under development.')).toBeTruthy()
  expect(searchReservations).not.toHaveBeenCalled()
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
})

it('changes the date basis without changing the range and cancels edits with Escape', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()
  await user.keyboard('1292')

  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  const editor = within(screen.getByRole('region', { name: 'Edit dates' }))
  const basis = editor.getByRole<HTMLSelectElement>('combobox', { name: /Search by/i })
  const presetButton = editor.getByRole('button', { name: '2. Date presets' })
  expect(document.activeElement).toBe(presetButton)
  expect(basis.value).toBe('StayOverlap')
  expect(editor.getByText('Includes reservations that overlap any date in the range.')).toBeTruthy()
  expect(shortcuts.getByText('End date')).toBeTruthy()
  await user.keyboard('1')
  expect(document.activeElement).toBe(basis)
  expect(fireEvent.keyDown(basis, { key: '4' })).toBe(true)
  expect(shortcuts.queryByText('Date presets')).toBeNull()
  await user.tab()
  expect(document.activeElement).toBe(presetButton)
  await user.keyboard('24')
  expect(document.activeElement).toBe(editor.getByRole('button', { name: '2. Date presets' }))
  expect(editor.getByLabelText<HTMLInputElement>(/End date/i).value).toBe('2026-12-18')

  await user.keyboard('2')
  const today = editor.getByRole('button', { name: '1. Today' })
  const yesterday = editor.getByRole('button', { name: '3. Yesterday' })
  vi.spyOn(today, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 90, 40))
  vi.spyOn(yesterday, 'getBoundingClientRect').mockReturnValue(new DOMRect(100, 0, 90, 40))
  await user.keyboard('hjkl')
  expect(document.activeElement).toBe(today)
  await user.keyboard('{ArrowRight}')
  expect(document.activeElement).toBe(yesterday)
  await user.keyboard('{Enter}3')
  const start = editor.getByLabelText<HTMLInputElement>(/Start date/i)
  const end = editor.getByLabelText<HTMLInputElement>(/End date/i)
  expect(document.activeElement).toBe(start)
  expect(fireEvent.keyDown(start, { key: '2' })).toBe(true)
  await user.tab({ shift: true })
  await user.keyboard('4')
  expect(document.activeElement).toBe(end)

  await user.selectOptions(editor.getByRole('combobox', { name: /Search by/i }), 'DateOut')
  expect(start.value).toBe('2026-12-11')
  expect(end.value).toBe('2026-12-11')
  await user.keyboard('{Control>}{Enter}{/Control}')
  expect(screen.getByText(/Scheduled departure date · 2026-12-11/)).toBeTruthy()
  expect(searchReservations).not.toHaveBeenCalled()

  await user.keyboard('2c')
  expect(screen.getByLabelText<HTMLInputElement>(/Start date/i).value).toBe('')
  expect(screen.getByLabelText<HTMLInputElement>(/End date/i).value).toBe('')
  await user.keyboard('{Escape}{Control>}{Enter}{/Control}')
  expect(searchReservations).toHaveBeenCalledExactlyOnceWith(propertyId, expect.objectContaining({
    StartDate: '2026-12-11',
    EndDate: '2026-12-11',
    DateFilter: 'DateOut',
  }))
})

it('preserves an unsaved section and highlighted row while inspecting a reservation', async () => {
  const user = userEvent.setup()
  const second = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations.mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation, second]))
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, id: second.id }))
  await renderApp()
  await user.keyboard('12916{Control>}{Enter}{/Control}')
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await within(grid).findByText(reservation.guestName)
  await user.keyboard('n')
  await user.click(await within(grid).findByText('Grace Hopper'))
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('Edit search')).toBeTruthy()

  await user.keyboard('12')
  const dates = screen.getByRole('region', { name: 'Edit dates' })
  expect(document.activeElement).toBe(within(dates).getByRole('button', { name: '2. Date presets' }))
  expect(shortcuts.queryByText('Focus results')).toBeNull()
  await user.keyboard('22')
  await user.click(within(dates).getByRole('button', { name: 'Focus results' }))
  expect(document.activeElement).toBe(grid)
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')

  await user.keyboard('{Enter}')
  await screen.findByRole('region', { name: 'Reservation details' })
  expect(screen.queryByRole('region', { name: 'Edit dates' })).toBeNull()
  expect(screen.queryByRole('textbox', { name: /quick filter/i })).toBeNull()
  expect(screen.queryByRole('button', { name: /Edit search/i })).toBeNull()
  expect(screen.queryByRole('grid', { name: 'Reservations' })).toBeNull()

  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(grid)
  expect(screen.getByText('Page 2')).toBeTruthy()
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')
  await user.keyboard('1')
  expect(within(dates).getByLabelText<HTMLInputElement>(/Start date/i).value).toBe('2026-12-13')
  await user.click(screen.getByRole('button', { name: 'Focus results' }))
  expect(document.activeElement).toBe(grid)
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  expect(searchReservations).toHaveBeenCalledTimes(2)
})

it('clears statuses in the editor and clears the full draft from the builder', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()
  await user.keyboard('12916{Control>}{Enter}{/Control}')
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await screen.findByText('No matching reservations.')
  expect(document.activeElement).toBe(grid)

  await user.keyboard('13c{Escape}')
  let statuses = within(screen.getByRole('region', { name: '3. Statuses' }))
  expect(statuses.getByText('No show')).toBeTruthy()

  await user.keyboard('3')
  await user.click(screen.getByRole('button', { name: 'Clear statuses' }))
  await user.keyboard('{Control>}{Enter}{/Control}')
  statuses = within(screen.getByRole('region', { name: '3. Statuses' }))
  expect(statuses.getByText('All statuses')).toBeTruthy()
  const dates = within(screen.getByRole('region', { name: '2. Dates' }))
  expect(dates.getByText(/Arrival date · 2026-12-06/)).toBeTruthy()

  await user.keyboard('c')
  expect(dates.getByText('Stay dates · No date range')).toBeTruthy()
  expect(screen.getByText('Draft changes have not been applied.')).toBeTruthy()
  expect(searchReservations).toHaveBeenCalledTimes(1)
  await user.click(screen.getByRole('button', { name: 'Focus results' }))
  expect(document.activeElement).toBe(grid)
})

it('shares the guest discard decision between Escape and menu reselection', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  const confirm = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(false).mockReturnValueOnce(true)

  const details = await openArrivalsInApp(user)
  await user.click(await within(details).findByRole('button', { name: 'Edit guest' }))
  const firstName = await screen.findByLabelText<HTMLInputElement>('First name')
  await user.type(firstName, ' Jane')
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(firstName)
  expect(confirm).toHaveBeenLastCalledWith('Discard changes to this guest?')

  await user.keyboard('{F2}122')
  expect(firstName.value).toBe('Ada Jane')
  expect(searchReservations).toHaveBeenCalledTimes(1)
  await user.keyboard('2')
  expect(confirm).toHaveBeenCalledTimes(3)
  expect(confirm).toHaveBeenLastCalledWith('Discard changes to this guest?')
  expect(screen.queryByRole('region', { name: 'Reservation details' })).toBeNull()
  expect(searchReservations).toHaveBeenCalledTimes(2)
})

it.each([
  { shortcut: '121', statuses: ['Upcoming', 'InHouse'] },
  { shortcut: '124', statuses: ['InHouse'] },
])('opens $shortcut with editable business-date Stay dates', async ({ shortcut, statuses }) => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()
  await user.keyboard(shortcut)

  const expected = {
    DateFilter: 'StayOverlap', StartDate: '2026-12-12', EndDate: '2026-12-12',
    Statuses: statuses, Page: 1, PageSize: 10, SearchText: '',
  }
  expect(searchReservations).toHaveBeenCalledExactlyOnceWith(propertyId, expected)
  expect(screen.queryByRole('button', { name: 'Edit dates' })).toBeNull()
  await user.click(screen.getByRole('button', { name: /Edit search/i }))
  expect(screen.getByText('Stay dates · 2026-12-12 – 2026-12-12')).toBeTruthy()
  const statusSection = within(screen.getByRole('region', { name: '3. Statuses' }))
  expect(statusSection.getByText(statuses.length === 2 ? 'Upcoming, In house' : 'In house')).toBeTruthy()
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  expect(searchReservations).toHaveBeenCalledTimes(2)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expected)
})

it('consumes held pagination keys and updates available page hints', async () => {
  searchReservations.mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation]))
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
  renderResults()
  const grid = screen.getByRole('grid')
  fireEvent.click(await within(grid).findByText(reservation.guestName))
  const hints = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(hints.getByText('Next page')).toBeTruthy()
  expect(hints.queryByText('Previous page')).toBeNull()
  expect(fireEvent.keyDown(grid, { key: 'PageUp' })).toBe(false)
  expect(searchReservations).toHaveBeenCalledTimes(1)
  fireEvent.keyDown(grid, { key: 'n' })
  await screen.findByText('Page 2')
  await within(grid).findByText(reservation.guestName)
  expect(hints.getByText('Previous page')).toBeTruthy()
  expect(hints.queryByText('Next page')).toBeNull()
  fireEvent.keyDown(grid, { key: 'p', repeat: true })
  expect(searchReservations).toHaveBeenCalledTimes(2)
  fireEvent.click(screen.getByRole('button', { name: 'Previous' }))
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, { ...query, Page: 1, PageSize: 10, SearchText: '' })
})

it('refreshes the filtered page after saving and recovers across multiple empty pages', async () => {
  const user = userEvent.setup()
  const second = { ...reservation, id: 'reservation-2', guestName: 'Ada Byron' }
  searchReservations
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation], true))
    .mockResolvedValueOnce(reservationPage(3, [reservation, second]))
    .mockResolvedValueOnce(reservationPage(3, []))
    .mockResolvedValueOnce(reservationPage(2, []))
    .mockResolvedValueOnce(reservationPage(1, [reservation, second]))
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, id: second.id }))
  vi.mocked(updateGuest).mockResolvedValue(Ok(guestDetails))
  await renderApp()
  await user.keyboard('1222Ada{Enter}')
  const grid = screen.getByRole('grid')
  await within(grid).findByText(reservation.guestName)
  await user.keyboard('n')
  await within(grid).findByText(reservation.guestName)
  await user.keyboard('n')
  await user.dblClick(await within(grid).findByText(second.guestName))
  const details = await screen.findByRole('region', { name: 'Reservation details' })
  await user.click(await within(details).findByRole('button', { name: 'Edit guest' }))
  await user.type(await screen.findByLabelText('First name'), ' Jane')
  await user.click(screen.getByRole('button', { name: 'Save guest' }))
  await user.click(await within(details).findByRole('button', { name: 'Back to results' }))

  await within(grid).findByText(second.guestName)
  expect(document.activeElement).toBe(grid)
  expect(screen.getByText('Page 1')).toBeTruthy()
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain(second.guestName)
  expect(searchReservations.mock.calls.slice(-3).map(([, request]) => [request.Page, request.SearchText]))
    .toEqual([[3, 'Ada'], [2, 'Ada'], [1, 'Ada']])
})

function holdSearchResponse() {
  let resolve!: (result: SearchPropertyReservationsResult) => void
  const response = new Promise<SearchPropertyReservationsResult>(finish => { resolve = finish })
  searchReservations.mockReturnValueOnce(response)
  return resolve
}

async function openAppliedSearch() {
  await renderApp()
  await userEvent.setup().keyboard('12911{Control>}{Enter}{/Control}')
  return {
    grid: screen.getByRole('grid'),
    filter: screen.getByRole('textbox', { name: /quick filter/i }),
  }
}

afterEach(() => vi.useRealTimers())

it('ignores the initial response while a quick filter is still debouncing', async () => {
  const resolveInitial = holdSearchResponse()
  searchReservations.mockResolvedValueOnce(reservationPage(1, []))
  const { grid, filter } = await openAppliedSearch()
  vi.useFakeTimers()

  fireEvent.change(filter, { target: { value: 'Ada' } })
  await act(async () => resolveInitial(reservationPage(1, [reservation])))
  expect(within(grid).queryByText(reservation.guestName)).toBeNull()
  expect(grid.getAttribute('aria-activedescendant')).toBeNull()
  expect(grid.getAttribute('aria-busy')).toBe('true')
  fireEvent.keyDown(grid, { key: 'Enter' })
  expect(getReservation).not.toHaveBeenCalled()
  expect(searchReservations).toHaveBeenCalledTimes(1)

  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ Page: 1, SearchText: 'Ada' }))
  expect(screen.getByText('No matching reservations.')).toBeTruthy()
})

it('opens the filtered reservation when the initial response arrives last', async () => {
  const resolveInitial = holdSearchResponse()
  const resolveFiltered = holdSearchResponse()
  const filtered = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, id: filtered.id }))
  const { grid, filter } = await openAppliedSearch()
  vi.useFakeTimers()

  fireEvent.change(filter, { target: { value: 'Grace' } })
  await act(async () => vi.advanceTimersByTimeAsync(250))
  await act(async () => resolveFiltered(reservationPage(1, [filtered])))
  await act(async () => resolveInitial(reservationPage(1, [reservation])))
  expect(within(grid).queryByText(reservation.guestName)).toBeNull()
  fireEvent.click(within(grid).getByText(filtered.guestName))
  await act(async () => fireEvent.keyDown(grid, { key: 'Enter' }))
  expect(getReservation).toHaveBeenCalledExactlyOnceWith(filtered.id)
})

it('invalidates A when the filter changes to AB and back to A during debounce', async () => {
  searchReservations.mockResolvedValueOnce(reservationPage(1, []))
  const resolveOriginalA = holdSearchResponse()
  searchReservations.mockResolvedValueOnce(reservationPage(1, []))
  const { grid, filter } = await openAppliedSearch()
  vi.useFakeTimers()

  fireEvent.change(filter, { target: { value: 'A' } })
  await act(async () => vi.advanceTimersByTimeAsync(250))
  fireEvent.change(filter, { target: { value: 'AB' } })
  fireEvent.change(filter, { target: { value: 'A' } })
  await act(async () => resolveOriginalA(reservationPage(1, [reservation])))
  expect(within(grid).queryByText(reservation.guestName)).toBeNull()
  expect(searchReservations).toHaveBeenCalledTimes(2)

  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations.mock.calls.slice(1).map(([, request]) => [request.Page, request.SearchText]))
    .toEqual([[1, 'A'], [1, 'A']])
})

it('flushes the filter on Enter, debounces Escape, and searches page one when cleared', async () => {
  searchReservations.mockResolvedValue(reservationPage(1, []))
  const { grid, filter } = await openAppliedSearch()
  vi.useFakeTimers()
  filter.focus()
  fireEvent.change(filter, { target: { value: '101' } })
  await act(async () => fireEvent.keyDown(filter, { key: 'Enter' }))
  expect(document.activeElement).toBe(grid)
  expect(searchReservations).toHaveBeenCalledTimes(2)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ Page: 1, SearchText: '101' }))
  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations).toHaveBeenCalledTimes(2)

  fireEvent.keyDown(grid, { key: '2' })
  fireEvent.change(filter, { target: { value: '101 ' } })
  fireEvent.keyDown(filter, { key: 'Escape' })
  expect(document.activeElement).toBe(grid)
  expect((filter as HTMLInputElement).value).toBe('101 ')
  expect(searchReservations).toHaveBeenCalledTimes(2)
  await act(async () => vi.advanceTimersByTimeAsync(249))
  expect(searchReservations).toHaveBeenCalledTimes(2)
  await act(async () => vi.advanceTimersByTimeAsync(1))
  expect(searchReservations).toHaveBeenCalledTimes(3)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ Page: 1, SearchText: '101' }))

  fireEvent.click(screen.getByRole('button', { name: 'Clear filter' }))
  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations).toHaveBeenCalledTimes(4)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ Page: 1, SearchText: '' }))
})

it('applies on page one with the current trimmed filter and cancels the old debounce', async () => {
  searchReservations.mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation]))
    .mockResolvedValueOnce(reservationPage(1, []))
  const { grid, filter } = await openAppliedSearch()
  fireEvent.click(screen.getByRole('button', { name: 'Next' }))
  await within(grid).findByText(reservation.guestName)
  await screen.findByText('Page 2')
  vi.useFakeTimers()
  fireEvent.change(filter, { target: { value: ' Ada ' } })
  fireEvent.click(screen.getByRole('button', { name: /Edit search/i }))
  await act(async () => fireEvent.click(screen.getByRole('button', { name: 'Apply search' })))

  expect(searchReservations).toHaveBeenCalledTimes(3)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, {
    ...searchReservations.mock.calls[0]?.[1], Page: 1, PageSize: 10, SearchText: 'Ada',
  })
  expect(screen.getByRole<HTMLInputElement>('textbox', { name: /quick filter/i }).value).toBe(' Ada ')
  expect(document.activeElement).toBe(screen.getByRole('grid'))
  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations).toHaveBeenCalledTimes(3)
})

it('clears and cancels draft edits without changing the applied page, filter, or selection', async () => {
  const user = userEvent.setup()
  const second = { ...reservation, id: 'reservation-2', guestName: 'Ada Byron' }
  searchReservations.mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation, second]))
  await renderApp()
  await user.keyboard('12911{Control>}{Enter}{/Control}2Ada{Enter}')
  const grid = screen.getByRole('grid')
  const filter = screen.getByRole<HTMLInputElement>('textbox', { name: /quick filter/i })
  await within(grid).findByText(reservation.guestName)
  await user.keyboard('n')
  await user.click(await within(grid).findByText(second.guestName))
  await user.keyboard('1')
  await user.click(screen.getByRole('button', { name: 'Clear query' }))
  expect(screen.getByText('Stay dates · No date range')).toBeTruthy()
  expect(screen.getByText('Draft changes have not been applied.')).toBeTruthy()
  expect(screen.getByText(/Applied search/).parentElement?.textContent).toContain('Arrival date · 2026-12-12')
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  expect(screen.getByRole('alert')).toBeTruthy()
  await user.keyboard('c')
  expect(screen.queryByRole('alert')).toBeNull()
  await user.keyboard('{Escape}')
  const editSearch = screen.getByRole('button', { name: /Edit search/i })
  expect(document.activeElement).toBe(grid)
  expect(screen.getByText('Page 2')).toBeTruthy()
  expect(filter.value).toBe('Ada')
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain(second.guestName)
  expect(searchReservations).toHaveBeenCalledTimes(3)

  await user.click(editSearch)
  expect(screen.getByText('Arrival date · 2026-12-12 – 2026-12-12')).toBeTruthy()
})

it('preserves an unapplied draft on Escape and F2 and starts empty on menu reselection', async () => {
  const user = userEvent.setup()
  await renderApp()
  await user.keyboard('12911{Escape}{F2}')
  expect(screen.getByText('Arrival date · 2026-12-12 – 2026-12-12')).toBeTruthy()
  await user.keyboard('{Escape}129')
  expect(screen.getByText('Stay dates · No date range')).toBeTruthy()
  expect(searchReservations).not.toHaveBeenCalled()
})

it('stops obsolete empty-page recovery when the quick filter changes', async () => {
  searchReservations.mockResolvedValueOnce(reservationPage(1, [reservation], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation]))
  const resolveRefresh = holdSearchResponse()
  searchReservations.mockResolvedValueOnce(reservationPage(1, []))
  const { grid, filter } = await openAppliedSearch()
  fireEvent.keyDown(grid, { key: 'n' })
  await within(grid).findByText(reservation.guestName)
  await screen.findByText('Page 2')
  fireEvent.keyDown(grid, { key: 'r' })
  expect(searchReservations).toHaveBeenCalledTimes(3)

  vi.useFakeTimers()
  fireEvent.change(filter, { target: { value: 'Grace' } })
  await act(async () => resolveRefresh(reservationPage(2, [])))
  expect(searchReservations).toHaveBeenCalledTimes(3)
  expect(grid.getAttribute('aria-busy')).toBe('true')
  await act(async () => vi.advanceTimersByTimeAsync(250))
  expect(searchReservations).toHaveBeenCalledTimes(4)
  expect(searchReservations).toHaveBeenLastCalledWith(propertyId, expect.objectContaining({ Page: 1, SearchText: 'Grace' }))
})

it('keeps grid shortcuts off action buttons while preserving native activation', async () => {
  const user = userEvent.setup()
  const second = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations
    .mockResolvedValueOnce(reservationPage(1, [reservation, second], true))
    .mockResolvedValueOnce(reservationPage(2, [reservation]))
    .mockResolvedValue(reservationPage(1, [reservation, second], true))
  const { grid, filter } = await openAppliedSearch()
  await within(grid).findByText(second.guestName)
  const hints = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))

  for (const name of ['Edit search', 'Open reservation', 'Refresh', 'Previous', 'Next']) {
    const button = screen.getByRole('button', { name: new RegExp(name, 'i') })
    act(() => button.focus())
    expect(hints.getByText('Edit search')).toBeTruthy()
    expect(hints.queryByText('Next page')).toBeNull()
    expect(hints.queryByText('Open reservation')).toBeNull()
    await user.keyboard('2')
    expect(document.activeElement).toBe(filter)
    await user.keyboard('{Escape}')
    expect(document.activeElement).toBe(grid)
  }

  const next = screen.getByRole('button', { name: 'Next' })
  act(() => next.focus())
  await user.keyboard('{Enter}')
  await within(grid).findByText(reservation.guestName)
  expect(screen.getByText('Page 2')).toBeTruthy()
  expect(getReservation).not.toHaveBeenCalled()
  expect(document.activeElement).toBe(next)
  expect(hints.queryByText('Previous page')).toBeNull()
  await user.keyboard('p')
  expect(screen.getByText('Page 2')).toBeTruthy()
  await user.keyboard('3p')
  await within(grid).findByText(second.guestName)
  expect(screen.getByText('Page 1')).toBeTruthy()

  act(() => screen.getByRole('button', { name: 'Refresh' }).focus())
  await user.keyboard(' ')
  expect(searchReservations).toHaveBeenCalledTimes(4)
  await within(grid).findByText(second.guestName)
  await user.keyboard('3{End}')
  expect(document.activeElement).toBe(grid)
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain(second.guestName)
})

it('keeps held digits and Enter from activating the next focus scope', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  const { grid, filter } = await openAppliedSearch()

  await user.keyboard('{1>3/}')
  expect(document.activeElement).toBe(screen.getByRole('region', { name: 'Advanced reservation search' }))
  expect(screen.queryByRole('region', { name: 'Edit presets' })).toBeNull()
  await user.keyboard('11')
  expect(screen.getByText('Arrival date · 2026-12-12 – 2026-12-12')).toBeTruthy()
  await user.keyboard('{Escape}{2>3/}')
  expect(document.activeElement).toBe(filter)
  expect((filter as HTMLInputElement).value).toBe('')
  await user.keyboard('{Enter>3/}')
  expect(document.activeElement).toBe(grid)
  expect(getReservation).not.toHaveBeenCalled()
  await user.keyboard('{Enter}')
  expect(getReservation).toHaveBeenCalledOnce()
})

it.each(['4', 'Escape'])('keeps the date preset chooser active after its focused option disappears (%s)', async key => {
  const user = userEvent.setup()
  await renderApp()
  await user.keyboard('12922')
  const chooser = screen.getByRole('region', { name: 'Choose date preset' })
  const today = within(chooser).getByRole('button', { name: '1. Today' })
  expect(document.activeElement).toBe(today)
  // Simulate losing a control before React commits the resulting chooser update.
  today.remove()
  fireEvent.keyDown(document.body, { key })
  chooser.querySelector('.advanced-search-controls')?.prepend(today)
  await waitFor(() => expect(screen.queryByRole('region', { name: 'Choose date preset' })).toBeNull())
  expect(document.activeElement).toBe(screen.getByRole('button', { name: '2. Date presets' }))
  expect(screen.getByLabelText<HTMLInputElement>(/End date/i).value).toBe(key === '4' ? '2026-12-18' : '')
  expect(searchReservations).not.toHaveBeenCalled()
})

it.each(['Stay', 'Guest'])('claims Escape and Ctrl+Enter while a %s save is pending', async editor => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })
  const confirm = vi.spyOn(window, 'confirm')
  let finishSave: () => void
  if (editor === 'Stay') {
    vi.mocked(updateReservation).mockReturnValue(new Promise(resolve => {
      finishSave = () => resolve(Ok(reservationDetails))
    }))
  } else {
    vi.mocked(updateGuest).mockReturnValue(new Promise(resolve => {
      finishSave = () => resolve(Ok(guestDetails))
    }))
  }
  const details = await openArrivalsInApp(user)
  await user.keyboard(editor === 'Stay' ? '1' : '2')
  if (editor === 'Stay') {
    fireEvent.change(within(details).getByLabelText('Departure'), { target: { value: '2026-12-15' } })
  } else {
    await user.type(await within(details).findByLabelText('First name'), ' Jane')
  }
  const save = editor === 'Stay' ? updateReservation : updateGuest
  await user.keyboard('{Control>}{Enter}{/Control}')
  expect(save).toHaveBeenCalledOnce()
  expect(fireEvent.keyDown(document.activeElement!, { key: 'Escape' })).toBe(false)
  expect(fireEvent.keyDown(document.activeElement!, { key: 'Enter', ctrlKey: true })).toBe(false)
  await user.keyboard('{F2}{F2}{Escape}{Control>}{Enter}{/Control}')
  expect(confirm).not.toHaveBeenCalled()
  expect(save).toHaveBeenCalledOnce()
  expect(within(details).getByRole('button', { name: 'Saving…' })).toBeTruthy()
  await act(async () => finishSave())
  expect(await within(details).findByRole('button', { name: `Edit ${editor.toLowerCase()}` })).toBeTruthy()
})
