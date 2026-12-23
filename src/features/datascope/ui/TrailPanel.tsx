import { Button } from '../../../shared/ui/Button'
import { BookOpen, Columns2, History } from '../../../shared/ui/icons'
import { outline, type Trail } from '../logic/trail'
import { Panel } from './Panel'

interface TrailProps { trail: Trail; go: (address: string) => void; beside: (step: number) => void; story: () => void; onClose: () => void }

/** Every step taken. Going back to one and changing something starts a branch; nothing is lost. */
export function TrailPanel({ trail, go, beside, story, onClose }: TrailProps) {
  return (
    <Panel title="Trail" subtext="Go back to any step, or put one beside what you have now. It is kept until you leave the app." icon={History} onClose={onClose}>
      <div className="work-actions"><Button icon={BookOpen} variant="secondary" onClick={story}>Make a story</Button></div>
      <ol className="plain ds-trail">
        {outline(trail).map(({ step, level }) => (
          <li key={step.id} style={{ ['--level' as string]: level }}>
            <button type="button" className="chip" aria-current={step.id === trail.current ? 'step' : undefined} onClick={() => go(step.address)}>
              <History aria-hidden="true" focusable="false" className="btn__icon" />{step.label}
            </button>
            {step.id !== trail.current && <Button icon={Columns2} variant="secondary" aria-label={`Side by side: ${step.label}`} onClick={() => beside(step.id)}>Side by side</Button>}
          </li>
        ))}
      </ol>
    </Panel>
  )
}
