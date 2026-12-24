import { Circle, CircleAlert, CircleCheck, TriangleAlert } from '../../../shared/ui/icons'
import { BLOCKER, CASE_STEPS, CASE_TITLE, NEXT_STEP } from '../domain/sample'
import { CardLink } from './CardLink'

const STATES = { done: { icon: CircleCheck, word: 'Done' }, current: { icon: CircleAlert, word: 'Now' }, next: { icon: Circle, word: 'Next' } }

/** The Workflow Progress mock: how far the case in the Case drawer has got, what holds it up and what comes next. */
export default function WorkflowProgress({ onOpen }: { onOpen: (drawer: 'case') => void }) {
  return (
    <div className="rail-card__group">
      <p className="rail-card__note"><span className="rail-card__tag">Sample</span> <strong>Step {CASE_STEPS.findIndex((s) => s.state === 'current') + 1} of {CASE_STEPS.length}</strong></p>
      <p className="rail-card__note">{CASE_TITLE}</p>
      <p className="rail-card__feed"><TriangleAlert aria-hidden="true" /><span><strong>Blocker:</strong> {BLOCKER}</span></p>
      <p className="rail-card__note"><strong>Next:</strong> {NEXT_STEP}</p>
      <ol className="rail-card__list" aria-label="Steps">
        {CASE_STEPS.map((t) => {
          const { icon: Icon, word } = STATES[t.state]
          return (
            <li key={t.name} className="rail-card__feed" aria-current={t.state === 'current' ? 'step' : undefined}>
              <Icon aria-hidden="true" />
              <span>{t.name}</span>
              <strong>{word}</strong>
            </li>
          )
        })}
      </ol>
      <CardLink label="Open in Case" onClick={() => onOpen('case')} />
    </div>
  )
}
