import { useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationResult } from '../../api/reservations/get-reservation'
import { emptyShortcuts, useShortcuts } from '../status-bar/shortcut-context'
import ReservationStayEditor from './reservation-stay-editor'
import { getReservationStatusLabel } from './reservation-status'
import './reservation-details.css'

const backShortcuts = [{ keys: 'Esc', label: 'Back to results' }]
const detailShortcuts = [
  { keys: '1', label: 'Edit stay' },
  { keys: '2', label: 'Edit guest' },
  { keys: '3', label: 'Edit nightly rates' },
  ...backShortcuts,
]

type ReservationDetailsProps = {
  reservationId: string
  propertyId: string
  onBack: () => void
  onSaved: () => void
}

export default function ReservationDetails({
  reservationId, propertyId, onBack, onSaved,
}: ReservationDetailsProps) {
  const [result, setResult] = useState<GetReservationResult | null>(null)
  const [loadVersion, setLoadVersion] = useState(0)
  const [editing, setEditing] = useState(false)
  const [editorNotice, setEditorNotice] = useState('')
  const reservation = result?.ok ? result.value : null
  const detailsRef = useRef<HTMLElement>(null)
  const editRef = useRef<HTMLButtonElement>(null)
  const restoreEditFocus = useRef(false)
  useShortcuts(detailsRef, editing ? emptyShortcuts : reservation ? detailShortcuts : backShortcuts)

  useLayoutEffect(() => {
    detailsRef.current?.focus()
  }, [])

  useLayoutEffect(() => {
    if (!editing && result?.ok && restoreEditFocus.current) {
      if (document.activeElement === detailsRef.current) editRef.current?.focus()
      restoreEditFocus.current = false
    }
  }, [editing, result])

  useEffect(() => {
    let ignore = false

    void getReservation(reservationId).then(response => {
      if (!ignore) setResult(response)
    })
    return () => { ignore = true }
  }, [loadVersion, reservationId])

  function reload() {
    setResult(null)
    setLoadVersion(version => version + 1)
    detailsRef.current?.focus()
  }

  function closeEditor() {
    restoreEditFocus.current = true
    setEditing(false)
    detailsRef.current?.focus()
  }

  function openStayEditor() {
    setEditorNotice('')
    setEditing(true)
  }

  function openGuestEditor() {
    setEditorNotice('Guest editing is coming later.')
  }

  function openNightlyRateEditor() {
    setEditorNotice('Nightly rate editing is coming later.')
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (event.defaultPrevented || event.nativeEvent.isComposing || event.repeat) return
    if (event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return
    if (event.key === 'Escape') {
      event.preventDefault()
      if (!editing) onBack()
      return
    }
    if (editing || !reservation) return

    switch (event.key) {
      case '1':
        event.preventDefault()
        openStayEditor()
        break
      case '2':
        event.preventDefault()
        openGuestEditor()
        break
      case '3':
        event.preventDefault()
        openNightlyRateEditor()
        break
    }
  }

  const rates = reservation ? [...reservation.rates].sort((a, b) => a.date.localeCompare(b.date)) : []
  const currency = rates[0]?.money.currency
  const subtotal = currency && rates.every(rate => rate.money.currency === currency)
    ? new Intl.NumberFormat(undefined, { style: 'currency', currency })
      .format(rates.reduce((sum, rate) => sum + Number(rate.money.amount), 0))
    : null

  return (
    <section className="reservation-details" ref={detailsRef} tabIndex={-1}
      aria-label="Reservation details" onKeyDown={handleKeyDown}>
      <header className="reservation-detail-header">
        <button type="button" onClick={onBack} disabled={editing}>Back to results</button>
        {reservation && (
          <div>
            <h3>{reservation.guest.name}</h3>
            <p>{getReservationStatusLabel(reservation.reservationStatus)}</p>
          </div>
        )}
      </header>

      {result === null && <p role="status">Loading reservation…</p>}
      {result?.ok === false && (
        <div>
          <p role="alert">{result.error.kind === ErrorKind.Http && result.error.status === 404
            ? 'Reservation not found.' : 'Could not load the reservation.'}</p>
          <button type="button" onClick={reload}>Retry</button>
        </div>
      )}

      {editorNotice && <p role="status">{editorNotice}</p>}

      {reservation && (
        <div className="reservation-detail-sections">
          <section>
            <h4>Stay and room</h4>
            {editing ? (
              <ReservationStayEditor
                propertyId={propertyId}
                reservation={reservation}
                onCancel={closeEditor}
                onSaved={() => {
                  closeEditor()
                  reload()
                  onSaved()
                }}
              />
            ) : (
              <>
                <dl>
                  <dt>Arrival</dt><dd><time dateTime={reservation.dateIn}>{reservation.dateIn}</time></dd>
                  <dt>Departure</dt><dd><time dateTime={reservation.dateOut}>{reservation.dateOut}</time></dd>
                  <dt>Room type</dt><dd>{reservation.roomTypeName}</dd>
                  <dt>Room</dt><dd>{reservation.roomNumber ?? 'Unassigned'}</dd>
                </dl>
                <button type="button" ref={editRef} onClick={openStayEditor}>Edit stay</button>
              </>
            )}
          </section>

          <section>
            <div className="reservation-detail-section-header">
              <h4>Guest</h4>
              <button type="button" disabled={editing} onClick={openGuestEditor}>Edit guest</button>
            </div>
            <dl>
              <dt>Name</dt><dd>{reservation.guest.name}</dd>
              {reservation.guest.phone && <><dt>Phone</dt><dd>{reservation.guest.phone}</dd></>}
              {reservation.guest.email && <><dt>Email</dt><dd>{reservation.guest.email}</dd></>}
            </dl>
          </section>

          <section className="reservation-nightly-rates">
            <div className="reservation-detail-section-header">
              <h4>Nightly rates</h4>
              <button type="button" disabled={editing} onClick={openNightlyRateEditor}>Edit nightly rates</button>
            </div>
            {subtotal && <p>Room rate subtotal: {subtotal}</p>}
            <table aria-label="Nightly rates">
              <thead><tr><th scope="col">Date</th><th scope="col">Amount</th><th scope="col">Currency</th></tr></thead>
              <tbody>
                {rates.map(({ date, money }) => (
                  <tr key={date}>
                    <td><time dateTime={date}>{date}</time></td>
                    <td>{Number(money.amount).toFixed(2)}</td>
                    <td>{money.currency}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        </div>
      )}
    </section>
  )
}
