import { useContext, useEffect, useLayoutEffect, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getPropertyRoomOptions } from '../../api/properties/get-property-room-options'
import type { ReservationDetailsResponse } from '../../api/reservations/get-reservation'
import {
  updateReservation, type UpdateReservationChanges, type UpdateReservationError,
} from '../../api/reservations/update-reservation'
import { emptyShortcuts, useShortcuts } from '../status-bar/shortcut-context'

import { WorkspaceLeaveGuard } from '../workspace/workspace-leave-guard'

const cancelShortcuts = [{ keys: 'Ctrl+.', label: 'Cancel edit' }]
const editorShortcuts = [
  { keys: 'Ctrl+Enter', label: 'Save stay' },
  ...cancelShortcuts,
]

type ReservationStayEditorProps = {
  propertyId: string
  reservation: ReservationDetailsResponse
  onCancel: () => void
  onSaved: () => void
}

export default function ReservationStayEditor({
  propertyId, reservation, onCancel, onSaved,
}: ReservationStayEditorProps) {
  const [dateIn, setDateIn] = useState(reservation.dateIn)
  const [dateOut, setDateOut] = useState(reservation.dateOut)
  const [roomTypeId, setRoomTypeId] = useState(reservation.roomTypeId)
  const [roomId, setRoomId] = useState(reservation.roomId ?? '')
  const [options, setOptions] = useState<Awaited<ReturnType<typeof getPropertyRoomOptions>>>()
  const [optionsVersion, setOptionsVersion] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const savingRef = useRef(false)
  const formRef = useRef<HTMLFormElement>(null)
  const arrivalRef = useRef<HTMLInputElement>(null)
  const saveRef = useRef<HTMLButtonElement>(null)
  const registerLeaveGuard = useContext(WorkspaceLeaveGuard)
  const errorRef = useRef<HTMLParagraphElement>(null)

  useLayoutEffect(() => {
    arrivalRef.current?.focus()
  }, [])

  useEffect(() => {
    let ignore = false
    void getPropertyRoomOptions(propertyId).then(result => {
      if (!ignore) setOptions(result)
    })
    return () => { ignore = true }
  }, [propertyId, optionsVersion])

  const status = reservation.reservationStatus
  const typeChanged = roomTypeId !== reservation.roomTypeId
  const showRoom = (status !== 'Cancelled' && status !== 'NoShow') || Boolean(reservation.roomId)
  const needsRoom = status === 'InHouse' || status === 'CheckedOut'
    || (status !== 'Upcoming' && Boolean(reservation.roomId))
  const rooms = options?.rooms.filter(room => room.roomTypeId === roomTypeId) ?? []
  const dirty = dateIn !== reservation.dateIn || dateOut !== reservation.dateOut
    || typeChanged || roomId !== (reservation.roomId ?? '')
  const roomMissing = needsRoom && !roomId
  const canSave = dirty && !roomMissing && Boolean(dateIn && dateOut && dateOut >= dateIn)
  useShortcuts(formRef, saving ? emptyShortcuts : canSave ? editorShortcuts : cancelShortcuts)

  useLayoutEffect(() => {
    return registerLeaveGuard?.(() => !savingRef.current && (!dirty || window.confirm('Discard changes to this stay?')))
  }, [dirty, registerLeaveGuard])

  useEffect(() => {
    if (!dirty && !saving) return
    function warnBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault()
      event.returnValue = ''
    }
    window.addEventListener('beforeunload', warnBeforeUnload)
    return () => window.removeEventListener('beforeunload', warnBeforeUnload)
  }, [dirty, saving])

  useLayoutEffect(() => {
    if (error && document.activeElement === document.body) errorRef.current?.focus()
  }, [error])

  function cancel() {
    if (savingRef.current) return
    if (!dirty || window.confirm('Discard changes to this stay?')) onCancel()
  }

  function handleKeyDown(event: KeyboardEvent<HTMLFormElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing) return
    if (!event.ctrlKey || event.altKey || event.metaKey || event.shiftKey) return

    if (event.key === '.') {
      event.preventDefault()
      if (!event.repeat) cancel()
    } else if (event.key === 'Enter') {
      event.preventDefault()
      if (!event.repeat && !saveRef.current?.disabled) event.currentTarget.requestSubmit()
    }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (savingRef.current || !canSave) return

    const changes: UpdateReservationChanges = {}
    if (dateIn !== reservation.dateIn) changes.dateIn = dateIn
    if (dateOut !== reservation.dateOut) changes.dateOut = dateOut
    if (typeChanged) changes.roomTypeId = roomTypeId
    if (roomId && (typeChanged || roomId !== reservation.roomId)) changes.roomId = roomId
    if (!roomId && !typeChanged && reservation.roomId) changes.roomId = null

    savingRef.current = true
    setSaving(true)
    setError(null)
    const result = await updateReservation(reservation.id, changes)
    savingRef.current = false
    setSaving(false)
    if (result.ok) onSaved()
    else setError(saveErrorMessage(result.error))
  }

  return (
    <form ref={formRef} onKeyDown={handleKeyDown} onSubmit={save}>
      <fieldset disabled={saving}>
        <label>Arrival<input ref={arrivalRef} type="date" required value={dateIn}
          onChange={event => setDateIn(event.target.value)} /></label>
        <label>Departure<input type="date" required min={dateIn} value={dateOut}
          onChange={event => setDateOut(event.target.value)} /></label>
        <label>Room type
          <select disabled={!options} value={roomTypeId} onChange={event => {
            const id = event.target.value
            setRoomTypeId(id)
            setRoomId(id === reservation.roomTypeId ? reservation.roomId ?? '' : '')
          }}>
            {!options?.roomTypes.some(type => type.id === reservation.roomTypeId) && (
              <option value={reservation.roomTypeId}>{reservation.roomTypeName}</option>
            )}
            {options?.roomTypes.map(type => <option key={type.id} value={type.id}>{type.name}</option>)}
          </select>
        </label>
        {showRoom && (
          <label>Room
            <select disabled={!options} required={needsRoom} value={roomId}
              onChange={event => setRoomId(event.target.value)}>
              {(!needsRoom || !roomId) && (
                <option value="" disabled={needsRoom}>{needsRoom ? 'Choose a matching room' : 'Unassigned'}</option>
              )}
              {roomId && !rooms.some(room => room.id === roomId) && (
                <option value={roomId}>{reservation.roomNumber ?? 'Assigned room'}</option>
              )}
              {rooms.map(room => <option key={room.id} value={room.id}>{room.roomNumber}</option>)}
            </select>
          </label>
        )}
        {options === undefined && <p role="status">Loading room options…</p>}
        {options === null && (
          <div>
            <p role="alert">Could not load room options.</p>
            <button type="button" onClick={() => {
              setOptions(undefined)
              setOptionsVersion(version => version + 1)
            }}>Retry room options</button>
          </div>
        )}
        <div className="reservation-edit-actions">
          <button ref={saveRef} type="submit" disabled={!canSave}>
            {saving ? 'Saving…' : 'Save stay'}
          </button>
          <button type="button" onClick={cancel} aria-keyshortcuts="Control+.">Cancel</button>
        </div>
      </fieldset>
      {error && <p role="alert" tabIndex={-1} ref={errorRef}>{error}</p>}
    </form>
  )
}

function saveErrorMessage(error: UpdateReservationError): string {
  if (error.kind !== ErrorKind.Http) return 'Could not save the reservation. Try again.'
  const problem = error.problem
  switch (problem?.code) {
    case 'room_type_unavailable': return 'The room type is unavailable for the requested dates.'
    case 'room_unavailable': return 'The room is unavailable for the requested dates.'
    case 'room_type_not_found': return 'The selected room type could not be found.'
    case 'reservation_not_found': return 'Reservation not found.'
  }
  const validation = Object.values(problem?.errors ?? {}).flat()
  if (validation.length > 0) return validation.join(' ')
  if (problem?.detail) return problem.detail
  if (error.status === 409) return 'The requested stay conflicts with another reservation.'
  return 'Could not save the reservation. Check the stay details and try again.'
}
