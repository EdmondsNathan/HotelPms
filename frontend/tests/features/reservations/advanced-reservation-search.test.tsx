// @vitest-environment jsdom

import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, it, vi } from 'vitest'
import AdvancedReservationSearch from '../../../src/features/reservations/advanced-reservation-search'
import { SearchPropertyReservations } from '../../../src/api/properties/search-property-reservations'
import { ShortcutProvider } from '../../../src/features/status-bar/shortcut-provider'
import { Ok } from '../../../src/types/result'

vi.mock('../../../src/api/properties/search-property-reservations')
const searchReservations = vi.mocked(SearchPropertyReservations)

function renderSearch() {
  return render(
    <ShortcutProvider>
      <AdvancedReservationSearch propertyId="property-1" businessDate="2026-12-29" registerWorkspaceEntry={() => {}} />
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
    ArrivalFrom: '2026-12-29', ArrivalThrough: '2026-12-29', Statuses: ['Upcoming'], Page: 1,
  })))
})

it('requires complete inclusive ranges and applies date shortcuts to arrivals', async () => {
  const user = userEvent.setup()
  renderSearch()

  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  await user.click(within(screen.getByRole('group', { name: 'Arrival range' })).getByRole('button', { name: 'Next 7' }))
  const arrivalRange = screen.getByRole('group', { name: 'Arrival range' })
  expect(within(arrivalRange).getAllByLabelText(/From|Through/)).toHaveLength(2)
  expect(searchReservations).not.toHaveBeenCalled()
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenCalledWith('property-1', expect.objectContaining({
    ArrivalFrom: '2026-12-29', ArrivalThrough: '2027-01-04',
  })))
})

it('rejects a one-sided custom range without running a search', async () => {
  const user = userEvent.setup()
  renderSearch()
  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  const arrivalRange = screen.getByRole('group', { name: 'Arrival range' })
  fireEvent.change(within(arrivalRange).getByLabelText('From'), { target: { value: '2026-12-30' } })
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))

  expect(searchReservations).not.toHaveBeenCalled()
  expect(screen.getByRole('alert').textContent).toMatch(/Complete at least one date range/)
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

  await user.click(screen.getByRole('button', { name: 'Edit dates' }))
  await user.click(within(screen.getByRole('group', { name: 'Arrival range' })).getByRole('button', { name: 'Tomorrow' }))
  await user.click(screen.getByRole('button', { name: 'Save changes' }))
  await user.click(screen.getByRole('button', { name: 'Apply search' }))
  await waitFor(() => expect(searchReservations).toHaveBeenLastCalledWith('property-1', expect.objectContaining({
    ArrivalFrom: '2026-12-30', ArrivalThrough: '2026-12-30', Statuses: ['Upcoming'], Page: 1,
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
  await user.keyboard('l')
  expect(document.activeElement).toBe(dates)
  await user.keyboard('{ArrowDown}{Enter}')
  expect(document.activeElement).toBe(screen.getByRole('region', { name: 'Edit statuses' }))

  await user.keyboard('1{Escape}')
  const restored = screen.getByRole('region', { name: '3. Statuses' })
  expect(document.activeElement).toBe(restored)
  expect(restored.textContent).toContain('All statuses')
})
