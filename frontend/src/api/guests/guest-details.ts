import { api } from '../client'
import { requestWithData } from '../request-with-data'
import type { components } from '../schema.generated'

export type GuestResponse = components['schemas']['GuestResponse']
export type UpdateGuestChanges = components['schemas']['UpdateGuestChanges']

export function getGuest(id: string) {
  return requestWithData(() => api.GET('/guests/{id}', { params: { path: { id } } }))
}

export function updateGuest(id: string, changes: UpdateGuestChanges) {
  return requestWithData(() => api.PATCH('/guests/{id}', { params: { path: { id } }, body: changes }))
}
