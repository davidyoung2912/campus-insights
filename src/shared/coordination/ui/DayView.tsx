import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent, type ReactNode } from 'react'
import { acknowledgeDayEntry, addDayCheck, addDayEntry, finishDayEntry, getDayBoard, passDayEntry, removeDayCheck, tickDayCheck, type DayBase } from '../../api/coordinationEndpoints'
import type { DayBoard, DayEntryData } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Card } from '../../ui/Card'
import { Field, SelectField } from '../../ui/Field'
import { ArrowRight, Check, CheckCheck, Plus, Trash2 } from '../../ui/icons'
import { PageLoading } from '../../ui/Skeleton'
import { formatDate } from '../../widgets/logic/format'
import { coordinationProblem } from '../logic/coordination'
import { Picture } from '../../visual/ui/Picture'
import { useAskAboutMark } from '../../winston/useAskAboutMark'
import { tourDay } from '../logic/pictures'

type Act = (run: () => Promise<{ data: DayBoard }>) => void

/** The morning board for one property and the day book under it (DAY-01..05). The board is read from records; nothing is typed to make it. */
export function DayView({ base }: { base: DayBase }) {
  const client = useQueryClient()
  const [propertyId, setPropertyId] = useState('')
  const key = ['day', base, propertyId] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getDayBoard(base, propertyId || undefined, signal) })
  const onAsk = useAskAboutMark('The day')
  const change = useMutation({ mutationFn: (run: () => Promise<{ data: DayBoard }>) => run(), onSuccess: (r) => client.setQueryData(key, r) })
  if (query.isPending) return <PageLoading label="Loading the day" />
  if (query.isError) return <Banner kind="warning" title="The day could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>
  const b = query.data.data
  const act: Act = (run) => change.mutate(run)
  return (
    <>
      <SelectField label="Property" value={b.propertyId} options={b.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setPropertyId} />
      {change.isError && <p role="alert" className="field__error">{coordinationProblem(change.error)}</p>}
      <Picture id="day-tours" data={tourDay(b)} onAsk={base === '' ? onAsk : undefined} />
      <Card labelledBy="day-board-h">
        <h2 id="day-board-h">{formatDate(b.date)}</h2>
        <Group title={`Arrivals: ${b.arrivals.booked} booked, ${b.arrivals.arrived} arrived`} />
        <Group title="Tours" empty="None booked.">{b.tours.map((t) => <li key={t.time}>{t.time.slice(0, 5)}: {t.visitors === 1 ? '1 visitor' : `${t.visitors} visitors`}</li>)}</Group>
        <Group title="Urgent work" empty="Nothing urgent is open.">
          {b.urgent.map((w) => <li key={w.code}><strong>{w.code}</strong> {w.summary} <span className="muted">{w.priority.toLowerCase()}{w.vendorStatus ? `, vendor ${w.vendorStatus.toLowerCase()}` : ''}</span></li>)}
        </Group>
        <Group title="Vendor visits today" empty="None.">{b.visits.map((v) => <li key={v.workOrderCode}>{v.workOrderCode}: {v.window.toLowerCase()} <span className="muted">{v.status.toLowerCase()}</span></li>)}</Group>
        <Group title="Due" empty="Nothing is due.">{b.deadlines.map((d) => <li key={`${d.title}${d.dueDate}`}>{d.title} <span className={d.overdue ? 'badge badge--bad' : 'muted'}>{d.overdue ? 'Overdue' : 'Today'}</span></li>)}</Group>
        <Group title="Cover" empty="Nobody is away.">{b.cover.map((c) => <li key={c.awayName}>{c.coverName} covers {c.awayName} until {formatDate(c.until)}</li>)}</Group>
      </Card>
      <Card labelledBy="day-book-h">
        <h2 id="day-book-h">Day book</h2>
        {b.entries.length === 0 && <p className="muted">Nothing written.</p>}
        <section className="item-list" aria-label="Day book entries">
          <ul>{b.entries.map((e) => <Entry key={e.id} board={b} entry={e} base={base} busy={change.isPending} act={act} />)}</ul>
        </section>
        {b.canWrite && <NewEntry board={b} base={base} busy={change.isPending} act={act} />}
      </Card>
      <Card labelledBy="day-checks-h">
        <h2 id="day-checks-h">Checks</h2>
        {b.checks.length === 0 && <p className="muted">No recurring checks yet.</p>}
        <ul>
          {b.checks.map((c) => (
            <li key={c.id}>
              <label className="check-row">
                <input type="checkbox" checked={c.ticked} disabled={!b.canWrite || change.isPending} onChange={(e) => act(() => tickDayCheck(base, c.id, e.target.checked))} /> {c.title}
              </label>
              <span className="muted"> {c.cadence === 'DAILY' ? 'Daily' : 'Weekly'}, {c.dutyLabel}{c.tickedByName ? `, done by ${c.tickedByName}` : ''}</span>
              {c.missedDate && <span className="badge badge--bad">Missed {formatDate(c.missedDate)}</span>}
              {b.canWrite && <Button icon={Trash2} variant="tertiary" aria-label={`Remove: ${c.title}`} onClick={() => act(() => removeDayCheck(base, c.id))}>Remove</Button>}
            </li>
          ))}
        </ul>
        {b.canWrite && <NewCheck board={b} base={base} busy={change.isPending} act={act} />}
      </Card>
    </>
  )
}

function Group({ title, empty, children }: { title: string; empty?: string; children?: ReactNode[] }) {
  return (
    <section>
      <h3>{title}</h3>
      {children && (children.length === 0 ? <p className="muted">{empty}</p> : <ul>{children}</ul>)}
    </section>
  )
}

interface Editing { board: DayBoard; base: DayBase; busy: boolean; act: Act }

function Entry({ board, entry: e, base, busy, act }: Editing & { entry: DayEntryData }) {
  const [passing, setPassing] = useState(false)
  const [duty, setDuty] = useState(e.dutyCode)
  const [person, setPerson] = useState('')
  return (
    <li className="item">
      <p className="item__title">{e.unitCode ? `${e.unitCode}: ` : ''}{e.text}</p>
      <p className="item__meta">
        <span className="badge badge--info">{board.entryTypes.find((t) => t.code === e.type)?.label ?? e.type}</span>
        {e.done && <span className="badge badge--good">Done</span>}
        {e.overdue && <span className="badge badge--bad">Overdue</span>}
        <span>{e.dutyLabel}{e.toName ? `, ${e.toName}` : ''}</span>
        <span>Due {formatDate(e.dueDate)}</span>
        <span>From {e.byName}</span>
        {e.acknowledgedByName && <span>Acknowledged by {e.acknowledgedByName}</span>}
      </p>
      {board.canWrite && !e.done && (
        <div className="work-actions">
          {e.canAcknowledge && <Button icon={Check} disabled={busy} onClick={() => act(() => acknowledgeDayEntry(base, e.id))}>Acknowledge</Button>}
          <Button icon={CheckCheck} variant="secondary" disabled={busy} onClick={() => act(() => finishDayEntry(base, e.id))}>Done</Button>
          <Button icon={ArrowRight} variant="tertiary" aria-expanded={passing} onClick={() => setPassing(!passing)}>Pass on</Button>
        </div>
      )}
      {passing && !e.done && (
        <div className="form-flow">
          <SelectField label="To duty" value={duty} options={board.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={setDuty} />
          <SelectField label="To a person" value={person} emptyLabel="Whoever holds the duty" options={board.people.map((p) => ({ value: p.id, label: p.name }))} onChange={setPerson} />
          <Button icon={ArrowRight} disabled={busy} onClick={() => { act(() => passDayEntry(base, e.id, { dutyCode: duty, userId: person || undefined })); setPassing(false) }}>Pass</Button>
        </div>
      )}
    </li>
  )
}

function NewEntry({ board, base, busy, act }: Editing) {
  const [type, setType] = useState('NOTE')
  const [duty, setDuty] = useState('GENERAL')
  const [unit, setUnit] = useState('')
  const [text, setText] = useState('')
  const [due, setDue] = useState<string>(board.date)
  const submit = (e: FormEvent) => {
    e.preventDefault()
    act(async () => {
      const r = await addDayEntry(base, { propertyId: board.propertyId, type, dutyCode: duty, unitCode: unit.trim() || undefined, text: text.trim(), dueDate: due })
      setText('')
      setUnit('')
      return r
    })
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <SelectField label="Kind" value={type} options={board.entryTypes.map((t) => ({ value: t.code, label: t.label }))} onChange={setType} />
      <SelectField label="For" value={duty} options={board.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={setDuty} />
      <Field label="Unit" value={unit} maxLength={20} onChange={(e) => setUnit(e.target.value)} />
      <Field label="By" type="date" value={due} min={board.date} onChange={(e) => setDue(e.target.value)} />
      <Field label="What (no resident names)" value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
      <Button icon={Plus} type="submit" disabled={busy || !text.trim()}>Add</Button>
    </form>
  )
}

function NewCheck({ board, base, busy, act }: Editing) {
  const [title, setTitle] = useState('')
  const [cadence, setCadence] = useState('DAILY')
  const [duty, setDuty] = useState('GENERAL')
  const submit = (e: FormEvent) => {
    e.preventDefault()
    act(async () => {
      const r = await addDayCheck(base, { propertyId: board.propertyId, title: title.trim(), cadence, dutyCode: duty })
      setTitle('')
      return r
    })
  }
  return (
    <form className="form-flow" onSubmit={submit} noValidate>
      <Field label="New check" value={title} maxLength={120} onChange={(e) => setTitle(e.target.value)} />
      <SelectField label="How often" value={cadence} options={[{ value: 'DAILY', label: 'Daily' }, { value: 'WEEKLY', label: 'Weekly' }]} onChange={setCadence} />
      <SelectField label="Who" value={duty} options={board.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={setDuty} />
      <Button icon={Plus} type="submit" disabled={busy || !title.trim()}>Add check</Button>
    </form>
  )
}
