import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { getMeeting } from '../../../shared/api/decisionEndpoints'
import type { MeetingPackData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { LockedCommentary } from '../../../shared/coordination/ui/LockedCommentary'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CalendarDays, CalendarCheck, Archive, ArchiveRestore, Trash2, Plus, CalendarPlus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useCreatePack, useMeetingPacks, useRecordHeld, useUpdatePack } from '../hooks/useMeetings'
import { CADENCES, VIEWS, addItem, cadenceText, emptyPack, isIsoDate, packProblems, removeItem, setItem, viewText, type PackForm } from '../logic/meetingsModel'
import { changeProblem } from '../logic/problem'
import { MeetingMode } from './MeetingMode'
import { MeetingPeople } from './MeetingPeople'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { meetingDial } from '../logic/pictures'

const today = () => new Date().toISOString().slice(0, 10)

/** Recurring meeting packs: an agenda of in-app views, the next meeting and the meetings held. Opening an item takes you to the live view, so the numbers are always current. */
export default function MeetingsScreen() {
  const q = useMeetingPacks()
  const packs = q.data?.data.items ?? []
  const onAsk = useAskAboutMark('Meeting packs')
  return (
    <>
      <PageHeader title="Meeting packs" subtext="Recurring agendas of live views" icon={CalendarDays} back />
      <div className="page">
        {q.isError && <p role="alert">Meeting packs could not be loaded.</p>}
        {q.isSuccess && packs.length === 0 && <p>No meeting packs yet. Create one below.</p>}
        <Picture id="meetings-next" data={meetingDial(packs)} onAsk={onAsk} />
        {packs.map((p) => <PackCard key={p.packId} pack={p} />)}
        <LockedCommentary />
        <NewPack />
      </div>
    </>
  )
}

function PackCard({ pack }: { pack: MeetingPackData }) {
  const held = useRecordHeld()
  const update = useUpdatePack()
  const [date, setDate] = useState('')
  const [notes, setNotes] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const [absent, setAbsent] = useState<string[]>([])
  const retire = () => update.mutate({ id: pack.packId, body: { title: pack.title, cadenceCode: pack.cadenceCode, nextMeetingDate: pack.nextMeetingDate, isActive: !pack.isActive, items: pack.items.map((i) => ({ title: i.title, viewRoute: i.viewRoute ?? undefined, reportId: i.reportId ?? undefined })) } })
  return (
    <section aria-label={pack.title} className="page__section">
      <Card>
        <h2>{pack.title}</h2>
        <p className="muted">{cadenceText(pack.cadenceCode)}. {pack.isActive ? `Next meeting ${formatDate(pack.nextMeetingDate)}.` : 'Retired.'}</p>
        <ol>{pack.items.map((i) => <li key={i.position}>{i.viewRoute ? <Link to={i.viewRoute}>{i.title}</Link> : i.title}{i.viewRoute ? <span className="muted"> {viewText(i.viewRoute)}</span> : null}</li>)}</ol>
        <MeetingPeople packId={pack.packId} title={pack.title} />
        {pack.isActive && pack.canRun !== false && <MeetingMode pack={pack} />}
        {pack.isActive && pack.canRun !== false && (
          <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (!isIsoDate(date) || date > today()) { setProblem('Use the date the meeting was held (YYYY-MM-DD), today or earlier.'); return } setProblem(null); held.mutate({ id: pack.packId, heldOn: date, notes: notes.trim() || undefined, absentIds: absent }, { onSuccess: () => { setDate(''); setNotes(''); setAbsent([]) } }) }} noValidate>
            <Field label={`Date held for ${pack.title}`} placeholder="YYYY-MM-DD" value={date} onChange={(e) => setDate(e.target.value)} {...(problem ? { error: problem } : {})} />
            <Field label={`Notes for ${pack.title}`} maxLength={1000} value={notes} onChange={(e) => setNotes(e.target.value)} />
            <Absentees packId={pack.packId} absent={absent} onChange={setAbsent} />
            <div className="row">
              <Button icon={CalendarCheck} type="submit" disabled={held.isPending}>Record meeting held</Button>
              {pack.isOwner !== false && <Button icon={Archive} variant="secondary" disabled={update.isPending} onClick={retire}>Retire pack</Button>}
            </div>
          </form>
        )}
        {!pack.isActive && pack.isOwner !== false && <Button icon={ArchiveRestore} variant="secondary" disabled={update.isPending} onClick={retire}>Restore pack</Button>}
        {(held.isError || update.isError) && <Banner kind="danger" title="That was not saved">{changeProblem(held.error ?? update.error)}</Banner>}
        {pack.held.length > 0 && (
          <>
            <h3>Meetings held</h3>
            <ul className="plain">{pack.held.map((h) => <li key={`${h.heldOn}-${h.heldByName}`}>{formatDate(h.heldOn)}, {h.heldByName}{h.notes ? `: ${h.notes}` : ''}</li>)}</ul>
          </>
        )}
      </Card>
    </section>
  )
}

/** Who was not there, so they are told what touches their work. Read only when the meeting has attendees. */
function Absentees({ packId, absent, onChange }: { packId: string; absent: string[]; onChange: (ids: string[]) => void }) {
  const q = useQuery({ queryKey: ['meeting', packId], queryFn: ({ signal }) => getMeeting(packId, signal) })
  const people = q.data?.data.attendees ?? []
  if (people.length === 0) return null
  return (
    <fieldset>
      <legend>Who was absent</legend>
      {people.map((p) => <label key={p.id} className="check-row"><input type="checkbox" checked={absent.includes(p.id)} onChange={(e) => onChange(e.target.checked ? [...absent, p.id] : absent.filter((x) => x !== p.id))} /> {p.name}</label>)}
    </fieldset>
  )
}

function NewPack() {
  const create = useCreatePack()
  const [f, setF] = useState<PackForm>(emptyPack())
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = packProblems(f, today())
    setErrors(found)
    if (Object.keys(found).length) return
    create.mutate({ title: f.title.trim(), cadenceCode: f.cadence, nextMeetingDate: f.next, items: f.items.map((i) => ({ title: i.title.trim(), viewRoute: i.route })) }, { onSuccess: () => setF(emptyPack()) })
  }
  return (
    <section aria-labelledby="newpack-h" className="page__section">
      <h2 id="newpack-h">New meeting pack</h2>
      <Card>
        <form className="form-flow" onSubmit={submit} noValidate>
          <Field label="Title" maxLength={160} value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} {...(errors.title ? { error: errors.title } : {})} />
          <SelectField label="Repeats" value={f.cadence} options={CADENCES.map((c) => ({ value: c.value, label: c.label }))} onChange={(v) => setF({ ...f, cadence: v })} />
          <Field label="Next meeting" placeholder="YYYY-MM-DD" value={f.next} onChange={(e) => setF({ ...f, next: e.target.value })} {...(errors.next ? { error: errors.next } : {})} />
          <fieldset>
            <legend>Agenda</legend>
            {f.items.map((it, i) => (
              <div key={i} className="button-row">
                <Field label={`Item ${i + 1} title`} maxLength={160} value={it.title} onChange={(e) => setF({ ...f, items: setItem(f.items, i, { title: e.target.value }) })} />
                <SelectField label={`Item ${i + 1} view`} value={it.route} emptyLabel="Choose a view" options={VIEWS.map((v) => ({ value: v.value, label: v.label }))} onChange={(v) => setF({ ...f, items: setItem(f.items, i, { route: v }) })} />
                <Button icon={Trash2} variant="tertiary" disabled={f.items.length <= 1} onClick={() => setF({ ...f, items: removeItem(f.items, i) })}>Remove item {i + 1}</Button>
              </div>
            ))}
            {errors.items && <p role="alert">{errors.items}</p>}
            <Button icon={Plus} variant="secondary" onClick={() => setF({ ...f, items: addItem(f.items) })}>Add an item</Button>
          </fieldset>
          <Button icon={CalendarPlus} type="submit" disabled={create.isPending}>{create.isPending ? 'Saving' : 'Create pack'}</Button>
        </form>
        {create.isError && <Banner kind="danger" title="The pack was not created">{changeProblem(create.error)}</Banner>}
      </Card>
    </section>
  )
}
