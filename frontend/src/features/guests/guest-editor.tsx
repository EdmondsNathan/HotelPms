import { useContext, useEffect, useLayoutEffect, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { ErrorKind, type ApiErrorOf } from '../../api/api-error'
import { getGuest, updateGuest, type GuestResponse, type UpdateGuestChanges } from '../../api/guests/guest-details'
import type { RequestWithDataError } from '../../api/request-with-data'
import { emptyShortcuts, useShortcuts } from '../status-bar/shortcut-context'
import { WorkspaceLeaveGuard } from '../workspace/workspace-leave-guard'

const cancelShortcuts = [{ keys: 'Ctrl+.', label: 'Cancel edit' }]
const editorShortcuts = [{ keys: 'Ctrl+Enter', label: 'Save guest' }, ...cancelShortcuts]
const nameFields = [
  { key: 'firstName', label: 'First name' },
  { key: 'lastName', label: 'Last name' },
] as const
const contactFields = [
  { key: 'phoneNumber', label: 'Phone' },
  { key: 'emailAddress', label: 'Email' },
] as const
const addressFields = [
  { key: 'line1', label: 'Address line 1' },
  { key: 'line2', label: 'Address line 2' },
  { key: 'city', label: 'City' },
  { key: 'region', label: 'Region' },
  { key: 'postalCode', label: 'Postal code' },
  { key: 'country', label: 'Country' },
] as const

type GuestEditorProps = {
  guestId: string
  onCancel: () => void
  onSaved: () => void
}

export default function GuestEditor({ guestId, onCancel, onSaved }: GuestEditorProps) {
  const [result, setResult] = useState<Awaited<ReturnType<typeof getGuest>>>()
  const [version, setVersion] = useState(0)
  const cancelRef = useRef<HTMLButtonElement>(null)
  const pendingRef = useRef<HTMLDivElement>(null)
  useShortcuts(pendingRef, result?.ok ? emptyShortcuts : cancelShortcuts)

  useLayoutEffect(() => {
    if (result === undefined) cancelRef.current?.focus()
  }, [result])

  useEffect(() => {
    let ignore = false
    void getGuest(guestId).then(response => {
      if (!ignore) setResult(response)
    })
    return () => { ignore = true }
  }, [guestId, version])

  if (result?.ok) return <GuestForm guest={result.value} onCancel={onCancel} onSaved={onSaved} />

  return (
    <div ref={pendingRef} onKeyDown={event => {
      if (isEditorShortcut(event) && event.key === '.') {
        event.preventDefault()
        if (!event.repeat) onCancel()
      }
    }}>
      {result === undefined ? <p role="status">Loading guest…</p> : (
        <div>
          <p role="alert">{httpError(result.error)?.problem?.code === 'guest_not_found'
            ? 'Guest not found.' : 'Could not load the guest.'}</p>
          <button type="button" onClick={() => {
            setResult(undefined)
            setVersion(value => value + 1)
          }}>Retry</button>
        </div>
      )}
      <button type="button" ref={cancelRef} onClick={onCancel} aria-keyshortcuts="Control+.">Cancel</button>
    </div>
  )
}

type GuestFormProps = Omit<GuestEditorProps, 'guestId'> & { guest: GuestResponse }
type GuestDraft = ReturnType<typeof guestDraft>
type GuestField = keyof GuestDraft

function GuestForm({ guest, onCancel, onSaved }: GuestFormProps) {
  const [initial] = useState(() => guestDraft(guest))
  const [draft, setDraft] = useState(initial)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<RequestWithDataError>()
  const savingRef = useRef(false)
  const formRef = useRef<HTMLFormElement>(null)
  const firstNameRef = useRef<HTMLInputElement>(null)
  const registerLeaveGuard = useContext(WorkspaceLeaveGuard)
  const nameChanged = nameFields.some(({ key }) => draft[key] !== initial[key])
  const contactChanged = [...contactFields, ...addressFields].some(({ key }) => draft[key] !== initial[key])
  const dirty = nameChanged || contactChanged
  const validation = error && httpError(error)?.problem?.errors

  useShortcuts(formRef, saving ? emptyShortcuts : dirty ? editorShortcuts : cancelShortcuts)
  useLayoutEffect(() => firstNameRef.current?.focus(), [])
  useLayoutEffect(() => {
    return registerLeaveGuard?.(() => !savingRef.current && (!dirty || window.confirm('Discard changes to this guest?')))
  }, [dirty, registerLeaveGuard])

  function cancel() {
    if (!savingRef.current && (!dirty || window.confirm('Discard changes to this guest?'))) onCancel()
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!dirty || savingRef.current) return

    const changes: UpdateGuestChanges = {}
    if (nameChanged) changes.name = { firstName: draft.firstName, lastName: draft.lastName }
    if (contactChanged) changes.contactInfo = contactReplacement(draft)

    savingRef.current = true
    setSaving(true)
    setError(undefined)
    const result = await updateGuest(guest.id, changes)
    savingRef.current = false
    setSaving(false)
    if (result.ok) onSaved()
    else setError(result.error)
  }

  function field(key: GuestField, label: string, path: string) {
    return (
      <label key={key}>{label}
        <input ref={key === 'firstName' ? firstNameRef : undefined} value={draft[key]}
          required={key === 'firstName' || key === 'lastName'}
          aria-invalid={validation?.[path] ? true : undefined}
          onChange={event => setDraft({ ...draft, [key]: event.target.value })} />
      </label>
    )
  }

  return (
    <form ref={formRef} onSubmit={save} onKeyDown={event => {
      if (!isEditorShortcut(event)) return
      if (event.key === '.') {
        event.preventDefault()
        if (!event.repeat) cancel()
      } else if (event.key === 'Enter') {
        event.preventDefault()
        if (!event.repeat && dirty && !savingRef.current) event.currentTarget.requestSubmit()
      }
    }}>
      <fieldset disabled={saving}>
        {nameFields.map(({ key, label }) => field(key, label, `name.${key}`))}
        {contactFields.map(({ key, label }) => field(key, label, `contactInfo.${key}`))}
        {addressFields.map(({ key, label }) => field(key, label, `contactInfo.address.${key}`))}
        <div className="reservation-edit-actions">
          <button type="submit" disabled={!dirty}>{saving ? 'Saving…' : 'Save guest'}</button>
          <button type="button" onClick={cancel} aria-keyshortcuts="Control+.">Cancel</button>
        </div>
      </fieldset>
      {error && <p role="alert">{Object.values(validation ?? {}).flat().join(' ')
        || httpError(error)?.problem?.detail || 'Could not save the guest. Try again.'}</p>}
    </form>
  )
}

function guestDraft({ name, contactInfo }: GuestResponse) {
  return {
    firstName: name.firstName,
    lastName: name.lastName,
    phoneNumber: contactInfo.phoneNumber?.value ?? '',
    emailAddress: contactInfo.emailAddress?.value ?? '',
    line1: contactInfo.address?.line1 ?? '',
    line2: contactInfo.address?.line2 ?? '',
    city: contactInfo.address?.city ?? '',
    region: contactInfo.address?.region ?? '',
    postalCode: contactInfo.address?.postalCode ?? '',
    country: contactInfo.address?.country ?? '',
  }
}

function contactReplacement(draft: GuestDraft): NonNullable<UpdateGuestChanges['contactInfo']> {
  return {
    phoneNumber: draft.phoneNumber.trim() || null,
    emailAddress: draft.emailAddress.trim() || null,
    address: addressFields.some(({ key }) => draft[key].trim()) ? {
      line1: draft.line1,
      line2: draft.line2,
      city: draft.city,
      region: draft.region,
      postalCode: draft.postalCode,
      country: draft.country,
    } : null,
  }
}

function httpError(error: RequestWithDataError): ApiErrorOf<typeof ErrorKind.Http> | undefined {
  return error.kind === ErrorKind.Http ? error : undefined
}

function isEditorShortcut(event: KeyboardEvent<HTMLElement>) {
  return !event.defaultPrevented && !event.nativeEvent.isComposing
    && event.ctrlKey && !event.altKey && !event.metaKey && !event.shiftKey
}
