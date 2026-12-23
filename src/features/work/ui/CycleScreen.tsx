import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router'
import { completeCycleStep, getCycle } from '../../../shared/api/cycleEndpoints'
import type { CycleStepData } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, List, ListChecks, RefreshCw, StickyNote, TriangleAlert } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { byStep, filterSteps, STEP_STATES, type StepFilter } from '../logic/cycles'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { cycleRiver } from '../logic/pictures'

/** One cycle's progress by step and property: who has it, what is late and what that holds up. */
export default function CycleScreen() {
  const { cycleId = '' } = useParams()
  const client = useQueryClient()
  const query = useQuery({ queryKey: ['cycle', cycleId], queryFn: ({ signal }) => getCycle(cycleId, signal) })
  const [filter, setFilter] = useState<StepFilter>('open')
  const onAsk = useAskAboutMark('Cycle')
  const complete = useMutation({
    mutationFn: (stepId: string) => completeCycleStep(cycleId, stepId),
    onSuccess: (r) => {
      client.setQueryData(['cycle', cycleId], r)
      void client.invalidateQueries({ queryKey: ['cycles'] })
    },
  })
  const data = query.data?.data
  const shown = data ? filterSteps(data.steps, filter) : []
  const moved = data?.expectedEnd && data.plannedEnd && data.expectedEnd > data.plannedEnd ? data.expectedEnd : null
  return (
    <>
      <PageHeader title={data ? data.cycle.label : 'Cycle'} subtext={data?.cycle.periodLabel ?? 'Progress'} icon={RefreshCw} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the cycle" />}
        {query.isError && <Banner kind="warning" title="The cycle could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && (
          <>
            <Card labelledBy="progress-h">
              <h2 id="progress-h">{data.cycle.done} of {data.cycle.total} steps done</h2>
              {data.plannedEnd && <p>Planned end {formatDate(data.plannedEnd)}.{moved ? ` Late steps move it to ${formatDate(moved)}.` : ''}</p>}
              <div className="work-actions" role="group" aria-label="Which steps">
                <button type="button" className="chip" aria-pressed={filter === 'late'} onClick={() => setFilter('late')}>
                  <TriangleAlert className="btn__icon" aria-hidden="true" />Late ({filterSteps(data.steps, 'late').length})
                </button>
                <button type="button" className="chip" aria-pressed={filter === 'open'} onClick={() => setFilter('open')}>
                  <ListChecks className="btn__icon" aria-hidden="true" />Not done ({filterSteps(data.steps, 'open').length})
                </button>
                <button type="button" className="chip" aria-pressed={filter === 'all'} onClick={() => setFilter('all')}>
                  <List className="btn__icon" aria-hidden="true" />All ({data.steps.length})
                </button>
              </div>
              <div className="work-actions"><LinkButton icon={StickyNote} variant="secondary" to="/work/commentary">Commentary</LinkButton></div>
              {complete.isError && <p role="alert" className="field__error">{coordinationProblem(complete.error)}</p>}
              {shown.length === 0 && <p className="muted">{filter === 'late' ? 'Nothing is late.' : 'Nothing to show.'}</p>}
            </Card>
            <Picture id="cycle-steps" data={cycleRiver(data)} onAsk={onAsk} />
            {byStep(shown).map((g) => (
              <Card key={g.code} labelledBy={`step-${g.code}`}>
                <h2 id={`step-${g.code}`}>{g.title}</h2>
                <section className="item-list" aria-label={g.title}>
                  <ul>{g.steps.map((s) => <Step key={s.id} step={s} busy={complete.isPending} onComplete={() => complete.mutate(s.id)} />)}</ul>
                </section>
              </Card>
            ))}
            {data.times.some((t) => t.days !== undefined && t.days !== null) && (
              <Card labelledBy="times-h">
                <h2 id="times-h">Days taken by step</h2>
                <p className="muted">From opening to done, averaged over properties, beside the cycle before.</p>
                <section className="item-list" aria-label="Days taken by step">
                  <ul>
                    {data.times.map((t) => (
                      <li key={t.code} className="item">
                        <p className="item__title">{t.title}</p>
                        <p className="item__meta">
                          <span>This cycle: {t.days ?? 'not yet'}</span>
                          <span>Last cycle: {t.previousDays ?? 'none'}</span>
                        </p>
                      </li>
                    ))}
                  </ul>
                </section>
              </Card>
            )}
          </>
        )}
      </div>
    </>
  )
}

function Step({ step: s, busy, onComplete }: { step: CycleStepData; busy: boolean; onComplete: () => void }) {
  const state = STEP_STATES[s.state]
  return (
    <li className="item" id={`cycle-step-${s.id}`}>
      <p className="item__title">{s.propertyName ?? 'Company-wide'}</p>
      <p className="item__meta">
        <span className={`badge ${state?.badge ?? ''}`}>{state?.label ?? s.state}</span>
        {s.late && <span className="badge badge--warn">Late</span>}
        <span>Due {formatDate(s.dueDate)}</span>
        <span>{s.ownerName ?? 'Nobody named'} · {s.ownerLabel}</span>
      </p>
      {s.late && s.expectedDate && <p className="muted">Expected no earlier than {formatDate(s.expectedDate)}.</p>}
      {s.late && s.holdsUp.length > 0 && <p className="muted">Holds up: {s.holdsUp.join(', ')}.</p>}
      {s.completesItself && s.state !== 'DONE' && <p className="muted">Completes when the records show it.</p>}
      {s.note && <p>{s.note}</p>}
      {s.canComplete && <div className="work-actions"><Button icon={Check} variant="secondary" disabled={busy} onClick={onComplete}>Mark done</Button></div>}
    </li>
  )
}
