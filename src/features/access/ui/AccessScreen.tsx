import { useState } from 'react'
import type { AccessReviewItem, DelegationData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CircleUser, Send, Check, X, CircleStop, BadgeCheck, Ban } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { canAdministerAccess } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import {
  useAccessDomains, useAccessReview, useApproveRecipient, usePendingRecipients, useCancelDelegation, useDecideDelegation, useDelegations, usePeople, useRecordReview, useRequestDelegation, useRevokeDelegation,
} from '../hooks/useAccess'
import { delegationProblems, domainText, expiryInstant, flagText, statusView } from '../logic/accessModel'
import { changeProblem } from '../logic/problem'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { FamilyInvitations } from './FamilyInvitations'
import { VendorDirectory } from './VendorDirectory'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { delegationRiver, grantRiver } from '../logic/pictures'

const Badge = ({ tone, label }: { tone: string; label: string }) => <span className={`badge badge--${tone}`}>{label}</span>

/** Temporary access for a colleague, and for access administrators the approval queue, the access review and the access domains. */
export default function AccessScreen() {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const isAdmin = canAdministerAccess(permissions)
  const canRequest = permissions.includes('PORTFOLIO.READ')
  return (
    <>
      <PageHeader title="Access" subtext="Temporary access, review and domains" icon={CircleUser} back />
      <div className="page">
        <SectionedPage page="access" items={[
          { id: 'requests', title: 'Requests and delegations', icon: 'requests', node: <>{canRequest && <RequestForm />}<DelegationList isAdmin={isAdmin} /></> },
          ...(isAdmin ? [
            { id: 'review', title: 'Access review and approvals', icon: 'access' as const, node: <><RecipientApprovals /><FamilyInvitations /><VendorDirectory /><ReviewSection /></> },
            { id: 'domains', title: 'Access domains', icon: 'ownership' as const, bare: true, node: <DomainSection /> },
          ] : []),
        ]} />
      </div>
    </>
  )
}

function RequestForm() {
  const { filters } = useWorkspace()
  const people = usePeople(true)
  const request = useRequestDelegation()
  const [form, setForm] = useState({ delegate: '', scope: '', reason: '', expires: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const regions = filters?.regions ?? []
  const properties = filters?.properties ?? []
  const options = [
    ...regions.map((r) => ({ value: `REGION:${r.regionId}`, label: `Region: ${r.regionName}` })),
    ...properties.map((p) => ({ value: `PROPERTY:${p.propertyId}`, label: `Property: ${p.propertyName}` })),
  ]
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = delegationProblems(form, new Date().toISOString().slice(0, 10))
    setErrors(found)
    if (Object.keys(found).length) return
    const [scopeType, scopeId] = form.scope.split(':')
    request.mutate({ delegateUserId: form.delegate, scopeType, scopeId, reason: form.reason.trim(), expiresAtUtc: expiryInstant(form.expires) ?? undefined }, { onSuccess: () => setForm({ delegate: '', scope: '', reason: '', expires: '' }) })
  }
  return (
    <section aria-labelledby="req-heading" className="page__section">
      <h3 id="req-heading">Ask for temporary access for a colleague</h3>
      <p className="muted">You can pass on only what you can see yourself. An access administrator approves it, and it ends on the last day you give (at most 30 days).</p>
      <Card>
        <form className="form-flow" onSubmit={submit} noValidate>
          <SelectField label="Colleague" value={form.delegate} emptyLabel="Choose a colleague" options={(people.data?.data.items ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={(v) => setForm({ ...form, delegate: v })} {...(errors.delegate ? { error: errors.delegate } : {})} />
          <SelectField label="Region or property" value={form.scope} emptyLabel="Choose what to share" options={options} onChange={(v) => setForm({ ...form, scope: v })} {...(errors.scope ? { error: errors.scope } : {})} />
          <Field label="Reason" value={form.reason} maxLength={500} onChange={(e) => setForm({ ...form, reason: e.target.value })} {...(errors.reason ? { error: errors.reason } : {})} />
          <Field label="Last day" hint="YYYY-MM-DD" placeholder="YYYY-MM-DD" value={form.expires} onChange={(e) => setForm({ ...form, expires: e.target.value })} {...(errors.expires ? { error: errors.expires } : {})} />
          <Button icon={Send} type="submit" disabled={request.isPending}>{request.isPending ? 'Sending' : 'Send request'}</Button>
        </form>
        {request.isError && <Banner kind="danger" title="The request was not sent">{changeProblem(request.error)}</Banner>}
        {request.isSuccess && <Banner kind="success" title="Request sent. An access administrator will decide on it." />}
      </Card>
    </section>
  )
}

function DelegationList({ isAdmin }: { isAdmin: boolean }) {
  const onAskDelegation = useAskAboutMark('Temporary access')
  const q = useDelegations()
  const decide = useDecideDelegation()
  const cancel = useCancelDelegation()
  const revoke = useRevokeDelegation()
  const { user } = useWorkspace()
  const items: DelegationData[] = q.data?.data.items ?? []
  const mine = (d: DelegationData) => d.requestedByUserId === user?.userId
  const error = decide.error ?? cancel.error ?? revoke.error
  return (
    <section aria-labelledby="del-heading" className="page__section">
      <h3 id="del-heading">{isAdmin ? 'Temporary access requests' : 'Your temporary access requests'}</h3>
      {q.isError && <p role="alert">Requests could not be loaded.</p>}
      {q.isSuccess && items.length === 0 && <p>No requests yet.</p>}
      <Picture id="access-delegations" data={delegationRiver(items)} onAsk={onAskDelegation} />
      {items.length > 0 && (
        <ManagedTable
          sensitive
          tableId="access-delegations"
          title="Requests"
          headingLevel={3}
          columns={[
            { key: 'access', label: 'Access', dataType: 'TEXT' },
            { key: 'from', label: 'From', dataType: 'TEXT' },
            { key: 'to', label: 'To', dataType: 'TEXT' },
            { key: 'lastDay', label: 'Last day', dataType: 'DATE' },
            { key: 'state', label: 'State', dataType: 'STATUS' },
          ]}
          rows={items.map((d) => ({ id: d.delegationId, access: d.scopeName, from: d.requestedByName, to: d.delegateName, lastDay: d.expiresAtUtc ?? null, state: statusView(d.statusCode).label }))}
          rowKey={(r) => String(r.id)}
          renderCell={(col, r) => {
            const d = items.find((x) => x.delegationId === r.id)
            if (!d) return undefined
            if (col.key === 'access') return <>{d.scopeName}<br /><span className="muted">{d.reason}</span></>
            if (col.key === 'lastDay') return formatDate(d.expiresAtUtc)
            if (col.key === 'state') { const v = statusView(d.statusCode); return <><Badge tone={v.tone} label={v.label} />{d.decidedByName && <><br /><span className="muted">by {d.decidedByName}</span></>}</> }
            return undefined
          }}
          rowActions={{
            label: 'Action',
            render: (r) => {
              const d = items.find((x) => x.delegationId === r.id)
              if (!d) return null
              return (
                <>
                  {d.canDecide && (
                    <div className="row">
                      <Button icon={Check} disabled={decide.isPending} onClick={() => decide.mutate({ id: d.delegationId, approve: true })} aria-label={`Approve ${d.scopeName} for ${d.delegateName}`}>Approve</Button>
                      <Button icon={X} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ id: d.delegationId, approve: false })} aria-label={`Decline ${d.scopeName} for ${d.delegateName}`}>Decline</Button>
                    </div>
                  )}
                  {d.statusCode === 'REQUESTED' && mine(d) && <Button icon={X} variant="secondary" disabled={cancel.isPending} onClick={() => cancel.mutate(d.delegationId)} aria-label={`Cancel request for ${d.scopeName}`}>Cancel</Button>}
                  {d.canRevoke && <Button icon={CircleStop} variant="secondary" disabled={revoke.isPending} onClick={() => revoke.mutate(d.delegationId)} aria-label={`End access to ${d.scopeName} for ${d.delegateName}`}>End access</Button>}
                </>
              )
            },
          }}
        />
      )}
      {error && <Banner kind="danger" title="That change was not made">{changeProblem(error)}</Banner>}
    </section>
  )
}

function ReviewSection() {
  const onAsk = useAskAboutMark('Access review')
  const q = useAccessReview(true)
  const review = useRecordReview()
  const data = q.data?.data
  return (
    <section aria-labelledby="rev-heading" className="page__section">
      <h3 id="rev-heading">Access review</h3>
      <p className="muted">Every grant in force. Certify the ones that are still needed and revoke the rest. You cannot review your own access. Flagged grants come first.</p>
      {q.isError && <p role="alert">The review could not be loaded.</p>}
      {data && (
        <>
          <Picture id="access-grants" data={grantRiver(data.items)} onAsk={onAsk} />
          <Banner kind={data.flagged > 0 ? 'warning' : 'success'} title={data.flagged > 0 ? `${data.flagged} grant${data.flagged === 1 ? ' needs' : 's need'} a look` : 'No grant is flagged'} />
          <ManagedTable
            sensitive
            tableId="access-review"
            title="Grants in force"
            headingLevel={3}
            columns={[
              { key: 'person', label: 'Person', dataType: 'TEXT' },
              { key: 'scope', label: 'Scope', dataType: 'TEXT' },
              { key: 'granted', label: 'Granted', dataType: 'DATE' },
              { key: 'lastSignIn', label: 'Last sign-in', dataType: 'DATE' },
              { key: 'lastReview', label: 'Last review', dataType: 'TEXT' },
              { key: 'flags', label: 'Flags', dataType: 'TEXT' },
            ]}
            rows={data.items.map((g: AccessReviewItem) => ({
              id: g.grantId,
              person: g.userName,
              scope: `${g.grantType === 'DENY' ? 'Deny ' : ''}${g.scopeType.toLowerCase().replace('_', ' ')}: ${g.scopeName}`,
              granted: g.effectiveStartUtc,
              lastSignIn: g.lastLoginAtUtc ?? null,
              lastReview: g.lastReviewedAtUtc ? `${formatDate(g.lastReviewedAtUtc)}, ${g.lastDecision === 'CERTIFIED' ? 'certified' : 'revoked'}` : 'Not reviewed',
              flags: g.flags.length === 0 ? 'None' : g.flags.map(flagText).join('; '),
            }))}
            rowKey={(r) => String(r.id)}
            renderCell={(col, r) => {
              const g = data.items.find((x: AccessReviewItem) => x.grantId === r.id)
              if (!g) return undefined
              if (col.key === 'person') return <>{g.userName}<br /><span className="muted">{domainText(g.domainCode)}</span></>
              if (col.key === 'granted') return <>{formatDate(g.effectiveStartUtc)}{g.effectiveEndUtc ? <><br /><span className="muted">until {formatDate(g.effectiveEndUtc)}</span></> : null}</>
              if (col.key === 'lastSignIn') return g.lastLoginAtUtc ? formatDate(g.lastLoginAtUtc) : 'Never'
              if (col.key === 'flags') return g.flags.length === 0 ? 'None' : <ul className="plain">{g.flags.map((f) => <li key={f}>{flagText(f)}</li>)}</ul>
              return undefined
            }}
            rowActions={{
              label: 'Action',
              render: (r) => {
                const g = data.items.find((x: AccessReviewItem) => x.grantId === r.id)
                if (!g) return null
                return g.canReview ? (
                  <div className="row">
                    <Button icon={BadgeCheck} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ grantId: g.grantId, decision: 'CERTIFIED' })}>Certify {g.userName}: {g.scopeName}</Button>
                    <Button icon={Ban} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ grantId: g.grantId, decision: 'REVOKED' })}>Revoke {g.userName}: {g.scopeName}</Button>
                  </div>
                ) : <span className="muted">Your own access</span>
              },
            }}
          />
          {review.isError && <Banner kind="danger" title="The review was not recorded">{changeProblem(review.error)}</Banner>}
        </>
      )}
    </section>
  )
}

function DomainSection() {
  const q = useAccessDomains(true)
  return (
    <section aria-labelledby="dom-heading" className="page__section">
      <h3 id="dom-heading">Access domains</h3>
      <p className="muted">Employee, investor, university partner and platform administrator access are kept apart. A person belongs to one domain, holds only its roles and has only the permissions it allows.</p>
      {q.isError && <p role="alert">Domains could not be loaded.</p>}
      {q.data && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Access domains</caption>
            <thead><tr><th scope="col">Domain</th><th scope="col" className="num">People</th><th scope="col">Roles</th><th scope="col">Permissions allowed</th></tr></thead>
            <tbody>
              {q.data.data.items.map((d) => (
                <tr key={d.domainCode}>
                  <th scope="row">{domainText(d.domainCode)}</th><td className="num">{d.users}</td>
                  <td>{d.roles.join(', ') || 'None yet'}</td><td>{d.permissions.join(', ') || 'None'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      )}
    </section>
  )
}

function RecipientApprovals() {
  const q = usePendingRecipients(true)
  const approve = useApproveRecipient()
  const { user } = useWorkspace()
  const items = q.data?.data.items ?? []
  return (
    <section aria-labelledby="rcp-heading" className="page__section">
      <h3 id="rcp-heading">Report recipients waiting for approval</h3>
      <p className="muted">A report owner asked for these people to receive a scheduled report in the app. You cannot approve one you asked for, or one for yourself.</p>
      {q.isError && <p role="alert">The queue could not be loaded.</p>}
      {q.isSuccess && items.length === 0 && <p>Nothing is waiting.</p>}
      {items.length > 0 && (
        <ManagedTable
          sensitive
          tableId="access-recipients"
          title="Waiting recipients"
          headingLevel={3}
          columns={[
            { key: 'report', label: 'Report', dataType: 'TEXT' },
            { key: 'recipient', label: 'Recipient', dataType: 'TEXT' },
            { key: 'askedBy', label: 'Asked by', dataType: 'TEXT' },
            { key: 'asked', label: 'Asked', dataType: 'DATE' },
          ]}
          rows={items.map((r) => ({ id: r.recipientId, report: r.reportName, recipient: r.recipientName, askedBy: r.requestedByName, asked: r.requestedAtUtc }))}
          rowKey={(r) => String(r.id)}
          rowActions={{
            label: 'Action',
            render: (row) => {
              const r = items.find((x) => x.recipientId === row.id)
              if (!r) return null
              return r.canApprove ? <Button icon={Check} disabled={approve.isPending} onClick={() => approve.mutate(r.recipientId)}>Approve {r.recipientName} for {r.reportName}</Button> : <span className="muted">{r.recipientUserId === user?.userId ? 'This is you' : 'Someone else decides'}</span>
            },
          }}
        />
      )}
      {approve.isError && <Banner kind="danger" title="The approval was not recorded">{changeProblem(approve.error)}</Banner>}
    </section>
  )
}
