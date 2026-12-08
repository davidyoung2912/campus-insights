import { useEffect, useState } from 'react'
import { useWide } from '../../../shared/hooks/useWide'
import { Button } from '../../../shared/ui/Button'
import { anchorFor } from '../logic/tourAnchors'
import { Play, ChevronLeft, ChevronRight, Check } from '../../../shared/ui/icons'

/** A walk through the page, one step at a time (Winston everywhere, X6). The steps are the product's own help for the page, so it works for every role with no model. */
export function PageTour({ title, steps }: { title: string; steps: readonly string[] }) {
  const [at, setAt] = useState<number | null>(null)
  const wide = useWide()
  const step = at === null ? null : steps[at]
  // Outline the part of the page the step names, while the panel sits beside it (below the wide breakpoint the dialog covers the page).
  useEffect(() => {
    const selector = wide && step ? anchorFor(step) : null
    const target = selector ? document.querySelector(`main ${selector}`) : null
    if (!target) return
    target.classList.add('tour-highlight')
    target.scrollIntoView({ block: 'nearest' })
    return () => target.classList.remove('tour-highlight')
  }, [step, wide])
  if (steps.length === 0) return null
  return (
    <section aria-label={`How ${title} works`}>
      {at === null ? (
        <Button icon={Play} variant="secondary" className="btn--small" onClick={() => setAt(0)}>Walk me through it</Button>
      ) : (
        <>
          <p role="status"><span className="muted">Step {at + 1} of {steps.length}. </span>{steps[at]}</p>
          <div className="briefing__actions">
            <Button icon={ChevronLeft} variant="tertiary" disabled={at === 0} onClick={() => setAt(at - 1)}>Previous</Button>
            {at < steps.length - 1
              ? <Button icon={ChevronRight} variant="secondary" onClick={() => setAt(at + 1)}>Next</Button>
              : <Button icon={Check} variant="secondary" onClick={() => setAt(null)}>Finish</Button>}
          </div>
        </>
      )}
    </section>
  )
}
