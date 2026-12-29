// @vitest-environment jsdom

import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, it, vi } from 'vitest'
import App from '../../../src/app'
import { getProperty } from '../../../src/api/properties/get-property'
import { ErrorKind } from '../../../src/api/api-error'
import { getGuest, updateGuest, type GuestResponse } from '../../../src/api/guests/guest-details'
import {
  SearchPropertyReservations,
  type PropertyReservationsQuery,
  type PropertyReservationsResponse,
} from '../../../src/api/properties/search-property-reservations'
import { getPropertyRoomOptions } from '../../../src/api/properties/get-property-room-options'
import { getReservation, type ReservationDetailsResponse } from '../../../src/api/reservations/get-reservation'
import { updateReservation } from '../../../src/api/reservations/update-reservation'
import PropertyReservationResults from '../../../src/features/properties/property-reservation-results'
import { useShortcutFocus } from '../../../src/features/status-bar/shortcut-context'
import { ShortcutProvider } from '../../../src/features/status-bar/shortcut-provider'
import StatusBar from '../../../src/features/status-bar/status-bar'
import { Err, Ok } from '../../../src/types/result'

vi.mock('../../../src/api/properties/get-property')
vi.mock('../../../src/api/guests/guest-details')
vi.mock('../../../src/api/properties/search-property-reservations')
vi.mock('../../../src/api/properties/get-property-room-options')
vi.mock('../../../src/api/reservations/get-reservation')
vi.mock('../../../src/api/reservations/update-reservation')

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
  vi.mocked(getReservation).mockReset()
  vi.mocked(getPropertyRoomOptions).mockReset()
  vi.mocked(updateReservation).mockReset()
  vi.mocked(getGuest).mockReset().mockResolvedValue(Ok(guestDetails))
  vi.mocked(updateGuest).mockReset()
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
  expect(shortcuts.getByText('Results')).toBeTruthy()

  await user.keyboard('{Enter}')

  expect(document.activeElement).toBe(grid)
  expect(shortcuts.getByText('Filter')).toBeTruthy()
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
  const rates = await screen.findByRole('button', { name: 'Edit nightly rates' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('2')).toBeTruthy()
  expect(shortcuts.getByText('3')).toBeTruthy()

  await user.click(rates)
  expect(screen.getByRole('status').textContent).toBe('Nightly rate editing is coming later.')
  await user.keyboard('3')
  expect(screen.getByRole('status').textContent).toBe('Nightly rate editing is coming later.')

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
  expect(shortcuts.getByText('Enter / →').parentElement?.textContent).toContain('Open submenu')
  await user.keyboard('{ArrowRight}')
  await user.keyboard('{ArrowDown}')
  const searchMenu = screen.getByRole('button', { name: /^2\.\s*Search$/i })
  expect(document.activeElement).toBe(searchMenu)
  await user.keyboard('l')
  const today = screen.getByRole('button', { name: /today/i })
  await user.keyboard('{ArrowRight}')
  expect(document.activeElement).toBe(today)
  expect(shortcuts.getByText('Enter').parentElement?.textContent).toContain('Open')
  expect(shortcuts.getByText('Esc / ←').parentElement?.textContent).toContain('Back to parent menu')
  await user.keyboard('{ArrowRight}l')
  expect(document.activeElement).toBe(today)
  expect(screen.queryByRole('grid')).toBeNull()
  await user.keyboard('h')
  expect(document.activeElement).toBe(searchMenu)
  await user.keyboard('{ArrowLeft}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  await user.keyboard('ljl{ArrowDown}{Enter}')
  const grid = screen.getByRole('grid')
  await within(grid).findByText('Grace Hopper')
  for (const row of within(grid).getAllByRole('row')) {
    Object.assign(row, { scrollIntoView: vi.fn() })
  }

  await user.keyboard('{ArrowDown}k{ArrowDown}{ArrowUp}j')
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
  await user.keyboard('{Escape}/hjkl{ArrowLeft}')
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
  await user.keyboard('{F2}/')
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

it('moves between reservation sections with arrows and aliases and edits the selected section', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, [reservation]))
  vi.mocked(getReservation).mockResolvedValue(Ok(reservationDetails))
  vi.mocked(getPropertyRoomOptions).mockResolvedValue({ roomTypes: [], rooms: [] })

  const details = await openArrivalsInApp(user)
  await within(details).findByRole('button', { name: 'Edit stay' })
  const guestHeading = within(details).getByRole('heading', { name: '2. Guest' })
  const ratesHeading = within(details).getByRole('heading', { name: '3. Nightly rates' })
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  const enterHint = () => shortcuts.getByText('Enter').parentElement?.textContent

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
  await user.keyboard('hh')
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
  expect(document.activeElement).toBe(guestHeading)
  expect(enterHint()).toContain('Edit guest')
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(await within(details).findByLabelText('First name'))
  expect(shortcuts.queryByText('Select section')).toBeNull()
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit guest' }))

  setCardPositions([[0, 0], [0, 196], [0, 392]])
  await user.keyboard('{ArrowRight}lj')
  expect(document.activeElement).toBe(ratesHeading)
  await user.keyboard('{ArrowDown}')
  expect(document.activeElement).toBe(ratesHeading)
  expect(enterHint()).toContain('Edit nightly rates')
  await user.keyboard('{Enter}')
  expect(within(details).getByRole('status').textContent).toBe('Nightly rate editing is coming later.')

  await user.keyboard('{F2}{F2}')
  expect(document.activeElement).toBe(ratesHeading)
  expect(enterHint()).toContain('Edit nightly rates')
  await user.keyboard('kkk')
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
  expect(shortcuts.getByText('Enter').parentElement?.textContent).toContain('Edit guest')
  await user.keyboard('{Enter}')
  expect(document.activeElement).toBe(await within(details).findByLabelText('First name'))
  await user.keyboard('{Escape}')
  expect(document.activeElement).toBe(within(details).getByRole('button', { name: 'Edit guest' }))

  await user.click(within(details).getByText(/Room rate subtotal/))
  expect(document.activeElement).toBe(within(details).getByRole('heading', { name: '3. Nightly rates' }))
  expect(shortcuts.getByText('Enter').parentElement?.textContent).toContain('Edit nightly rates')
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
  expect(searchReservations).toHaveBeenCalledWith(propertyId, expect.objectContaining({ View: 'Today' }))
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

  await user.keyboard('23{Control>}{Enter}{/Control}')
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
})

it('changes the date basis without changing the range and cancels edits with Escape', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()
  await user.keyboard('1292')

  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  const editor = within(screen.getByRole('region', { name: 'Edit dates' }))
  const basis = editor.getByRole<HTMLSelectElement>('combobox', { name: 'Search by' })
  expect(basis.value).toBe('StayOverlap')
  expect(editor.getByText('Includes reservations that overlap any date in the range.')).toBeTruthy()
  expect(shortcuts.getByText('Search by')).toBeTruthy()
  expect(shortcuts.getByText('Edit end date')).toBeTruthy()
  const showPicker = vi.fn()
  Object.defineProperty(basis, 'showPicker', { value: showPicker })
  await user.keyboard('b')
  expect(document.activeElement).toBe(basis)
  expect(showPicker).toHaveBeenCalledOnce()
  expect(shortcuts.getByText('Apply date preset')).toBeTruthy()
  await user.keyboard('4')
  expect(document.activeElement).toBe(editor.getByRole('button', { name: '4. Next 7 Days' }))
  expect(editor.getByLabelText<HTMLInputElement>('End').value).toBe('2026-12-18')

  const today = editor.getByRole('button', { name: '1. Today' })
  const yesterday = editor.getByRole('button', { name: '3. Yesterday' })
  vi.spyOn(today, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 90, 40))
  vi.spyOn(yesterday, 'getBoundingClientRect').mockReturnValue(new DOMRect(100, 0, 90, 40))
  await user.click(today)
  await user.keyboard('{ArrowRight}{Enter}')
  expect(document.activeElement).toBe(yesterday)
  expect(shortcuts.getByText('Edit start date')).toBeTruthy()
  await user.keyboard('b')
  expect(document.activeElement).toBe(basis)
  expect(shortcuts.getByText('Edit start date')).toBeTruthy()
  await user.keyboard('s')
  const start = editor.getByLabelText<HTMLInputElement>('Start')
  const end = editor.getByLabelText<HTMLInputElement>('End')
  expect(document.activeElement).toBe(start)
  expect(fireEvent.keyDown(start, { key: '2' })).toBe(true)
  await user.keyboard('e')
  expect(document.activeElement).toBe(end)
  await user.keyboard('b')
  expect(document.activeElement).toBe(basis)

  await user.selectOptions(basis, 'DateOut')
  await user.keyboard('s')
  expect(document.activeElement).toBe(start)
  expect(basis.value).toBe('DateOut')
  expect(start.value).toBe('2026-12-11')
  expect(end.value).toBe('2026-12-11')
  await user.keyboard('{Control>}{Enter}{/Control}')
  expect(screen.getByText(/Scheduled departure date · 2026-12-11/)).toBeTruthy()

  await user.keyboard('2')
  await user.keyboard('c')
  const reopened = within(screen.getByRole('region', { name: 'Edit dates' }))
  expect(reopened.getByLabelText<HTMLInputElement>('Start').value).toBe('')
  expect(reopened.getByLabelText<HTMLInputElement>('End').value).toBe('')
  await user.keyboard('{Escape}{Control>}{Enter}{/Control}')
  expect(searchReservations).toHaveBeenCalledExactlyOnceWith(propertyId, expect.objectContaining({
    StartDate: '2026-12-11',
    EndDate: '2026-12-11',
    DateFilter: 'DateOut',
  }))
})

it('moves between the builder and results without resetting the highlighted reservation', async () => {
  const user = userEvent.setup()
  const second = { ...reservation, id: 'reservation-2', guestName: 'Grace Hopper' }
  searchReservations.mockResolvedValue(reservationPage(1, [reservation, second]))
  vi.mocked(getReservation).mockResolvedValue(Ok({ ...reservationDetails, id: second.id }))
  await renderApp()
  await user.keyboard('129')
  expect(screen.queryByRole('heading', { name: '4. Results' })).toBeNull()

  await user.keyboard('16{Control>}{Enter}{/Control}')
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await user.click(await within(grid).findByText('Grace Hopper'))
  const shortcuts = within(screen.getByRole('contentinfo', { name: 'Keyboard shortcuts' }))
  expect(shortcuts.getByText('Back to search builder')).toBeTruthy()
  expect(shortcuts.getByText('Edit dates')).toBeTruthy()

  await user.keyboard('2')
  expect(screen.getByRole('region', { name: 'Edit dates' })).toBe(document.activeElement)
  await user.keyboard('{Escape}4')
  expect(document.activeElement).toBe(grid)
  expect(within(grid).getByRole('row', { selected: true }).textContent).toContain('Grace Hopper')

  await user.keyboard('{Enter}')
  const details = await screen.findByRole('region', { name: 'Reservation details' })
  await user.keyboard('4')
  expect(document.activeElement).toBe(details)
  await user.keyboard('{Escape}{Escape}')
  const dates = screen.getByRole('region', { name: '2. Dates' })
  expect(document.activeElement).toBe(dates)

  expect(screen.getByRole('heading', { name: '4. Results' })).toBeTruthy()
  await user.keyboard('4')
  expect(document.activeElement).toBe(grid)
  await user.keyboard('{Escape}{Escape}')
  expect(document.activeElement).toBe(screen.getByRole('button', { name: /reservations/i }))
  expect(searchReservations).toHaveBeenCalledTimes(1)
})

it('clears statuses in the editor and clears the full draft from the builder', async () => {
  const user = userEvent.setup()
  searchReservations.mockResolvedValue(reservationPage(1, []))
  await renderApp()
  await user.keyboard('12916{Control>}{Enter}{/Control}')
  const grid = screen.getByRole('grid', { name: 'Reservations' })
  await screen.findByText('No matching reservations.')
  expect(document.activeElement).toBe(grid)

  await user.keyboard('3c{Escape}')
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
  await user.keyboard('4')
  expect(document.activeElement).toBe(grid)
})
