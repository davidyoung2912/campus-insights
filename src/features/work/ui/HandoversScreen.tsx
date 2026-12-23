import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { answerHandover, getHandover, getHandoverOptions, listHandovers, offerHandover, previewHandover, withdrawHandover } from '../../../shared/api/knowledgeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { HandoverItem, HandoverSummary } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowLeftRight, Check, Send, Trash2, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { problemText } from '../logic/problemText'
import { words } from '../logic/workRules'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { handoverLanes } from '../logic/pictures'

const DUTIES = ['LEASING', 'RENEWALS', 'TURNS', 'MAINTENANCE', 'COLLECTIONS', 'FRONT_DESK', 'COMMUNITY', 'VENDOR', 'UTILITIES', 'CLOSE', 'SAFETY', 'DATA', 'PARTNER', 'PROJECT']

/** Handing a property or one duty to somebody else: they accept it, or return it with a reason. */
export default function HandoversScreen() {
  const { owner, user } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'handovers'), queryFn: ({ signal }) => listHandovers(signal) })
  const packs = query.data?.data ?? []
  useReportRows(...LISTS.handovers, packs)
  const onAsk = useAskAboutMark('Handovers')
  return (
    <>
      <PageHeader title="Handovers" subtext="Pass work on so nothing is dropped" back icon={ArrowLeftRight} />
      <div className="page">
        {user?.permissions.includes('ACTIONS.WRITE') && <OfferCard />}
        {query.isPending && <PageLoading label="Loading handovers" />}
        {query.isError && <Banner kind="warning" title="Handovers could not be loaded"><p>{problemText(query.error, 'loading handovers')}</p></Banner>}
        {query.isSuccess && packs.length === 0 && <p className="muted">No handovers.</p>}
        <Picture id="handovers" data={handoverLanes(packs)} onAsk={onAsk} />
        {packs.map((p) => <Pack key={p.id} p={p} />)}
      </div>
    </>
  )
}

function Items({ items }: { items: readonly HandoverItem[] }) {
  if (items.length === 0) return <p className="muted">Nothing open.</p>
  return (
    <ul className="plain-list">
      {items.map((i, n) => (
        <li key={`${i.kind}-${i.id ?? n}`}>
          <span className="badge badge--neutral">{words(i.kind)}</span> {i.route ? <Link to={i.route}>{i.label}</Link> : i.label}{i.moves ? '' : ' (stays where it is)'}
        </li>
      ))}
    </ul>
  )
}

function Pack({ p }: { p: HandoverSummary }) {
  const { owner } = useWorkspace()
  const [open, setOpen] = useState(false)
  const [reason, setReason] = useState('')
  const detail = useQuery({ queryKey: queryKeys.work(owner, 'handover', { id: p.id }), queryFn: ({ signal }) => getHandover(p.id, signal), enabled: open })
  const change = useWorkMutation((run: () => Promise<unknown>) => run())
  return (
    <Card>
      <h2>{p.propertyName}{p.dutyCode ? `: ${words(p.dutyCode).toLowerCase()}` : ''}</h2>
      <p className="item__meta"><span className="badge badge--info">{words(p.status)}</span><span>{p.fromName} to {p.toName}</span><span>{formatDate(p.createdAtUtc)}</span></p>
      {p.note && <p>{p.note}</p>}
      {p.reason && <p>Returned: {p.reason}</p>}
      {change.isError && <Banner kind="danger" title="That was not saved"><p>{problemText(change.error, 'the handover')}</p></Banner>}
      <details onToggle={(e) => setOpen(e.currentTarget.open)}>
        <summary>What is in it</summary>
        {detail.data && <Items items={detail.data.data.items} />}
      </details>
      {p.canAnswer && (
        <div className="form-flow">
          <Button icon={Check} disabled={change.isPending} onClick={() => change.mutate(() => answerHandover(p.id, true))}>Accept</Button>
          <Field label="Or say why not" value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} />
          <Button icon={X} variant="secondary" disabled={change.isPending || reason.trim().length < 5} onClick={() => change.mutate(() => answerHandover(p.id, false, reason.trim()))}>Return it</Button>
        </div>
      )}
      {p.canWithdraw && <Button icon={Trash2} variant="secondary" disabled={change.isPending} onClick={() => change.mutate(() => withdrawHandover(p.id))}>Withdraw</Button>}
    </Card>
  )
}

function OfferCard() {
  const { owner } = useWorkspace()
  const options = useQuery({ queryKey: queryKeys.work(owner, 'handover-options'), queryFn: ({ signal }) => getHandoverOptions(signal) })
  const [f, setF] = useState({ propertyId: '', dutyCode: '', to: '', from: '', note: '' })
  const data = options.data?.data
  const people = data?.properties.find((p) => p.id === f.propertyId)?.people ?? []
  const preview = useQuery({
    queryKey: queryKeys.work(owner, 'handover-preview', { p: f.propertyId, d: f.dutyCode, f: f.from }),
    queryFn: ({ signal }) => previewHandover({ propertyId: f.propertyId, dutyCode: f.dutyCode || undefined, fromUserId: f.from || undefined }, signal),
    enabled: f.propertyId !== '',
  })
  const offer = useWorkMutation(() => offerHandover({ propertyId: f.propertyId, dutyCode: f.dutyCode || undefined, toUserId: f.to, fromUserId: f.from || undefined, note: f.note.trim() || undefined }))
  if (!data) return null
  const person = (p: { id: string; name: string }) => ({ value: p.id, label: p.name })
  return (
    <Card>
      <h2>Hand something over</h2>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); offer.mutate(undefined, { onSuccess: () => setF({ propertyId: '', dutyCode: '', to: '', from: '', note: '' }) }) }} noValidate>
        <SelectField label="Property" value={f.propertyId} emptyLabel="Choose a property" options={data.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={(propertyId) => setF({ ...f, propertyId, to: '', from: '' })} />
        <SelectField label="What" value={f.dutyCode} emptyLabel="The whole property" options={DUTIES.map((d) => ({ value: d, label: words(d) }))} onChange={(dutyCode) => setF({ ...f, dutyCode })} />
        {data.canOfferForOthers && <SelectField label="From" value={f.from} emptyLabel="Me" options={people.filter((p) => p.id !== data.meId).map(person)} onChange={(from) => setF({ ...f, from })} />}
        <SelectField label="To" value={f.to} emptyLabel="Choose a person" options={people.filter((p) => p.id !== (f.from || data.meId)).map(person)} onChange={(to) => setF({ ...f, to })} />
        <Field label="Note" value={f.note} maxLength={500} onChange={(e) => setF({ ...f, note: e.target.value })} />
        {preview.data && <><p><strong>This would hold</strong></p><Items items={preview.data.data} /></>}
        {offer.isError && <Banner kind="danger" title="That was not offered"><p>{problemText(offer.error, 'the handover')}</p></Banner>}
        <Button icon={Send} type="submit" disabled={offer.isPending || !f.propertyId || !f.to}>Offer</Button>
      </form>
    </Card>
  )
}
