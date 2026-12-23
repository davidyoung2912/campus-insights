import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { shareOpenedPicture, shareSpanPicture } from '../domain/leasingPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { isApiError } from '../../../shared/api/errors'
import type { OwnerShare, ProspectShareList } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, RefreshCw, Save, Share2 } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { MAX_NOTES, shareSchema, type ShareValues } from '../domain/leasingSupport'
import { useConfirmFamily, useCreateShare, useLeasingShares, useRevokeAllShares, useRevokeShare, useShareNotes } from '../hooks/useLeasingSupport'

const day = (iso: string) => formatDay(iso.slice(0, 10))

function Failed({ error }: { error: unknown }) {
  return error ? <p role="alert" className="field__error">{isApiError(error) && error.code !== 'invalid' ? error.message : 'That did not work and nothing was saved. Check what you entered.'}</p> : null
}

function ShareCard({ share }: { share: OwnerShare }) {
  const revoke = useRevokeShare()
  const notes = useShareNotes()
  const family = useConfirmFamily()
  const [text, setText] = useState(share.tourNotes ?? '')
  const [isFamily, setFamily] = useState(false)
  const active = share.status === 'ACTIVE'
  return (
    <Card labelledBy={`sh-${share.id}`}>
      <div className="family-doc__head">
        <h2 id={`sh-${share.id}`}>{share.supporterEmail}</h2>
        <span className={`family-badge family-badge--${active ? 'good' : 'neutral'}`}>{share.statusLabel}</span>
      </div>
      <p>{share.scope.join(', ')}. {active ? 'Ends' : 'Ended'} {day(share.expiresAtUtc)}.</p>
      {share.places.length > 0 && <p className="muted">{share.places.join(', ')}</p>}
      {share.tourLabel && <p className="muted">Tour: {share.tourLabel}</p>}
      <p className="muted">{share.openedOn.length === 0 ? 'Not opened yet.' : `Opened on ${share.openedOn.map(formatDay).join(', ')}.`}</p>
      {active && (
        <>
          <div className="form-flow">
            <Field label="Your notes after a tour (they see these)" maxLength={MAX_NOTES} value={text} onChange={(e) => setText(e.target.value)} />
            <Button icon={Save} variant="secondary" disabled={notes.isPending} onClick={() => notes.mutate({ shareId: share.id, notes: text })}>Save notes</Button>
            {notes.isSuccess && <p role="status">Saved.</p>}
          </div>
          <h3>Campus Family</h3>
          <p>{share.family.statusLabel}. {share.family.note}{share.family.reference ? ` Reference ${share.family.reference}.` : ''}</p>
          {share.family.status === 'NOT_CONFIRMED' && (
            <>
              <label className="choice"><input type="checkbox" checked={isFamily} onChange={() => setFamily(!isFamily)} /><span>This person is my family</span></label>
              <p><Button icon={Check} variant="secondary" disabled={!isFamily || family.isPending} onClick={() => family.mutate(share.id)}>Confirm</Button></p>
            </>
          )}
          <p><Button icon={Ban} variant="secondary" disabled={revoke.isPending} onClick={() => revoke.mutate(share.id)}>Stop sharing</Button></p>
          <Failed error={revoke.error ?? notes.error ?? family.error} />
        </>
      )}
    </Card>
  )
}

function NewShare({ d }: { d: ProspectShareList }) {
  const create = useCreateShare()
  const [places, setPlaces] = useState<string[]>([])
  const { register, handleSubmit, setValue, control, reset, formState: { errors } } = useForm<ShareValues>({
    resolver: zodResolver(shareSchema),
    defaultValues: { supporterEmail: '', days: d.defaultDays, includeNotes: false, includePlanLinks: true, allowCallbackLink: false, tourReference: '', tourNotes: '' },
  })
  const tour = useWatch({ control, name: 'tourReference' })
  const problems = [errors.supporterEmail?.message, errors.days?.message].filter((x): x is string => !!x)
  const send = (v: ShareValues) => create.mutate(
    { supporterEmail: v.supporterEmail, days: Number(v.days), propertyIds: places, includeNotes: v.includeNotes, includePlanLinks: v.includePlanLinks, tourReference: v.tourReference || null, tourNotes: v.tourNotes || null, allowCallbackLink: v.allowCallbackLink },
    { onSuccess: () => { reset(); setPlaces([]) } })
  return (
    <Card labelledBy="sh-new-h">
      <h2 id="sh-new-h">Share with a supporter</h2>
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate className="form-flow">
        <ErrorSummary title="Please fix the following" errors={problems} />
        <Field label="Their supporter account email" type="email" autoComplete="off" error={errors.supporterEmail?.message} {...register('supporterEmail')} />
        <fieldset>
          <legend>Saved places to share</legend>
          {d.places.length === 0 && <p className="muted">Save a place first.</p>}
          {d.places.map((p) => (
            <label key={p.id} className="choice"><input type="checkbox" checked={places.includes(p.id)} onChange={() => setPlaces(places.includes(p.id) ? places.filter((x) => x !== p.id) : [...places, p.id])} /><span>{p.label}</span></label>
          ))}
        </fieldset>
        <label className="choice"><input type="checkbox" {...register('includeNotes')} /><span>Include my labels and notes on those places</span></label>
        <label className="choice"><input type="checkbox" {...register('includePlanLinks')} /><span>Include floor plan names</span></label>
        {d.tours.length > 0 && <SelectField label="A tour to share (optional)" value={tour} emptyLabel="None" options={d.tours.map((t) => ({ value: t.id, label: t.label }))} onChange={(v) => setValue('tourReference', v)} />}
        <Field label="Your notes (optional)" maxLength={MAX_NOTES} error={errors.tourNotes?.message} {...register('tourNotes')} />
        <label className="choice"><input type="checkbox" {...register('allowCallbackLink')} /><span>Let their callback requests be linked to this share</span></label>
        <Field label="Days it lasts" type="number" min={1} max={d.maxDays} error={errors.days?.message} {...register('days')} />
        <Button icon={Share2} type="submit" disabled={create.isPending}>{create.isPending ? 'Sharing…' : 'Share'}</Button>
        <Failed error={create.error} />
      </form>
    </Card>
  )
}

/** The prospect's side of family sharing: what is shared, with whom, and how to stop it. */
export function LeasingSharePage() {
  const q = useLeasingShares()
  const revokeAll = useRevokeAllShares()
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="Your shares could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>The server could not be reached. Nothing was changed.</p>
      </Banner>
    )
  const d = q.data.data
  return (
    <>
      <p>{d.note}</p>
      {d.shares.length > 0 && <Picture id="leasing-share-span" data={shareSpanPicture(d)} points={[]} onAsk={ask} />}
      <Picture id="leasing-share-opened" data={shareOpenedPicture(d)} points={[]} onAsk={ask} />
      {d.shares.map((s) => <ShareCard key={s.id} share={s} />)}
      {d.shares.some((s) => s.status === 'ACTIVE') && <p><Button icon={Ban} variant="secondary" disabled={revokeAll.isPending} onClick={() => revokeAll.mutate(undefined)}>Stop all sharing</Button></p>}
      {d.shares.filter((s) => s.status === 'ACTIVE').length < d.maxActive && <NewShare d={d} />}
      {d.callbacks.length > 0 && (
        <Card labelledBy="sh-cb-h">
          <h2 id="sh-cb-h">Callbacks your supporter linked to you</h2>
          <ul className="family-tasks">{d.callbacks.map((c) => <li key={c.id} className="family-task"><div><strong>{c.topicLabel}, {c.propertyName}</strong><p className="muted">{day(c.createdAtUtc)}</p></div></li>)}</ul>
        </Card>
      )}
    </>
  )
}
