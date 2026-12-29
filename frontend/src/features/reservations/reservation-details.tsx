import { useEffect, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent, type MouseEvent } from 'react'
import { normalizeNavigationKey } from '../../normalize-navigation-key'
import { ErrorKind } from '../../api/api-error'
import { getReservation, type GetReservationResult } from '../../api/reservations/get-reservation'
import GuestEditor from '../guests/guest-editor'
import { createScreenNavigation, isNavigationKeyEvent } from '../workspace/screen-navigation'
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

const detailShortcuts = [
  { keys: '↑ / ↓ / ← / →', label: 'Select section' },
  ...sectionOrder.map((section, index) => ({ keys: String(index + 1), label: editLabels[section] })),
]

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
  const [activeSection, setActiveSection] = useState<DetailSection>('stay')
  const reservation = result?.ok ? result.value : null
  const detailsRef = useRef<HTMLElement>(null)
  const editRef = useRef<HTMLButtonElement>(null)
  const guestEditRef = useRef<HTMLButtonElement>(null)
  const restoreEditFocus = useRef<typeof editing>(null)
  const sectionHeadings = useRef<Partial<Record<DetailSection, HTMLHeadingElement | null>>>({})
  const editActions = useMemo(() => ({
    stay: {
      label: editLabels.stay,
      run: () => {
        setActiveSection('stay')
        setEditorNotice('')
        setEditing('stay')
      },
    },
    guest: {
      label: editLabels.guest,
      run: () => {
        setActiveSection('guest')
        setEditorNotice('')
        setEditing('guest')
      },
    },
    rates: { label: editLabels.rates, run: () => setEditorNotice('Nightly rate editing is coming later.') },
  }), [])
  const canNavigateSections = !editing && reservation !== null
  const navigation = useMemo(() => createScreenNavigation({
    back: editing ? undefined : { label: 'Back to results', run: onBack },
    activate: canNavigateSections ? editActions[activeSection] : undefined,
  }), [activeSection, canNavigateSections, editActions, editing, onBack])
  const shortcuts = useMemo(() => [
    ...navigation.hints,
    ...(canNavigateSections ? detailShortcuts : []),
  ], [canNavigateSections, navigation])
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

  function focusSection(section: DetailSection) {
    setActiveSection(section)
    sectionHeadings.current[section]?.focus()
  }

  function findSectionNeighbor(horizontal: boolean, direction: number) {
    const cards = sectionOrder.flatMap(section => {
      const rect = sectionHeadings.current[section]?.closest('section')?.getBoundingClientRect()
      return rect ? [{ section, top: rect.top, center: rect.left + rect.width / 2 }] : []
    })
    const current = cards.find(card => card.section === activeSection)
    if (!current) return

    if (horizontal) {
      return cards
        .filter(card => card.top === current.top && (card.center - current.center) * direction > 0)
        .sort((a, b) => (a.center - b.center) * direction)[0]?.section
    }

    return cards
      .filter(card => (card.top - current.top) * direction > 0)
      .sort((a, b) => (a.top - b.top) * direction
        || Math.abs(a.center - current.center) - Math.abs(b.center - current.center))[0]?.section
  }

  function sectionProps(section: DetailSection) {
    return {
      'data-active': activeSection === section ? '' : undefined,
      onFocus: () => setActiveSection(section),
      onClick: (event: MouseEvent<HTMLElement>) => {
        if (!canNavigateSections || !(event.target instanceof Element)) return
        const control = event.target.closest('button, a, input, select, textarea, label, [tabindex]')
        if (control && event.currentTarget.contains(control)) return
        focusSection(section)
      },
    }
  }

  function handleKeyDown(event: KeyboardEvent<HTMLElement>) {
    if (navigation.handleKeyDown(event)) return
    if (!canNavigateSections || !isNavigationKeyEvent(event)) return

    const key = normalizeNavigationKey(event.key)
    const horizontal = key === 'ArrowLeft' || key === 'ArrowRight'
    if (horizontal || key === 'ArrowUp' || key === 'ArrowDown') {
      event.preventDefault()
      const direction = key === 'ArrowUp' || key === 'ArrowLeft' ? -1 : 1
      const next = findSectionNeighbor(horizontal, direction)
      if (next) focusSection(next)
      return
    }

    if (!/^[1-3]$/.test(key)) return
    const section = sectionOrder[Number(key) - 1]
    if (!section) return
    event.preventDefault()
    if (event.repeat) return
    focusSection(section)
    editActions[section].run()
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
        <div className="reservation-detail-sections">
          <section {...sectionProps('stay')}>
            <h4 tabIndex={-1} ref={element => { sectionHeadings.current.stay = element }}>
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
                <button type="button" ref={editRef} disabled={Boolean(editing)} onClick={editActions.stay.run}>{editLabels.stay}</button>
              </>
            )}
          </section>

          <section {...sectionProps('guest')}>
            <div className="reservation-detail-section-header">
              <h4 tabIndex={-1} ref={element => { sectionHeadings.current.guest = element }}>
                {sectionOrder.indexOf('guest') + 1}. Guest
              </h4>
              {editing !== 'guest' && (
                <button type="button" ref={guestEditRef} disabled={Boolean(editing)}
                  onClick={editActions.guest.run}>{editLabels.guest}</button>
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

          <section {...sectionProps('rates')}>
            <div className="reservation-detail-section-header">
              <h4 tabIndex={-1} ref={element => { sectionHeadings.current.rates = element }}>
                {sectionOrder.indexOf('rates') + 1}. Nightly rates
              </h4>
              <button type="button" disabled={Boolean(editing)} onClick={editActions.rates.run}>{editLabels.rates}</button>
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
