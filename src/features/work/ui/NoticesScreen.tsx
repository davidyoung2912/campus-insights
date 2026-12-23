import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { addCover, cancelCover, getCommSettings, getCover, getCoverSummary, saveCommSettings, unmuteSubject } from '../../../shared/api/inboxEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CommSettings, CoverData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Bell, CalendarPlus, Save, Settings, Trash2 } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { inAppRoute } from '../logic/inbox'
import { ALL_KINDS, DIRECT_KINDS, MODE_CHOICES, SLACK, minutesToTime, modesOf, muteRoute, settingsRequest, timeToMinutes } from '../logic/noticeSettings'
import { problemText } from '../logic/problemText'
import { QueryGate } from './WorkParts'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { coverDial, quietDial } from '../logic/noticePictures'

/** A person's own notice choices, quiet hours and mutes, and who covers for them while away. */
export default function NoticesScreen() {
  const { owner } = useWorkspace()
  const settings = useQuery({ queryKey: queryKeys.work(owner, 'comm-settings'), queryFn: ({ signal }) => getCommSettings(signal) })
  const cover = useQuery({ queryKey: queryKeys.work(owner, 'cover'), queryFn: ({ signal }) => getCover(signal) })
  return (
    <>
      <PageHeader title="Notices and cover" subtext="What reaches you, and who stands in" back icon={Bell} />
      <div className="page">
        <QueryGate query={cover} label="your cover" />
        {cover.data && <CoverCards data={cover.data.data} />}
        <QueryGate query={settings} label="your choices" />
        {settings.data && <ChoiceCards data={settings.data.data} />}
      </div>
    </>
  )
}

function CoverCards({ data }: { data: CoverData }) {
  const onAsk = useAskAboutMark('Cover while away')
  const [person, setPerson] = useState('')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const add = useWorkMutation(() => addCover({ coverUserId: person, startDate: start, endDate: end }))
  const cancel = useWorkMutation((id: string) => cancelCover(id))
  const [summaryFor, setSummaryFor] = useState('')
  const ready = person !== '' && start !== '' && end !== ''
  return (
    <Card>
      <h2 className="chart__title">Cover while away</h2>
      <p className="muted">Only people who can already see your properties can cover.</p>
      {data.coveringFor.map((c) => <p key={`${c.name}:${c.endDate}`}>You are covering for <strong>{c.name}</strong> until {c.endDate}.</p>)}
      <Picture id="notice-cover" data={coverDial(data.absences)} onAsk={onAsk} />
      {data.absences.length > 0 && (
        <section className="item-list">
          <ul>
            {data.absences.map((a) => (
              <li className="item" key={a.absenceId}>
                <p className="item__title">{a.coverName}</p>
                <p className="item__meta"><span>{a.startDate} to {a.endDate}</span>{a.cancelled && <span className="badge badge--neutral">Cancelled</span>}</p>
                <div className="work-actions">
                  {!a.cancelled && <Button icon={Trash2} variant="secondary" disabled={cancel.isPending} aria-label={`Cancel cover by ${a.coverName} from ${a.startDate}`} onClick={() => cancel.mutate(a.absenceId)}>Cancel</Button>}
                  <Button icon={Bell} variant="secondary" aria-expanded={summaryFor === a.absenceId} aria-label={`What went to ${a.coverName}`} onClick={() => setSummaryFor(summaryFor === a.absenceId ? '' : a.absenceId)}>What went to cover</Button>
                </div>
                {summaryFor === a.absenceId && <Covered absenceId={a.absenceId} />}
              </li>
            ))}
          </ul>
        </section>
      )}
      {cancel.isError && <Banner kind="danger" title="Not cancelled"><p>{problemText(cancel.error, 'the change')}</p></Banner>}
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (ready) add.mutate(undefined, { onSuccess: () => { setPerson(''); setStart(''); setEnd('') } }) }}>
        <SelectField label="Cover person" value={person} emptyLabel="Choose…" options={data.people.map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setPerson} />
        <Field label="First day away" type="date" value={start} onChange={(e) => setStart(e.target.value)} />
        <Field label="Last day away" type="date" value={end} onChange={(e) => setEnd(e.target.value)} />
        <Button icon={CalendarPlus} type="submit" disabled={!ready || add.isPending}>Set cover</Button>
      </form>
      {add.isError && <Banner kind="danger" title="Cover was not set"><p>{problemText(add.error, 'the cover')}</p></Banner>}
    </Card>
  )
}

function Covered({ absenceId }: { absenceId: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'cover-summary', { id: absenceId }), queryFn: ({ signal }) => getCoverSummary(absenceId, signal) })
  if (query.isError || query.isPending) return <QueryGate query={query} label="what went to cover" />
  const items = query.data.data.items
  if (items.length === 0) return <p className="muted">Nothing has gone to cover.</p>
  return (
    <ul>
      {items.map((i, n) => { const route = inAppRoute(i.route); return <li key={n}>{i.occurredAtUtc.slice(0, 10)}: {route ? <Link to={route}>{i.title}</Link> : i.title}</li> })}
    </ul>
  )
}

function ChoiceCards({ data }: { data: CommSettings }) {
  const [modes, setModes] = useState(() => modesOf(data))
  const [slackModes, setSlackModes] = useState(() => modesOf(data, SLACK))
  const [start, setStart] = useState(() => minutesToTime(data.quietStartMinute))
  const [end, setEnd] = useState(() => minutesToTime(data.quietEndMinute))
  const save = useWorkMutation(() => saveCommSettings(settingsRequest(modes, start, end, slackModes)))
  const unmute = useWorkMutation((m: { subjectType: string; subjectId: string }) => unmuteSubject(m.subjectType, m.subjectId))
  const half = (timeToMinutes(start) === null) !== (timeToMinutes(end) === null)
  const onAsk = useAskAboutMark('Quiet hours')
  const set = (kind: string) => (mode: string) => setModes({ ...modes, [kind]: mode })
  const setSlack = (kind: string) => (mode: string) => setSlackModes({ ...slackModes, [kind]: mode })
  return (
    <>
      <Card>
        <h2 className="chart__title">Email, Slack and quiet hours</h2>
        <Picture id="notice-quiet" data={quietDial(data.quietStartMinute, data.quietEndMinute, minutesToTime(data.quietStartMinute), minutesToTime(data.quietEndMinute))} onAsk={onAsk} />
        <p className="muted">The app list is always on. Email and Slack are simulated: they are recorded and never sent.</p>
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (!half) save.mutate(undefined) }}>
          <SelectField label="Email me" value={modes[ALL_KINDS] ?? 'OFF'} options={MODE_CHOICES} onChange={set(ALL_KINDS)} />
          <details>
            <summary>Choose by kind</summary>
            {data.kinds.map((k) => <SelectField key={k.kindCode} label={k.label} value={modes[k.kindCode] ?? ''} emptyLabel="As above" options={MODE_CHOICES} onChange={set(k.kindCode)} />)}
          </details>
          <SelectField label="Slack me my assignments and questions" value={slackModes[ALL_KINDS] ?? 'NOW'} options={MODE_CHOICES} onChange={setSlack(ALL_KINDS)} />
          <details>
            <summary>Slack by kind</summary>
            {data.kinds.filter((k) => DIRECT_KINDS.includes(k.kindCode)).map((k) => <SelectField key={k.kindCode} label={k.label} value={slackModes[k.kindCode] ?? ''} emptyLabel="As above" options={MODE_CHOICES} onChange={setSlack(k.kindCode)} />)}
          </details>
          <Field label="Quiet from (UTC)" type="time" value={start} onChange={(e) => setStart(e.target.value)} />
          <Field label="Quiet until (UTC)" type="time" value={end} onChange={(e) => setEnd(e.target.value)} error={half ? 'Give both a start and an end, or neither.' : undefined} />
          <Button icon={Save} type="submit" disabled={half || save.isPending}>Save choices</Button>
        </form>
        <p className="muted" role="status">{save.isSuccess ? 'Saved.' : ''}</p>
        {save.isError && <Banner kind="danger" title="Not saved"><p>{problemText(save.error, 'your choices')}</p></Banner>}
      </Card>
      <Card>
        <h2 className="chart__title">Muted</h2>
        {data.mutes.length === 0 ? <p>Nothing is muted. Mute a record from its page.</p> : (
          <ul>
            {data.mutes.map((m) => {
              const route = muteRoute(m.subjectType, m.subjectId)
              const name = m.subjectType.charAt(0) + m.subjectType.slice(1).toLowerCase()
              return (
                <li className="item-row" key={m.subjectId}>
                  <span>{route ? <Link to={route}>{name}</Link> : name}</span>
                  <Button icon={Settings} variant="secondary" disabled={unmute.isPending} aria-label={`Unmute this ${name.toLowerCase()}`} onClick={() => unmute.mutate(m)}>Unmute</Button>
                </li>
              )
            })}
          </ul>
        )}
        {unmute.isError && <Banner kind="danger" title="Not unmuted"><p>{problemText(unmute.error, 'the change')}</p></Banner>}
      </Card>
    </>
  )
}
