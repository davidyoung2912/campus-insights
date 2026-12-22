import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { FamilyShareData, FamilySharingData, UpdateFamilyShareRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Ban, Save, Send, SlidersHorizontal, Users, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import {
  draftProblems, endsLine, isOpen, latestDay, PURPOSE_MAX, ROLE_CHOICES, sharedLine, STATUS_LABELS, topicsFor, type ShareRole,
} from '../domain/familyAccess'
import { longDate } from '../domain/livingNav'
import { useFamilyAccess, useInvite, useStopShare, useUpdateShare } from '../hooks/useFamilyAccess'

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

interface FormValues {
  relationshipCode: ShareRole
  email: string
  purpose: string
  topics: string[]
  lastDay: string
  endsAtMoveIn: boolean
}

/** One form for a new invitation and for changing an access; the person and their role are fixed when changing. */
function ShareForm({ d, share, busy, onSubmit, onCancel }: { d: FamilySharingData; share?: FamilyShareData; busy: boolean; onSubmit: (v: FormValues) => void; onCancel: () => void }) {
  const id = useId()
  const [v, setV] = useState<FormValues>({
    relationshipCode: (share?.relationshipCode as ShareRole | undefined) ?? 'SUPPORTER',
    email: '', purpose: share?.purpose ?? '', topics: [...(share?.topics ?? [])], lastDay: share?.lastDay ?? '', endsAtMoveIn: share?.endsAtMoveIn ?? false,
  })
  const [touched, setTouched] = useState(false)
  const set = (patch: Partial<FormValues>) => setV((x) => ({ ...x, ...patch }))
  const problems = touched ? draftProblems(v, !share) : {}
  const delegate = v.relationshipCode === 'DELEGATE'
  const offered = topicsFor(d.topics, v.relationshipCode)
  const submit = () => {
    setTouched(true)
    if (Object.keys(draftProblems(v, !share)).length > 0) return
    onSubmit({ ...v, topics: v.topics.filter((c) => offered.some((t) => t.code === c)), lastDay: v.endsAtMoveIn ? '' : v.lastDay })
  }
  const error = (field: 'email' | 'purpose' | 'lastDay') => problems[field] && <p id={`${id}-${field}-e`} className="field__error" role="alert">{problems[field]}</p>
  const describe = (field: 'email' | 'purpose' | 'lastDay') => (problems[field] ? { 'aria-invalid': true, 'aria-describedby': `${id}-${field}-e` } : {})
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); submit() }}>
      {!share && (
        <fieldset className="field">
          <legend>Who is it for?</legend>
          {ROLE_CHOICES.map((r) => (
            <label key={r.code} className="check">
              <input type="radio" name={`${id}-role`} checked={v.relationshipCode === r.code} onChange={() => set({ relationshipCode: r.code, endsAtMoveIn: false })} /> {r.label}: {r.text}
            </label>
          ))}
        </fieldset>
      )}
      {!share && (
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-email`}>Their email address</label></div>
          <input id={`${id}-email`} type="email" className="field__input" autoComplete="off" value={v.email} onChange={(e) => set({ email: e.target.value })} {...describe('email')} />
          {error('email')}
        </div>
      )}
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-purpose`}>Why are you sharing?</label></div>
        <input id={`${id}-purpose`} className="field__input" maxLength={PURPOSE_MAX} value={v.purpose} onChange={(e) => set({ purpose: e.target.value })} {...describe('purpose')} />
        {error('purpose')}
      </div>
      <fieldset className="field">
        <legend>What may they see? Nothing ticked shares nothing private.</legend>
        {offered.map((t) => (
          <label key={t.code} className="check">
            <input type="checkbox" checked={v.topics.includes(t.code)} onChange={(e) => set({ topics: e.target.checked ? [...v.topics, t.code] : v.topics.filter((c) => c !== t.code) })} />{' '}
            {t.label}: {t.explanation}
          </label>
        ))}
      </fieldset>
      {delegate && (
        <label className="check"><input type="checkbox" checked={v.endsAtMoveIn} onChange={(e) => set({ endsAtMoveIn: e.target.checked })} /> End after move-in day, {longDate(d.moveInDate)}</label>
      )}
      {!v.endsAtMoveIn && (
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-lastDay`}>Last day of access</label></div>
          <input id={`${id}-lastDay`} type="date" className="field__input" min={d.today} max={latestDay(d.today, delegate ? d.delegateMaxDays : d.supporterMaxDays)}
            value={v.lastDay} onChange={(e) => set({ lastDay: e.target.value })} {...describe('lastDay')} />
          {error('lastDay')}
        </div>
      )}
      <div className="row">
        <Button icon={share ? Save : Send} type="submit" disabled={busy}>{share ? 'Save changes' : 'Create invitation'}</Button>
        <Button icon={X} variant="secondary" onClick={onCancel}>Cancel</Button>
      </div>
    </form>
  )
}

/** Family access (FAM6): who the resident shares with, what and until when, and who has looked. */
export default function LivingFamilyAccess() {
  const query = useFamilyAccess()
  const invite = useInvite()
  const update = useUpdateShare()
  const stop = useStopShare()
  const [form, setForm] = useState<'new' | string | null>(null)
  const [confirm, setConfirm] = useState<FamilyShareData | null>(null)
  const d = query.data
  const header = <PageHeader title="Family access" subtext="Who helps, what they see and until when" icon={Users} back />
  if (!d) {
    return (
      <>
        {header}
        <div className="page">
          {query.isPending ? <PageLoading /> : <Banner kind="warning" title="Family access could not load"><p>{problemOf(query.error)}</p></Banner>}
        </div>
      </>
    )
  }
  const open = d.shares.filter(isOpen)
  const past = d.shares.filter((s) => !isOpen(s))
  const link = invite.data?.data.relativeLink
  const failure = problemOf(invite.error ?? update.error ?? stop.error)
  const show = (which: 'new' | string | null) => { invite.reset(); update.reset(); stop.reset(); setForm(which) }
  return (
    <>
      {header}
      <div className="page">
        <p className="muted">{d.note}</p>
        <div role="status" aria-live="polite">
          {link && <Banner kind="info" title="Invitation ready"><p>Nothing was sent. Pass this link on yourself: <a href={link}>{window.location.origin + link}</a>. It is shown only now.</p></Banner>}
        </div>
        {failure && <Banner kind="warning" title="Not saved"><p>{failure}</p></Banner>}
        <Card labelledBy="lv-fa-people">
          <h2 id="lv-fa-people">People you share with</h2>
          {open.length === 0 && <p>Nobody has access.</p>}
          <ul className="living-checks">
            {open.map((s) => (
              <li key={s.id} className="living-check">
                <div className="living-check__head"><strong>{s.person}</strong> <span className="muted">{s.relationshipName} · {STATUS_LABELS[s.status]}</span></div>
                <p>{sharedLine(s, d.topics)} {endsLine(s, d.moveInDate)}</p>
                {form === s.id ? (
                  <ShareForm d={d} share={s} busy={update.isPending} onCancel={() => show(null)}
                    onSubmit={(v) => update.mutate({ id: s.id, body: { topics: v.topics as UpdateFamilyShareRequest['topics'], purpose: v.purpose.trim(), lastDay: v.lastDay || null, endsAtMoveIn: v.endsAtMoveIn } }, { onSuccess: () => setForm(null) })} />
                ) : (
                  <div className="row">
                    {s.kind === 'RELATIONSHIP' && <Button icon={SlidersHorizontal} variant="secondary" onClick={() => show(s.id)}>Change</Button>}
                    <Button icon={Ban} variant="secondary" onClick={() => setConfirm(s)}>{s.kind === 'INVITATION' ? 'Withdraw' : 'Stop access'}</Button>
                  </div>
                )}
              </li>
            ))}
          </ul>
          {form === 'new' ? (
            <ShareForm d={d} busy={invite.isPending} onCancel={() => show(null)}
              onSubmit={(v) => invite.mutate({ ...v, email: v.email.trim(), purpose: v.purpose.trim(), lastDay: v.lastDay || null }, { onSuccess: () => setForm(null) })} />
          ) : (
            <div className="row"><Button icon={Send} onClick={() => show('new')}>Invite someone</Button></div>
          )}
        </Card>
        {past.length > 0 && (
          <details>
            <summary>Ended access ({past.length})</summary>
            <ul>{past.map((s) => <li key={s.id}>{s.person}, {s.relationshipName.toLowerCase()}: {STATUS_LABELS[s.status]?.toLowerCase()}</li>)}</ul>
          </details>
        )}
        <Card labelledBy="lv-fa-log">
          <h2 id="lv-fa-log">Who has looked</h2>
          {d.log.length === 0 ? <p>Nobody has opened anything yet.</p> : (
            <ul>{d.log.map((e) => <li key={`${e.person}-${e.occurredAtUtc}-${e.what}`}>{longDate(e.occurredAtUtc)}: {e.person} ({e.relationshipName.toLowerCase()}), {e.what.toLowerCase()}</li>)}</ul>
          )}
        </Card>
      </div>
      {confirm && (
        <Dialog title={confirm.kind === 'INVITATION' ? 'Withdraw invitation?' : 'Stop access?'} icon={Ban} onClose={() => setConfirm(null)} compact>
          <p>{confirm.kind === 'INVITATION' ? `The link sent to ${confirm.person} will stop working.` : `${confirm.person} is signed out and sees nothing more. To share again you need a new invitation.`}</p>
          <div className="row">
            <Button icon={Ban} disabled={stop.isPending} onClick={() => stop.mutate(confirm, { onSettled: () => setConfirm(null) })}>{confirm.kind === 'INVITATION' ? 'Withdraw' : 'Stop access'}</Button>
            <Button icon={X} variant="secondary" onClick={() => setConfirm(null)}>Keep it</Button>
          </div>
        </Dialog>
      )}
    </>
  )
}
