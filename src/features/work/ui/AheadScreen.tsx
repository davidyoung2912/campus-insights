import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { use, useState } from 'react'
import { answerKnockOnAlert, getHorizon, listKnockOnAlerts, listKnockOnRules, setKnockOnRule } from '../../../shared/api/earlyWarningEndpoints'
import type { HorizonItem, KnockOnAlertData } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { HeadsUps } from '../../../shared/coordination/ui/HeadsUps'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CalendarRange, CircleSlash, ExternalLink, FolderOpen, List, Power, PowerOff, Radar, ThumbsUp, TriangleAlert } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { askQuestion } from '../../../shared/visual/logic/ask'
import { Picture } from '../../../shared/visual/ui/Picture'
import { picturePoints } from '../../../shared/widgets/logic/pictureForms'
import { AskWinstonContext } from '../../../shared/winston/askContext'
import { terrainPicture } from '../logic/aheadPictures'
import { loadTable, needsAttention, READINESS, RESPONSES, WINDOWS } from '../logic/ahead'
import { NewCaseDialog } from './NewCaseDialog'
import { horizonRail } from '../logic/pictures'

/** What is coming and what another team's problem may mean for you (collaboration C5). Alerts first: they ask for an answer. */
export default function AheadScreen() {
  const { user } = useWorkspace()
  return (
    <>
      <PageHeader title="Ahead" subtext="What is coming, and what may affect you" icon={Radar} back />
      <div className="page">
        <Alerts />
        <HorizonCard />
        <HeadsUps base="" />
        {user?.permissions.includes('RESPONSIBILITY.MANAGE') && <Rules />}
      </div>
    </>
  )
}

function Alerts() {
  const { user } = useWorkspace()
  const client = useQueryClient()
  const query = useQuery({ queryKey: ['knock-ons'], queryFn: ({ signal }) => listKnockOnAlerts(signal) })
  const answer = useMutation({
    mutationFn: (v: { id: string; response: string }) => answerKnockOnAlert(v.id, v.response),
    onSuccess: (r) => client.setQueryData(['knock-ons'], r),
  })
  const [caseFor, setCaseFor] = useState<KnockOnAlertData | null>(null)
  if (query.isPending) return <PageLoading label="Loading alerts" />
  if (query.isError) return <Banner kind="warning" title="Alerts could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>
  const alerts = query.data.data
  return (
    <Card labelledBy="alerts-h">
      <h2 id="alerts-h">May affect you</h2>
      {answer.isError && <p role="alert" className="field__error">{coordinationProblem(answer.error)}</p>}
      {alerts.length === 0 && <p className="muted">No alerts in the last 30 days.</p>}
      <section className="item-list" aria-label="Alerts">
        <ul>
          {alerts.map((a) => (
            <li key={a.id} className="item">
              <p className="item__title">{a.what}</p>
              <p className="item__meta">
                <span className="badge badge--info">{a.ruleLabel}</span>
                {a.propertyName && <span>{a.propertyName}</span>}
                {a.dutyLabel && <span>You hold {a.dutyLabel.toLowerCase()}</span>}
                <span>{formatDate(a.raisedAtUtc.slice(0, 10))}</span>
              </p>
              <p>{a.mightDo}</p>
              {a.response
                ? <p className="muted">{RESPONSES[a.response] ?? a.response}</p>
                : (
                  <div className="work-actions">
                    <Button icon={ThumbsUp} variant="secondary" disabled={answer.isPending} onClick={() => answer.mutate({ id: a.id, response: 'USEFUL' })}>Useful</Button>
                    <Button icon={CircleSlash} variant="secondary" disabled={answer.isPending} onClick={() => answer.mutate({ id: a.id, response: 'NOT_RELEVANT' })}>Not relevant</Button>
                    {user?.permissions.includes('ACTIONS.WRITE') && <Button icon={FolderOpen} variant="secondary" onClick={() => setCaseFor(a)}>Open a case</Button>}
                  </div>
                )}
            </li>
          ))}
        </ul>
      </section>
      {caseFor && (
        <NewCaseDialog
          initialTitle={caseFor.what}
          onClose={() => setCaseFor(null)}
          onCreated={() => { answer.mutate({ id: caseFor.id, response: 'CASE' }); setCaseFor(null) }}
        />
      )}
    </Card>
  )
}

function HorizonCard() {
  const [days, setDays] = useState<number>(30)
  const [all, setAll] = useState(false)
  const query = useQuery({ queryKey: ['horizon', days], queryFn: ({ signal }) => getHorizon(days, signal) })
  const data = query.data?.data
  const attention = data ? needsAttention(data.items) : []
  const shown = data ? (all ? data.items : attention) : []
  const load = loadTable(data?.load ?? [])
  const ask = use(AskWinstonContext)
  const terrain = data && terrainPicture(data)
  return (
    <>
      {terrain && <Picture id="work-ahead-terrain" data={terrain} points={picturePoints(terrain, [])} headline onAsk={ask ? (mark) => ask({ question: askQuestion(terrain.title, mark) }) : undefined} />}
      {data && <Picture id="work-ahead-rail" data={horizonRail(data)} onAsk={ask ? (mark) => ask({ question: askQuestion('What is coming', mark) }) : undefined} />}
      <Card labelledBy="horizon-h">
        <h2 id="horizon-h">Coming up</h2>
        <div className="work-actions" role="group" aria-label="How far ahead">
          {WINDOWS.map((w) => (
            <button key={w} type="button" className="chip" aria-pressed={days === w} onClick={() => setDays(w)}>
              <CalendarRange className="btn__icon" aria-hidden="true" />{w} days
            </button>
          ))}
        </div>
        {query.isPending && <PageLoading label="Loading what is coming" />}
        {query.isError && <Banner kind="warning" title="The horizon could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && (
          <>
            <div className="work-actions" role="group" aria-label="Which items">
              <button type="button" className="chip" aria-pressed={!all} onClick={() => setAll(false)}>
                <TriangleAlert className="btn__icon" aria-hidden="true" />Needs attention ({attention.length})
              </button>
              <button type="button" className="chip" aria-pressed={all} onClick={() => setAll(true)}>
                <List className="btn__icon" aria-hidden="true" />Everything ({data.items.length})
              </button>
            </div>
            {shown.length === 0 && <p className="muted">{all ? 'Nothing dated in this window.' : 'Nothing needs attention in this window.'}</p>}
            <section className="item-list" aria-label="Dated items">
              <ul>{shown.map((i) => <Item key={`${i.kind}|${i.propertyId}|${i.date}|${i.detail}|${i.readiness}`} item={i} />)}</ul>
            </section>
          </>
        )}
      </Card>
      {load.rows.length > 0 && (
        <Card labelledBy="load-h">
          <h2 id="load-h">Load by week</h2>
          <p className="muted">Items by duty and the week they fall in. Late items count in this week.</p>
          <section className="item-list" aria-label="Items by duty and week">
            <ul>
              {load.rows.map((r) => (
                <li key={r.duty} className="item">
                  <p className="item__title">{r.label}</p>
                  <p className="item__meta">{r.counts.map((c, n) => c === null ? null : <span key={load.weeks[n]}>Week of {formatDate(load.weeks[n]!)}: {c}</span>)}</p>
                </li>
              ))}
            </ul>
          </section>
        </Card>
      )}
    </>
  )
}

function Item({ item: i }: { item: HorizonItem }) {
  const state = READINESS[i.readiness]
  return (
    <li className="item">
      <p className="item__title">{i.label}{i.count > 1 ? `: ${i.count}` : ''}{i.detail ? ` · ${i.detail}` : ''}</p>
      <p className="item__meta">
        <span className={`badge ${state?.badge ?? ''}`}>{state?.label ?? i.readiness}</span>
        {i.projected && <span className="badge badge--info">Projected</span>}
        <span>{formatDate(i.date)}</span>
        <span>{i.propertyName ?? 'Company-wide'}</span>
        <span>{i.dutyLabel}</span>
      </p>
      {i.readiness !== 'ON_TRACK' && <p className="muted">{i.readinessRule}</p>}
      {i.projected && i.basis && i.basis !== i.readinessRule && <p className="muted">{i.basis}</p>}
      {i.projected && <p className="muted">{i.leadDays} days ahead.</p>}
      {i.route !== '/work/ahead' && <div className="work-actions"><LinkButton icon={ExternalLink} variant="tertiary" to={i.route}>Open</LinkButton></div>}
    </li>
  )
}

function Rules() {
  const client = useQueryClient()
  const query = useQuery({ queryKey: ['knock-on-rules'], queryFn: ({ signal }) => listKnockOnRules(signal) })
  const change = useMutation({
    mutationFn: (v: { code: string; enabled: boolean }) => setKnockOnRule(v.code, v.enabled),
    onSuccess: (r) => client.setQueryData(['knock-on-rules'], r),
  })
  if (!query.data) return null
  return (
    <Card labelledBy="rules-h">
      <h2 id="rules-h">Alert rules</h2>
      {change.isError && <p role="alert" className="field__error">{coordinationProblem(change.error)}</p>}
      <section className="item-list" aria-label="Alert rules">
        <ul>
          {query.data.data.map((r) => (
            <li key={r.code} className="item">
              <p className="item__title">{r.label}</p>
              <p className="item__meta">
                <span className={`badge ${r.enabled ? 'badge--good' : ''}`}>{r.enabled ? 'On' : 'Off'}</span>
                <span>{r.raised} raised</span>
                <span>Not relevant: {r.notRelevantPercent === undefined || r.notRelevantPercent === null ? 'no answers yet' : `${r.notRelevantPercent}% of ${r.answered}`}</span>
              </p>
              <div className="work-actions">
                <Button icon={r.enabled ? PowerOff : Power} variant="secondary" disabled={change.isPending} onClick={() => change.mutate({ code: r.code, enabled: !r.enabled })}>
                  {r.enabled ? 'Switch off' : 'Switch on'}
                </Button>
              </div>
            </li>
          ))}
        </ul>
      </section>
    </Card>
  )
}
