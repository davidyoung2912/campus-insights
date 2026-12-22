import { useMemo } from 'react'
import { activeScenario, scenarioChoices, type ScenarioArea } from '../scenarios/scenarios'
import { useWorkspace } from '../workspace/useWorkspace'
import { Button } from './Button'
import { Card } from './Card'
import { PhoneMenu } from './PhoneMenu'
import { FlaskConical, X } from './icons'

/**
 * Demo helper on a persona's screen: jumps the context bar to a property that shows a catalogue scenario for this screen, and says what it should show. It sets the same property
 * choice the context bar does, so scope still applies: a scenario whose property is outside the signed-in user's scope reads "Not in your scope", and a user who can reach none of
 * them sees no switcher. Everything it names is synthetic.
 */
export function ScenarioSwitcher({ area }: { area: ScenarioArea }) {
  const { filters, selection, setSelection } = useWorkspace()
  const choices = useMemo(() => scenarioChoices(filters?.properties ?? [], area), [filters, area])
  if (!selection || !choices.some((c) => c.propertyId)) return null
  const active = activeScenario(choices, selection.propertyId)
  const pick = (propertyId: string) => setSelection({ ...selection, propertyId, regionId: filters?.properties.find((p) => p.propertyId === propertyId)?.regionId })
  return (
    <Card info>
      <h2>Demo scenarios</h2>
      <p className="muted">Synthetic stories built into the demo data. Pick one to filter to its property.</p>
      <PhoneMenu label="Demo scenarios" current={active ? `${active.code} · ${active.title}` : 'Pick a scenario'} icon={FlaskConical}>
        <ul className="scenario-list">
          {choices.map((c) => (
            <li key={c.code}>
              <Button icon={FlaskConical} variant={active?.code === c.code ? 'primary' : 'secondary'} disabled={!c.propertyId} onClick={() => c.propertyId && pick(c.propertyId)}>
                {c.code} · {c.title}
              </Button>
              {!c.propertyId && <span className="muted"> Not in your scope.</span>}
            </li>
          ))}
        </ul>
      </PhoneMenu>
      {active && (
        <div role="status">
          <p><strong>{active.code} at {active.propertyName}</strong> <span className="badge badge--info">Synthetic</span></p>
          <p>Expected: {active.expected}</p>
          <Button icon={X} variant="secondary" onClick={() => setSelection({ ...selection, propertyId: undefined })}>Clear scenario</Button>
        </div>
      )}
    </Card>
  )
}
