import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { archivePlace, getPlacePage, listPlaces, startPlaceThread } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Archive, MapPin, MessageSquare } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { stageLabel } from '../logic/cases'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { placeRail } from '../logic/pictures'

/** A place's front page (ROM-03): who is responsible, what is open and what is coming, then titled conversations. */
export default function PlaceScreen() {
  const { kind = '', placeKey = '' } = useParams()
  const client = useQueryClient()
  const navigate = useNavigate()
  const code = kind.toUpperCase()
  const key = ['place', code, placeKey] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getPlacePage(code, placeKey, signal) })
  const places = useQuery({ queryKey: ['places'], queryFn: ({ signal }) => listPlaces(signal) })
  const [type, setType] = useState('QUESTION')
  const [title, setTitle] = useState('')
  const onAsk = useAskAboutMark('Place')
  const start = useMutation({
    mutationFn: () => startPlaceThread({ kind: code, placeId: code === 'DUTY' ? undefined : placeKey, dutyCode: code === 'DUTY' ? placeKey : undefined, type, title: title.trim() }),
    onSuccess: (r) => { void client.invalidateQueries({ queryKey: key }); void navigate(`/work/places/threads/${r.data.id}`) },
  })
  const archive = useMutation({ mutationFn: () => archivePlace(placeKey), onSuccess: (r) => client.setQueryData(key, r) })
  const page = query.data?.data
  const submit = (e: FormEvent) => {
    e.preventDefault()
    start.mutate()
  }
  return (
    <>
      <PageHeader title={page?.place.name ?? 'Place'} subtext={page?.place.archived ? 'Archived: read only' : 'Who answers for it, what is open, and conversations'} icon={MapPin} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the page" />}
        {query.isError && <Banner kind="warning" title="This page could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {page && (
          <>
            {page.people.length > 0 && (
              <Card labelledBy="pl-who">
                <h2 id="pl-who">Who is responsible</h2>
                <ul>{page.people.map((p) => <li key={`${p.dutyCode}${p.placeName}${p.name}`}>{code === 'DUTY' ? p.placeName : p.dutyLabel}: {p.name}{p.backupName ? <span className="muted"> (backup {p.backupName})</span> : null}</li>)}</ul>
              </Card>
            )}
            {page.cases.length > 0 && (
              <Card labelledBy="pl-cases">
                <h2 id="pl-cases">Open cases</h2>
                <ul>{page.cases.map((c) => <li key={c.id}><Link to={`/work/cases/${c.id}`}>{c.title}</Link> <span className="muted">{stageLabel(c.stage)}, {c.propertyName}</span></li>)}</ul>
              </Card>
            )}
            <Picture id="place-dates" data={placeRail(page.dates)} onAsk={onAsk} />
            {page.dates.length > 0 && (
              <Card labelledBy="pl-dates">
                <h2 id="pl-dates">Coming up</h2>
                <ul>{page.dates.map((d) => <li key={d.route}>{formatDate(d.date)}: <Link to={d.route}>{d.title}</Link></li>)}</ul>
              </Card>
            )}
            {page.notes.length > 0 && (
              <Card labelledBy="pl-notes">
                <h2 id="pl-notes">Notes</h2>
                <ul>{page.notes.map((n) => <li key={n.id}>{n.text} <span className="muted">{n.authorName}</span></li>)}</ul>
              </Card>
            )}
            {page.slackChannels.length > 0 && <p className="muted">Linked channel in the simulated Slack: {page.slackChannels.map((c) => `#${c}`).join(', ')}</p>}
            <Card labelledBy="pl-talk">
              <h2 id="pl-talk">Conversations</h2>
              {page.threads.length === 0 && <p className="muted">Nothing has been started here.</p>}
              <ul>
                {page.threads.map((t) => (
                  <li key={t.id}>
                    <Link to={`/work/places/threads/${t.id}`}>{t.title}</Link>
                    <span className="muted"> {places.data?.data.threadTypes.find((x) => x.code === t.type)?.label ?? t.type}, {t.startedByName}, {t.messages === 1 ? '1 message' : `${t.messages} messages`}</span>
                  </li>
                ))}
              </ul>
              {page.canPost && (
                <form className="form-flow" onSubmit={submit} noValidate>
                  <SelectField label="Kind" value={type} options={(places.data?.data.threadTypes ?? []).map((t) => ({ value: t.code, label: t.label }))} onChange={setType} />
                  <Field label="Title" value={title} maxLength={80} onChange={(e) => setTitle(e.target.value)} />
                  <Button icon={MessageSquare} type="submit" disabled={start.isPending || title.trim().length < 5}>Start a conversation</Button>
                </form>
              )}
              {start.isError && <p role="alert" className="field__error">{coordinationProblem(start.error)}</p>}
            </Card>
            {page.canArchive && <div className="button-row"><Button icon={Archive} variant="tertiary" disabled={archive.isPending} onClick={() => archive.mutate()}>Archive this page</Button></div>}
          </>
        )}
      </div>
    </>
  )
}
