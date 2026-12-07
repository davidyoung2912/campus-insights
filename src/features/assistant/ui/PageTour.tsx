import { useId, useState } from 'react'
import { Button } from '../../../shared/ui/Button'

/** A walk through the page, one step at a time (Winston everywhere, X6). The steps are the product's own help for the page, so it works for every role with no model. */
export function PageTour({ title, steps }: { title: string; steps: readonly string[] }) {
  const [at, setAt] = useState<number | null>(null)
  const headingId = useId()
  if (steps.length === 0) return null
  return (
    <section aria-labelledby={headingId}>
      <h3 id={headingId}>How {title} works</h3>
      {at === null ? (
        <Button variant="secondary" onClick={() => setAt(0)}>Walk me through it</Button>
      ) : (
        <>
          <p role="status"><span className="muted">Step {at + 1} of {steps.length}. </span>{steps[at]}</p>
          <div className="briefing__actions">
            <Button variant="tertiary" disabled={at === 0} onClick={() => setAt(at - 1)}>Previous</Button>
            {at < steps.length - 1
              ? <Button variant="secondary" onClick={() => setAt(at + 1)}>Next</Button>
              : <Button variant="secondary" onClick={() => setAt(null)}>Finish</Button>}
          </div>
        </>
      )}
    </section>
  )
}
