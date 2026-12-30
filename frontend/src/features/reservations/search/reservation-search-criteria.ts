import type { PropertyReservationsQuery } from '../../../api/properties/search-property-reservations'

type DateFilter = NonNullable<PropertyReservationsQuery['DateFilter']>

export const dateBasisLabels = {
  StayOverlap: 'Stay dates',
  DateIn: 'Arrival date',
  DateOut: 'Scheduled departure date',
} satisfies Record<DateFilter, string>

export type SearchDates = {
  StartDate: string
  EndDate: string
  DateFilter: DateFilter
}

export type ReservationStatus = NonNullable<PropertyReservationsQuery['Statuses']>[number]

export const statusOptions: { label: string; value: ReservationStatus }[] = [
  { label: 'Upcoming', value: 'Upcoming' },
  { label: 'In house', value: 'InHouse' },
  { label: 'Checked out', value: 'CheckedOut' },
  { label: 'Cancelled', value: 'Cancelled' },
  { label: 'No show', value: 'NoShow' },
]
export type SearchDraft = SearchDates & {
  Statuses: ReservationStatus[]
  View?: PropertyReservationsQuery['View']
  OrderBy?: PropertyReservationsQuery['OrderBy']
  Descending?: PropertyReservationsQuery['Descending']
}

export function emptyDraft(): SearchDraft {
  return { StartDate: '', EndDate: '', DateFilter: 'StayOverlap', Statuses: [] }
}

export function draftFromQuery(query: PropertyReservationsQuery): SearchDraft {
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

export function toQuery(draft: SearchDraft): PropertyReservationsQuery {
  return {
    ...(!draft.View ? { StartDate: draft.StartDate, EndDate: draft.EndDate, DateFilter: draft.DateFilter } : {}),
    ...(draft.Statuses.length && draft.View !== 'Upcoming' ? { Statuses: draft.Statuses } : {}),
    ...(draft.View ? { View: draft.View } : {}),
    ...(draft.OrderBy ? { OrderBy: draft.OrderBy } : {}),
    ...(draft.Descending !== undefined ? { Descending: draft.Descending } : {}),
  }
}

export function hasValidRange({ StartDate, EndDate }: SearchDates) {
  return Boolean(StartDate && EndDate && StartDate <= EndDate)
}

export function sameCriteria(left: SearchDraft, right: SearchDraft) {
  return left.StartDate === right.StartDate && left.EndDate === right.EndDate
    && left.DateFilter === right.DateFilter && left.View === right.View
    && (left.OrderBy ?? 'DateIn') === (right.OrderBy ?? 'DateIn')
    && Boolean(left.Descending) === Boolean(right.Descending)
    && left.Statuses.length === right.Statuses.length
    && left.Statuses.every(status => right.Statuses.includes(status))
}
