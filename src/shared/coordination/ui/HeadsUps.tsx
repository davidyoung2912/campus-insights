import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import type { TeamBase } from '../../api/coordinationEndpoints'
import { closeHeadsUp, listHeadsUps, raiseHeadsUp } from '../../api/earlyWarningEndpoints'
import type { HeadsUpBoard, HeadsUpData } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Card } from '../../ui/Card'
import { Field, SelectField } from '../../ui/Field'
import { CircleSlash, Check, Flag, ShieldCheck, Send } from '../../ui/icons'
import { PageLoading } from '../../ui/Skeleton'
import { formatDate } from '../../widgets/logic/format'
import { Picture } from '../../visual/ui/Picture'
import { coordinationProblem } from '../logic/coordination'
import { headsUpRail } from '../logic/pictures'

type Act = (run: () => Promise<{ data: HeadsUpBoard }>) => void

const OUTCOMES = [
  { code: 'HAPPENED', label: 'Happened', icon: Check },
  { code: 'PREVENTED', label: 'Prevented', icon: ShieldCheck },
  { code: 'DID_NOT_HAPPEN', label: 'Did not happen', icon: CircleSlash },
] as const

/** Anyone on staff can say something is about to go wrong, and close it with how it came out (EWS-07, EWS-08). */
export function HeadsUps({ base }: { base: TeamBase }) {
  const client = useQueryClient()
  const key = ['heads-ups', base] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => listHeadsUps(base, signal) })
  const change = useMutation({ mutationFn: (run: () => Promise<{ data: HeadsUpBoard }>) => run(), onSuccess: (r) => client.setQueryData(key, r) })
  const [raising, setRaising] = useState(false)
  if (query.isPending) return <PageLoading label="Loading heads-ups" />
  if (query.isError) return <Banner kind="warning" title="Heads-ups could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>
  const b = query.data.data
  const act: Act = (run) => change.mutate(run, { onSuccess: () => setRaising(false) })
  return (
    <Card labelledBy="heads-ups-h">
      <h2 id="heads-ups-h">Heads-ups</h2>
      <div className="work-actions"><Button icon={Flag} aria-expanded={raising} onClick={() => setRaising(!raising)}>Raise a heads-up</Button></div>
      {change.isError && <p role="alert" className="field__error">{coordinationProblem(change.error)}</p>}
      {raising && <NewHeadsUp board={b} base={base} busy={change.isPending} act={act} />}
      {b.items.length === 0 && <p className="muted">Nothing raised.</p>}
      {/* Campus Insights shows these beside its own horizon pictures, so only the team apps draw this one. */}
      {base && <Picture id="heads-ups" data={headsUpRail(b.items)} />}
      <section className="item-list" aria-label="Heads-ups">
        <ul>{b.items.map((h) => <Row key={h.id} item={h} base={base} busy={change.isPending} act={act} />)}</ul>
      </section>
    </Card>
  )
}

function Row({ item: h, base, busy, act }: { item: HeadsUpData; base: TeamBase; busy: boolean; act: Act }) {
  return (
    <li className="item" id={`heads-up-${h.id}`}>
      <p className="item__title">{h.text}</p>
      <p className="item__meta">
        {h.outcome && <span className="badge badge--info">{OUTCOMES.find((o) => o.code === h.outcome)?.label ?? h.outcome}</span>}
        <span>{h.propertyName}</span>
        <span>{h.dutyLabel}{h.ownerName ? `, ${h.ownerName}` : ', nobody named'}</span>
        <span>Expected {formatDate(h.expectedDate)}</span>
        <span>From {h.raisedByName}</span>
      </p>
      {h.canClose && (
        <div className="work-actions">
          {OUTCOMES.map((o) => <Button key={o.code} icon={o.icon} variant="secondary" disabled={busy} onClick={() => act(() => closeHeadsUp(base, h.id, o.code))}>{o.label}</Button>)}
        </div>
      )}
    </li>
  )
}

function NewHeadsUp({ board, base, busy, act }: { board: HeadsUpBoard; base: TeamBase; busy: boolean; act: Act }) {
  const [propertyId, setProperty] = useState(board.properties[0]?.id ?? '')
  const [duty, setDuty] = useState('GENERAL')
  const [text, setText] = useState('')
  const [expected, setExpected] = useState('')
  const submit = (e: FormEvent) => {
    e.preventDefault()
    act(() => raiseHeadsUp(base, { propertyId, dutyCode: duty, text: text.trim(), expectedDate: expected || undefined }))
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <SelectField label="Property" value={propertyId} options={board.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setProperty} />
      <SelectField label="About" value={duty} options={board.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={setDuty} />
      <Field label="What may happen (no resident names)" value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
      <Field label="Expected by" type="date" value={expected} onChange={(e) => setExpected(e.target.value)} />
      <Button icon={Send} type="submit" disabled={busy || text.trim().length < 10 || !expected}>Raise</Button>
    </form>
  )
}
