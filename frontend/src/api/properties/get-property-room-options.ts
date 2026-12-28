import { api } from '../client'
import { requestWithData } from '../request-with-data'

export async function getPropertyRoomOptions(id: string) {
  const params = { path: { id } }
  const [roomTypes, rooms] = await Promise.all([
    requestWithData(() => api.GET('/properties/{id}/room-types', { params })),
    requestWithData(() => api.GET('/properties/{id}/rooms', { params })),
  ])

  if (!roomTypes.ok || !rooms.ok) return null
  return { roomTypes: roomTypes.value, rooms: rooms.value }
}
