import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { feeRowId, feeSplitPicture, partyRowId, partyTilesPicture, signerRowId, signerTilesPicture, TRANSITION_FLOW } from '../domain/leasingApplicantPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { Banknote, Check, CircleSlash, Copy, Send, Trash2 } from '../../../shared/ui/icons'
import { formatDay } from '../domain/familyTasks'
import { FEE_STATE_LABEL, inviteSchema, money, signatureTone, type InviteValues } from '../domain/leasingApplication'
import { useInviteParty, usePayFee, useRemoveParty, useSign } from '../hooks/useLeasingApplication'
import type { ApplicantWorkspace, ApplicationSignatureData } from '../../../shared/api/types'
import { Failed, Workspace } from './LeasingApplication'

const day = (iso: string) => formatDay(iso.slice(0, 10))

function InviteForm({ d }: { d: ApplicantWorkspace }) {
  const invite = useInviteParty()
  const [copied, setCopied] = useState(false)
  const { register, handleSubmit, setValue, control, reset, formState: { errors } } = useForm<InviteValues>({ resolver: zodResolver(inviteSchema), defaultValues: { kind: '', email: '' } })
  const kind = useWatch({ control, name: 'kind' })
  const problems = [errors.kind?.message, errors.email?.message].filter((x): x is string => !!x)
  const link = invite.data ? `${window.location.origin}${invite.data.data.path}` : ''
  const send = (v: InviteValues) => invite.mutate(v, { onSuccess: () => { reset(); setCopied(false) } })
  return (
    <Card labelledBy="la-inv-h">
      <h2 id="la-inv-h">Invite someone</h2>
      {d.canInvite.length === 0 ? <p className="muted">There is nobody more to invite on this application.</p> : (
        <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate className="form-flow">
          <ErrorSummary title="Please fix the following" errors={problems} />
          <SelectField label="Who are you inviting?" value={kind} emptyLabel="Choose…" options={d.canInvite.map((c) => ({ value: c.code, label: c.label }))} onChange={(v) => setValue('kind', v)} />
          <Field label="Their email address" type="email" autoComplete="off" hint="Their own address. They make their own account and never see your details." error={errors.email?.message} {...register('email')} />
          <Button icon={Send} type="submit" disabled={invite.isPending}>{invite.isPending ? 'Making the link…' : 'Make an invitation'}</Button>
        </form>
      )}
      <Failed error={invite.error} />
      {link && (
        <Banner kind="info" title="Pass this link on yourself">
          <p>Nothing was sent; this is a demonstration. The link is shown once and works for 14 days.</p>
          <p><a href={invite.data!.data.path}>{link}</a></p>
          <Button icon={Copy} variant="secondary" onClick={() => void navigator.clipboard.writeText(link).then(() => setCopied(true))}>Copy link</Button>
          {copied && <p role="status">Copied.</p>}
        </Banner>
      )}
    </Card>
  )
}

export function ApplicationInvitationsPage() {
  const remove = useRemoveParty()
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
          {d.parties.length > 0 && <Picture id="leasing-parties" data={partyTilesPicture(d.parties)} points={[]} onAsk={ask} />}
          <Card labelledBy="la-party-h">
            <h2 id="la-party-h">On this application</h2>
            {d.parties.length === 0 ? <p className="muted">Only you so far.</p> : (
              <ul className="family-tasks">
                {d.parties.map((p) => (
                  <li key={p.id} id={partyRowId(p.id)} className="family-task">
                    <div>
                      <strong>{p.kindLabel}</strong>
                      <p className="muted">{p.email}. {p.progress}</p>
                    </div>
                    <div className="family-task__when">
                      <span className={`family-badge family-badge--${p.status === 'ACCEPTED' ? 'good' : 'warn'}`}>{p.status === 'ACCEPTED' ? 'Joined' : p.status === 'PENDING' ? 'Invited' : 'Expired'}</span>
                      {p.canRemove && <Button icon={Trash2} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(p.id)}>{p.status === 'ACCEPTED' ? 'Remove' : 'Withdraw'}</Button>}
                    </div>
                  </li>
                ))}
              </ul>
            )}
            <p className="muted">You see whether each person has finished, never their documents or details.</p>
            <Failed error={remove.error} />
          </Card>
          <InviteForm d={d} />
        </>
      )}
    </Workspace>
  )
}

export function ApplicationFeesPage() {
  const pay = usePayFee()
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
        {d.fees.length > 0 && <Picture id="leasing-fees" data={feeSplitPicture(d.fees)} points={[]} onAsk={ask} />}
        <Card labelledBy="la-fee-h">
          <h2 id="la-fee-h">Fees and deposit</h2>
          {d.fees.length === 0 ? <p className="muted">This property publishes no fee or deposit.</p> : (
            <ul className="family-tasks">
              {d.fees.map((f) => (
                <li key={f.code} id={feeRowId(f.code)} className="family-task">
                  <div>
                    <strong>{f.title}: {money(f.amount, f.currency)}</strong>
                    <p className="muted">{f.detail}</p>
                    {f.reference && f.paidAtUtc && <p className="muted">Paid {day(f.paidAtUtc)}, reference {f.reference}.</p>}
                  </div>
                  <div className="family-task__when">
                    <span className={`family-badge family-badge--${f.state === 'PAID' ? 'good' : f.state === 'DUE' ? 'warn' : 'neutral'}`}>{FEE_STATE_LABEL[f.state] ?? f.state}</span>
                    {f.state === 'DUE' && <Button icon={Banknote} disabled={pay.isPending} onClick={() => pay.mutate(f.code)}>Pay (simulated)</Button>}
                  </div>
                </li>
              ))}
            </ul>
          )}
          <p className="muted">This stands in for a payment service. Nothing is charged and no card or bank detail is asked for.</p>
          <Failed error={pay.error} />
        </Card>
        </>
      )}
    </Workspace>
  )
}

export function SignatureList({ signatures }: { signatures: readonly ApplicationSignatureData[] }) {
  return (
    <ul className="family-tasks">
      {signatures.map((s, i) => (
        <li key={`${s.signer}-${i}`} id={signerRowId(i)} className="family-task">
          <div>
            <strong>{s.signer}</strong>
            {s.reference && s.observedAtUtc && <p className="muted">Reference {s.reference}, reported {day(s.observedAtUtc)}.</p>}
          </div>
          <span className={`family-badge family-badge--${signatureTone(s.status)}`}>{s.statusLabel}</span>
        </li>
      ))}
    </ul>
  )
}

export function SignButtons({ pending, onSign }: { pending: boolean; onSign: (outcome: string) => void }) {
  return (
    <>
      <h3>Simulated signature service</h3>
      <p className="button-row">
        <Button icon={Check} disabled={pending} onClick={() => onSign('SIGNED')}>Report: signed</Button>
        <Button icon={CircleSlash} variant="secondary" disabled={pending} onClick={() => onSign('DECLINED')}>Report: declined</Button>
      </p>
    </>
  )
}

export function ApplicationSignaturePage() {
  const sign = useSign()
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
        {d.signatures.length > 0 && <Picture id="leasing-signers" data={signerTilesPicture(d.signatures)} points={[]} onAsk={ask} />}
        <Card labelledBy="la-sign-h">
          <h2 id="la-sign-h">Signatures</h2>
          {d.stage !== 'LEASE_PREPARATION' && d.stage !== 'LEASE_EXECUTED' && <p className="muted">Signing opens when the application system says the lease is being prepared.</p>}
          <SignatureList signatures={d.signatures} />
          {d.canSign && <SignButtons pending={sign.isPending} onSign={(o) => sign.mutate(o)} />}
          {d.leaseBlocked && <p role="status">The lease cannot be completed yet. {d.leaseBlocked}</p>}
          <p className="muted">Only the status is kept. No document or signature is held here.</p>
          <Failed error={sign.error} />
        </Card>
        </>
      )}
    </Workspace>
  )
}

export function ApplicationTransitionPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
        <Picture id="leasing-transition" data={TRANSITION_FLOW} points={[]} onAsk={ask} />
        {!d.transition ? (
        <Banner kind="info" title="Not yet"><p>Your Campus Living invitation appears here once the application system reports a signed lease. {d.leaseBlocked}</p></Banner>
      ) : (
        <Card labelledBy="la-live-h">
          <h2 id="la-live-h">Your Campus Living invitation</h2>
          <dl className="constituent-facts">
            <div><dt>Code</dt><dd>{d.transition.code}</dd></div>
            <div><dt>Property</dt><dd>{d.transition.propertyName}</dd></div>
            <div><dt>Issued</dt><dd>{day(d.transition.issuedAtUtc)}</dd></div>
          </dl>
          <h3>What goes with it</h3>
          <ul>{d.transition.carries.map((c) => <li key={c}>{c}</li>)}</ul>
          <h3>What happens next</h3>
          <ul>{d.transition.nextSteps.map((c) => <li key={c}>{c}</li>)}</ul>
        </Card>
      )}
        </>
      )}
    </Workspace>
  )
}
