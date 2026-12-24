import { Button } from '../../../shared/ui/Button'
import { Check, Circle, Compass, ExternalLink, MessageSquare, type LucideIcon } from '../../../shared/ui/icons'
import { CASE, type CaseState } from '../domain/sample'
import { Section } from './parts'

const MARK: Record<CaseState, { icon: LucideIcon; label: string }> = {
  done: { icon: Check, label: 'Done' },
  current: { icon: MessageSquare, label: 'In progress' },
  next: { icon: Circle, label: 'Not started' },
}

export function CaseMock() {
  return (
    <>
      <article className="wb-card wb-card--lead">
        <h4>{CASE.title}</h4>
        <p className="wb-meta">Owner: {CASE.owner}</p>
        <p className="wb-meta">Step {CASE.step} of {CASE.timeline.length}</p>
        <div className="wb-steps" aria-hidden="true">{CASE.timeline.map((t) => <span key={t.kind} className={`wb-steps__${t.state}`} />)}</div>
        <p className="wb-why"><strong>Next:</strong> {CASE.nextStep}</p>
        <div className="wb-actions">
          <Button icon={ExternalLink} className="btn--small">Open the task</Button>
        </div>
      </article>

      <Section title="The thread so far">
        <ol className="wb-timeline">
          {CASE.timeline.map((t) => {
            const { icon: Icon, label } = MARK[t.state]
            return (
              <li key={t.kind} className={`wb-timeline__${t.state}`} aria-current={t.state === 'current' ? 'step' : undefined}>
                <span className="wb-timeline__mark" role="img" aria-label={label}><Icon aria-hidden="true" /></span>
                <span><span className="wb-meta">{t.kind} · {t.when}</span><strong>{t.title}</strong><span className="wb-meta">{t.note}</span></span>
              </li>
            )
          })}
        </ol>
      </Section>

      <Button icon={Compass} variant="secondary" block>Ask Winston to catch me up</Button>
    </>
  )
}
