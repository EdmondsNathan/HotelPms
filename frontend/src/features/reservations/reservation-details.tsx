import { useEffect, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationResult } from '../../api/reservations/get-reservation'
import GuestEditor from '../guests/guest-editor'
import { createScreenNavigation } from '../workspace/screen-navigation'
import { useWorkspaceSectionGrid } from '../workspace/use-workspace-section-grid'
import { useShortcuts } from '../status-bar/shortcut-context'
import ReservationStayEditor from './reservation-stay-editor'
import { getReservationDisplayStatus } from './reservation-status'
import './reservation-details.css'

const sectionOrder = ['stay', 'guest', 'rates'] as const
type DetailSection = typeof sectionOrder[number]

const editLabels = {
  stay: 'Edit stay',
  guest: 'Edit guest',
  rates: 'Edit nightly rates',
} satisfies Record<DetailSection, string>

type ReservationDetailsProps = {
  businessDate?: string | undefined
  reservationId: string
  propertyId: string
  registerWorkspaceEntry: (element: HTMLElement | null) => void
  onBack: () => void
  onSaved: () => void
}

export default function ReservationDetails({
  businessDate, reservationId, propertyId, registerWorkspaceEntry, onBack, onSaved,
}: ReservationDetailsProps) {
  const [result, setResult] = useState<GetReservationResult | null>(null)
  const [loadVersion, setLoadVersion] = useState(0)
  const [editing, setEditing] = useState<'stay' | 'guest' | null>(null)
  const [editorNotice, setEditorNotice] = useState('')
  const reservation = result?.ok ? result.value : null
  const detailsRef = useRef<HTMLElement>(null)
  const editRef = useRef<HTMLButtonElement>(null)
  const guestEditRef = useRef<HTMLButtonElement>(null)
  const restoreEditFocus = useRef<typeof editing>(null)
  const sections = useWorkspaceSectionGrid({
    order: sectionOrder,
    editLabels,
    enabled: !editing && reservation !== null,
    onEdit: (section) => {
      if (section === 'rates') {
        setEditorNotice('Nightly rate editing is coming later.')
        return
      }
      setEditorNotice('')
      setEditing(section)
    },
  })
  const navigation = useMemo(() => createScreenNavigation({
    back: editing ? undefined : { label: 'Back to results', run: onBack },
  }), [editing, onBack])
  const shortcuts = useMemo(() => [...navigation.hints, ...sections.hints], [navigation, sections.hints])
  useShortcuts(detailsRef, shortcuts)

  useLayoutEffect(() => {
    const details = detailsRef.current
    registerWorkspaceEntry(details)
    details?.focus()
    return () => registerWorkspaceEntry(null)
  }, [registerWorkspaceEntry])

  useLayoutEffect(() => {
    if (!editing && result?.ok && restoreEditFocus.current) {
      if (document.activeElement === detailsRef.current) {
        const target = restoreEditFocus.current === 'guest' ? guestEditRef : editRef
        target.current?.focus()
      }
      restoreEditFocus.current = null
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
    focusDetailsIfActive()
  }

  function closeEditor() {
    restoreEditFocus.current = editing
    setEditing(null)
    focusDetailsIfActive()
  }

  function focusDetailsIfActive() {
    const details = detailsRef.current
    if (details?.contains(document.activeElement) || document.activeElement === document.body) {
      details?.focus()
    }
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (!navigation.handleKeyDown(event)) sections.handleKeyDown(event)
  }

  const rates = reservation ? [...reservation.rates].sort((a, b) => a.date.localeCompare(b.date)) : []
  const currency = rates[0]?.money.currency
  const subtotal = currency && rates.every(rate => rate.money.currency === currency)
    ? new Intl.NumberFormat(undefined, { style: 'currency', currency })
      .format(rates.reduce((sum, rate) => sum + Number(rate.money.amount), 0))
    : null

  return (
    <section className="reservation-details workspace-section-navigation" ref={detailsRef} tabIndex={-1}
      aria-label="Reservation details" onKeyDown={handleKeyDown}>
      <header className="reservation-detail-header">
        <button type="button" onClick={onBack} disabled={Boolean(editing)}>Back to results</button>
        {reservation && (
          <div>
            <h3>{reservation.guest.name}</h3>
            <p>{getReservationDisplayStatus(reservation, businessDate)}</p>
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
        <div className="reservation-detail-sections workspace-section-grid">
          <section {...sections.sectionProps('stay')}>
            <h4 {...sections.focusProps('stay')}>
              {sectionOrder.indexOf('stay') + 1}. Stay and room
            </h4>
            {editing === 'stay' ? (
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
                <button type="button" ref={editRef} disabled={Boolean(editing)} onClick={() => sections.editSection('stay')}>{editLabels.stay}</button>
              </>
            )}
          </section>

          <section {...sections.sectionProps('guest')}>
            <div className="reservation-detail-section-header">
              <h4 {...sections.focusProps('guest')}>
                {sectionOrder.indexOf('guest') + 1}. Guest
              </h4>
              {editing !== 'guest' && (
                <button type="button" ref={guestEditRef} disabled={Boolean(editing)}
                  onClick={() => sections.editSection('guest')}>{editLabels.guest}</button>
              )}
            </div>
            {editing === 'guest' ? (
              <GuestEditor guestId={reservation.guestId} onCancel={closeEditor} onSaved={() => {
                closeEditor()
                reload()
                onSaved()
              }} />
            ) : (
              <dl>
                <dt>Name</dt><dd>{reservation.guest.name}</dd>
                {reservation.guest.phone && <><dt>Phone</dt><dd>{reservation.guest.phone}</dd></>}
                {reservation.guest.email && <><dt>Email</dt><dd>{reservation.guest.email}</dd></>}
              </dl>
            )}
          </section>

          <section {...sections.sectionProps('rates')}>
            <div className="reservation-detail-section-header">
              <h4 {...sections.focusProps('rates')}>
                {sectionOrder.indexOf('rates') + 1}. Nightly rates
              </h4>
              <button type="button" disabled={Boolean(editing)} onClick={() => sections.editSection('rates')}>{editLabels.rates}</button>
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
