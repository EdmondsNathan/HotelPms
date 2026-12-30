// @vitest-environment jsdom

import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, it, vi } from 'vitest'
import ReservationSearch from '../../../../src/features/reservations/search/reservation-search'
import { SearchPropertyReservations } from '../../../../src/api/properties/search-property-reservations'
import { ShortcutProvider } from '../../../../src/app/status-bar/shortcut-provider'
import { Ok } from '../../../../src/types/result'

vi.mock('../../../../src/api/properties/search-property-reservations')
const searchReservations = vi.mocked(SearchPropertyReservations)

function renderSearch() {
  return render(
    <ShortcutProvider>
      <ReservationSearch destination="reservations/search" propertyId="property-1" businessDate="2026-12-29" registerWorkspaceEntry={() => {}} />
    </ShortcutProvider>,
  )
}

beforeEach(() => {
  searchReservations.mockReset().mockResolvedValue(Ok({ page: 1, items: [], pageSize: 5, hasNextPage: false }))
})

it('keeps preset choices in the draft until Apply search', async () => {
  const user = userEvent.setup()
  renderSearch()

  await user.click(screen.getByRole('button', { name: 'Edit presets' }))
  await user.click(screen.getByRole('button', { name: '1. Arrivals' }))
  expect(searchReservations).not.toHaveBeenCalled()

  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenCalledWith('property-1', expect.objectContaining({
    StartDate: '2026-12-29', EndDate: '2026-12-29', DateFilter: 'DateIn', Statuses: ['Upcoming'], Page: 1, PageSize: 10,
  })))
})

it('requires complete inclusive ranges and applies date shortcuts to arrivals', async () => {
  const user = userEvent.setup()
  renderSearch()

  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  await user.click(screen.getByRole('button', { name: '2. Date presets' }))
  await user.click(screen.getByRole('button', { name: '4. Next 7 Days' }))
  expect(screen.getByLabelText<HTMLInputElement>(/Start date/i).value).toBe('2026-12-29')
  expect(screen.getByLabelText<HTMLInputElement>(/End date/i).value).toBe('2027-01-04')
  expect(searchReservations).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Save dates' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenCalledWith('property-1', expect.objectContaining({
    StartDate: '2026-12-29', EndDate: '2027-01-04', DateFilter: 'StayOverlap',
  })))
})

it('rejects a one-sided custom range without running a search', async () => {
  const user = userEvent.setup()
  renderSearch()
  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  fireEvent.change(screen.getByLabelText(/Start date/i), { target: { value: '2026-12-30' } })
  await user.click(screen.getByRole('button', { name: 'Save dates' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))

  expect(searchReservations).not.toHaveBeenCalled()
  expect(screen.getByRole('alert').textContent).toMatch(/Enter a start and end date/)
})

it('keeps the Upcoming view contract and preserves its status for a fixed date', async () => {
  const user = userEvent.setup()
  renderSearch()

  await user.click(screen.getByRole('button', { name: 'Edit presets' }))
  await user.click(screen.getByRole('button', { name: '5. Upcoming' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenLastCalledWith('property-1', expect.objectContaining({
    View: 'Upcoming', Page: 1,
  })))
  expect(searchReservations.mock.calls.at(-1)?.[1].Statuses).toBeUndefined()

  await user.click(screen.getByRole('button', { name: /Edit search/i }))
  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  await user.click(screen.getByRole('button', { name: '2. Date presets' }))
  await user.click(screen.getByRole('button', { name: '2. Tomorrow' }))
  await user.click(screen.getByRole('button', { name: 'Save dates' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenLastCalledWith('property-1', expect.objectContaining({
    StartDate: '2026-12-30', EndDate: '2026-12-30', DateFilter: 'DateIn', Statuses: ['Upcoming'], Page: 1, PageSize: 10,
  })))
  expect(searchReservations.mock.calls.at(-1)?.[1].View).toBeUndefined()
})

it('navigates a wrapped section grid and restores focus after cancelling an edit', async () => {
  const user = userEvent.setup()
  renderSearch()

  const overview = screen.getByRole('region', { name: 'Advanced reservation search' })
  const presets = within(overview).getByRole('region', { name: '1. Presets' })
  const dates = within(overview).getByRole('region', { name: '2. Dates' })
  const statuses = within(overview).getByRole('region', { name: '3. Statuses' })
  vi.spyOn(presets, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 280, 120))
  vi.spyOn(dates, 'getBoundingClientRect').mockReturnValue(new DOMRect(300, 0, 280, 120))
  vi.spyOn(statuses, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 140, 280, 120))

  overview.focus()
  await user.keyboard('hjkl')
  expect(document.activeElement).toBe(overview)
  await user.keyboard('{ArrowRight}')
  expect(document.activeElement).toBe(dates)
  await user.keyboard('{ArrowDown}{Enter}')
  expect(document.activeElement).toBe(screen.getByRole('region', { name: 'Edit statuses' }))

  await user.keyboard('1{Escape}')
  const restored = screen.getByRole('region', { name: '3. Statuses' })
  expect(document.activeElement).toBe(restored)
  expect(restored.textContent).toContain('All statuses')
})
