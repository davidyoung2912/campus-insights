import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { BillsData, PackingData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, Plus, Trash2, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { billArrowsPicture, billBarsPicture, packingRingPictures, packRowId, pointAt } from '../domain/residentLaterPictures'
import { amountProblem, groupPacking, netLine, parseAmount, transferLine } from '../domain/communityLife'
import { money } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { useAddBill, useBills, useClaimItem, useDeleteBill, usePacking, useReleaseItem } from '../hooks/useCommunityLife'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  packing: 'Who is bringing what',
  bills: 'Keep track of shared costs',
}

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

function NoHousehold() {
  return <Banner kind="info" title="No household yet"><p>No roommates are recorded for you yet. When they are, you will share this with them.</p></Banner>
}

function Packing({ d, busy, onClaim, onRelease }: { d: PackingData; busy: boolean; onClaim: (code: string) => void; onRelease: (code: string) => void }) {
  const ask = useHelpAboutPictures()
  if (!d.hasHousehold) return <NoHousehold />
  return (
    <>
      <Banner kind="info" title="One of each is enough"><p>{d.note} {d.claimed} of {d.items.length} items are claimed.</p></Banner>
      {packingRingPictures(d).map((p) => <Picture key={p.title} id={`living-packing-${p.title}`} data={p} points={[]} onAsk={ask} />)}
      {groupPacking(d.items).map((g) => (
        <Card key={g.group} labelledBy={`lv-pk-${g.group.replace(/\s+/g, '-')}`}>
          <h2 id={`lv-pk-${g.group.replace(/\s+/g, '-')}`}>{g.group}</h2>
          <ul className="living-checks">
            {g.items.map((i) => (
              <li key={i.code} id={packRowId(i.code)} className="living-check">
                <div className="living-check__head">
                  <strong>{i.label}</strong>
                  <span className={`badge badge--${i.mine ? 'good' : i.claimedBy ? 'info' : 'neutral'}`}>{i.claimedBy ? (i.mine ? 'You are bringing it' : `${i.claimedBy} is bringing it`) : 'Not claimed'}</span>
                </div>
                <div className="row">
                  {!i.claimedBy && <Button icon={Check} variant="secondary" disabled={busy} onClick={() => onClaim(i.code)}>I will bring it</Button>}
                  {i.mine && <Button icon={X} variant="tertiary" disabled={busy} onClick={() => onRelease(i.code)}>Release it</Button>}
                </div>
              </li>
            ))}
          </ul>
        </Card>
      ))}
    </>
  )
}

function BillForm({ d, busy, onAdd }: { d: BillsData; busy: boolean; onAdd: (x: { kind: string; amount: number; date?: string }) => void }) {
  const id = useId()
  const [kind, setKind] = useState(d.kinds[0]?.code ?? 'OTHER')
  const [amount, setAmount] = useState('')
  const [date, setDate] = useState('')
  const [touched, setTouched] = useState(false)
  const problem = amountProblem(amount, d.maxAmount)
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); const n = parseAmount(amount); if (!problem && n !== null) { onAdd({ kind, amount: n, date: date || undefined }); setAmount(''); setDate(''); setTouched(false) } }}>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-k`}>What was it for?</label></div>
        <select id={`${id}-k`} className="field__input" value={kind} onChange={(e) => setKind(e.target.value)}>{d.kinds.map((k) => <option key={k.code} value={k.code}>{k.label}</option>)}</select>
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-a`}>Amount you paid (dollars)</label></div>
        <input id={`${id}-a`} className="field__input" type="text" inputMode="decimal" autoComplete="off" value={amount} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-e`} onChange={(e) => setAmount(e.target.value)} />
        <p id={`${id}-e`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-d`}>Date (leave empty for today)</label></div>
        <input id={`${id}-d`} className="field__input" type="date" value={date} onChange={(e) => setDate(e.target.value)} />
      </div>
      <div className="row"><Button icon={Plus} type="submit" disabled={busy}>Add this bill</Button></div>
    </form>
  )
}

function Bills({ d, busy, onAdd, onDelete }: { d: BillsData; busy: boolean; onAdd: (x: { kind: string; amount: number; date?: string }) => void; onDelete: (id: string) => void }) {
  const ask = useHelpAboutPictures()
  if (!d.hasHousehold) return <NoHousehold />
  const arrows = billArrowsPicture(d)
  return (
    <>
      <Banner kind="info" title="Only for keeping track"><p>{d.note}</p></Banner>
      <Picture id="living-bills-settle" data={arrows} points={pointAt(arrows, 'watch', (m) => `${m.label}.`)} onAsk={ask} />
      <Picture id="living-bills-paid" data={billBarsPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-bl-h">
        <h2 id="lv-bl-h">Where everyone stands</h2>
        <p className="muted">{d.items.length === 0 ? 'No bills yet.' : `${money(d.total)} in bills, split equally.`}</p>
        <ul className="living-checks">
          {d.people.map((p) => (
            <li key={p.name} className="living-check">
              <div className="living-check__head"><strong>{p.name}</strong></div>
              <p>Paid {money(p.paid)}, share {money(p.share)}. {netLine(p)}</p>
            </li>
          ))}
        </ul>
        {d.settle.length > 0 && (
          <>
            <h3>To settle up</h3>
            <ul className="living-checks">{d.settle.map((t) => <li key={`${t.from}|${t.to}`} className="living-check">{transferLine(t)}</li>)}</ul>
          </>
        )}
      </Card>
      <Card labelledBy="lv-bll-h">
        <h2 id="lv-bll-h">Bills</h2>
        {d.items.length === 0 ? <p>Nobody has added a bill yet.</p> : (
          <ul className="living-checks">
            {d.items.map((b) => (
              <li key={b.id} className="living-check">
                <div className="living-check__head"><strong>{b.kindLabel}</strong><span>{money(b.amount)}</span></div>
                <p className="muted">Paid by {b.paidBy} on {longDate(b.date)}</p>
                {b.mine && <div className="row"><Button icon={Trash2} variant="tertiary" disabled={busy} onClick={() => onDelete(b.id)}>Remove this bill</Button></div>}
              </li>
            ))}
          </ul>
        )}
      </Card>
      <Card labelledBy="lv-bln-h"><h2 id="lv-bln-h">Add a bill you paid</h2><BillForm d={d} busy={busy} onAdd={onAdd} /></Card>
    </>
  )
}

/** The shared packing list and bill split (CL10b): both belong to the household, and the server works out every share. Nothing here moves money. */
export default function LivingShared({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const pk = usePacking(), claim = useClaimItem(), release = useReleaseItem()
  const bl = useBills(), add = useAddBill(), del = useDeleteBill()
  const q = page.key === 'packing' ? pk : bl
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = problemOf(page.key === 'packing' ? (claim.error ?? release.error) : (add.error ?? del.error))
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'packing' && <Packing d={pk.data!} busy={claim.isPending || release.isPending} onClaim={(code) => claim.mutate(code)} onRelease={(code) => release.mutate(code)} />}
      {page.key === 'bills' && <Bills d={bl.data!} busy={add.isPending || del.isPending} onAdd={(x) => add.mutate(x)} onDelete={(id) => del.mutate(id)} />}
    </LivePage>
  )
}
