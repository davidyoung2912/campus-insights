import { Card } from '../../../shared/ui/Card'
import { Button } from '../../../shared/ui/Button'
import { activeScenario, type ScenarioChoice } from '../logic/scenarios'

/** Demo helper: jumps the view to a property that shows a catalogue scenario, and says what it should show. Everything it names is synthetic. */
export function ScenarioSwitcher({ choices, propertyId, onPick, onClear }: { choices: readonly ScenarioChoice[]; propertyId?: string; onPick: (propertyId: string) => void; onClear: () => void }) {
  const active = activeScenario(choices, propertyId)
  return (
    <Card info>
      <h2>Demo scenarios</h2>
      <p className="muted">Synthetic stories built into the demo data. Pick one to filter to its property.</p>
      <ul className="scenario-list">
        {choices.map((c) => (
          <li key={c.code}>
            <Button variant={active?.code === c.code ? 'primary' : 'secondary'} disabled={!c.propertyId} onClick={() => c.propertyId && onPick(c.propertyId)}>
              {c.code} · {c.title}
            </Button>
            {!c.propertyId && <span className="muted"> Not in your scope.</span>}
          </li>
        ))}
      </ul>
      {active && (
        <div role="status">
          <p><strong>{active.code} at {active.propertyName}</strong> <span className="badge badge--info">Synthetic</span></p>
          <p>Expected: {active.expected}</p>
          <Button variant="secondary" onClick={onClear}>Clear scenario</Button>
        </div>
      )}
    </Card>
  )
}
