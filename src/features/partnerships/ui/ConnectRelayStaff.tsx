import { useState } from 'react'
import type { ConnectRelayAgreementData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, Megaphone, Plus, Power } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import {
  LINK_KINDS, LINK_TITLE_MAX, NOTE_MAX, NOTICE_CATEGORIES, NOTICE_SOURCES, URL_MAX, formatWhen, linkTitleProblem, relayNoteProblem, toIsoInstant, urlProblem,
} from '../../../shared/connect/connectRelay'
import { useApproveConnectLink, useClearConnectNotice, useCreateConnectLink, useRelayConnectNotice, useStaffConnectRelay, useWithdrawConnectLink } from '../hooks/useConnectRelay'
import { changeProblem } from '../logic/problem'

function LinkRow({ l }: { l: ConnectRelayAgreementData['links'][number] }) {
  const approve = useApproveConnectLink()
  const withdraw = useWithdrawConnectLink()
  return (
    <li>
      <strong>{l.title}</strong> <span className="muted">{l.kindTitle}, {l.host}.</span> <span className={`badge badge--${l.status === 'APPROVED' ? 'good' : 'neutral'}`}>{l.statusTitle}</span>
      <span className="muted"> Added {formatDate(l.addedOn)}{l.approvedOn ? `, approved ${formatDate(l.approvedOn)}` : ''}.</span>
      {l.status === 'DRAFT' && (l.canApprove
        ? <Button icon={Check} variant="secondary" disabled={approve.isPending} onClick={() => approve.mutate(l.id)}>Approve {l.title}</Button>
        : <span className="muted"> {l.approveBlockedReason}</span>)}
      {l.status !== 'WITHDRAWN' && <Button icon={Ban} variant="tertiary" disabled={withdraw.isPending} onClick={() => withdraw.mutate(l.id)}>Withdraw {l.title}</Button>}
      {(approve.isError || withdraw.isError) && <Banner kind="danger" title="That was not saved">{changeProblem(approve.error ?? withdraw.error)}</Banner>}
    </li>
  )
}

function LinkForm({ agreementId }: { agreementId: string }) {
  const create = useCreateConnectLink()
  const [kind, setKind] = useState('RESOURCE')
  const [title, setTitle] = useState('')
  const [url, setUrl] = useState('')
  const [shown, setShown] = useState(false)
  const titleError = shown ? linkTitleProblem(title) : null
  const urlError = shown ? urlProblem(url) : null
  return (
    <form
      className="form-flow"
      aria-label="Add a link"
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        setShown(true)
        if (linkTitleProblem(title) || urlProblem(url)) return
        create.mutate({ agreementId, kind: kind as 'RESOURCE', title: title.trim(), url: url.trim() }, { onSuccess: () => { setTitle(''); setUrl(''); setShown(false) } })
      }}
    >
      <SelectField label="Kind of link" value={kind} options={LINK_KINDS.map((k) => ({ value: k.value, label: k.label }))} onChange={setKind} />
      <Field label="Link title" maxLength={LINK_TITLE_MAX} value={title} onChange={(e) => setTitle(e.target.value)} {...(titleError ? { error: titleError } : {})} />
      <Field label="Link address" hint="A secure (https) address of a named site." maxLength={URL_MAX} value={url} onChange={(e) => setUrl(e.target.value)} {...(urlError ? { error: urlError } : {})} />
      <Button icon={Plus} type="submit" disabled={create.isPending}>Add the link</Button>
      {create.isError && <Banner kind="danger" title="The link was not added">{changeProblem(create.error)}</Banner>}
    </form>
  )
}

function NoticeForm({ agreementId }: { agreementId: string }) {
  const relay = useRelayConnectNotice()
  const [category, setCategory] = useState('WEATHER')
  const [source, setSource] = useState('UNIVERSITY_ALERT')
  const [note, setNote] = useState('')
  const [issued, setIssued] = useState('')
  const [ends, setEnds] = useState('')
  const [shown, setShown] = useState(false)
  const noteError = shown ? relayNoteProblem(note) : null
  const issuedError = shown && !toIsoInstant(issued) ? 'Give the time the source issued the notice.' : null
  return (
    <form
      className="form-flow"
      aria-label="Relay a notice"
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        setShown(true)
        const issuedIso = toIsoInstant(issued)
        if (relayNoteProblem(note) || !issuedIso) return
        relay.mutate(
          { agreementId, category: category as 'WEATHER', source: source as 'UNIVERSITY_ALERT', note: note.trim(), issuedAtUtc: issuedIso, endsAtUtc: toIsoInstant(ends) },
          { onSuccess: () => { setNote(''); setIssued(''); setEnds(''); setShown(false) } },
        )
      }}
    >
      <SelectField label="Kind of notice" value={category} options={NOTICE_CATEGORIES.map((k) => ({ value: k.value, label: k.label }))} onChange={setCategory} />
      <SelectField label="Source system" value={source} options={NOTICE_SOURCES.map((k) => ({ value: k.value, label: k.label }))} onChange={setSource} />
      <Field label="The source's own wording" hint="Copy the short wording as the source issued it. No email addresses or links." maxLength={NOTE_MAX} value={note} onChange={(e) => setNote(e.target.value)} {...(noteError ? { error: noteError } : {})} />
      <Field label="Issued by the source at" type="datetime-local" value={issued} onChange={(e) => setIssued(e.target.value)} {...(issuedError ? { error: issuedError } : {})} />
      <Field label="Ends at (optional)" type="datetime-local" value={ends} onChange={(e) => setEnds(e.target.value)} />
      <Button icon={Megaphone} type="submit" disabled={relay.isPending}>Relay the notice</Button>
      {relay.isError && <Banner kind="danger" title="The notice was not relayed">{changeProblem(relay.error)}</Banner>}
    </form>
  )
}

function ClearButton({ id, label }: { id: string; label: string }) {
  const clear = useClearConnectNotice()
  return <Button icon={Power} variant="tertiary" disabled={clear.isPending} onClick={() => clear.mutate(id)}>Clear {label}</Button>
}

function AgreementRelay({ a }: { a: ConnectRelayAgreementData }) {
  return (
    <Card labelledBy={`cr-${a.agreementId}`}>
      <h3 id={`cr-${a.agreementId}`}>{a.agreementCode}: {a.propertyName}</h3>
      <p className="muted">{a.organizationName}. Access: {a.stateLabel}.</p>
      {a.links.length > 0 && <ul className="plain">{a.links.map((l) => <LinkRow key={l.id} l={l} />)}</ul>}
      {a.canLink ? <LinkForm agreementId={a.agreementId} /> : <p role="status">{a.linkReason ?? 'Links cannot be added for this agreement now.'}</p>}
      {a.notices.length > 0 && (
        <ul className="plain">
          {a.notices.map((n) => (
            <li key={n.id}>
              <strong>{n.categoryTitle}</strong> from {n.source}: {n.note} <span className="muted">Issued {formatWhen(n.issuedAtUtc)}, relayed {formatWhen(n.relayedAtUtc)}.</span>{' '}
              <span className={`badge badge--${n.shown ? 'watch' : 'neutral'}`}>{n.shown ? 'Shown' : n.status === 'CLEARED' ? 'Cleared' : 'Ended'}</span>
              {n.status === 'ACTIVE' && <ClearButton id={n.id} label={n.categoryTitle} />}
            </li>
          ))}
        </ul>
      )}
      {a.canRelay ? <NoticeForm agreementId={a.agreementId} /> : <p role="status">{a.relayReason ?? 'Notices cannot be relayed for this agreement now.'}</p>}
    </Card>
  )
}

/** Campus Connect links and relayed emergency notices: add a link (a second person approves it), relay a notice with its source and times, and clear it when the source withdraws it. */
export function ConnectRelayStaff() {
  const q = useStaffConnectRelay()
  const agreements = q.data?.data.agreements ?? []
  if (!q.isSuccess || agreements.length === 0) return null
  return (
    <section aria-labelledby="cr-h" className="page__section">
      <h2 id="cr-h">Links and notices for Campus Connect</h2>
      <p className="muted">{q.data.data.note}</p>
      {agreements.map((a) => <AgreementRelay key={a.agreementId} a={a} />)}
    </section>
  )
}
