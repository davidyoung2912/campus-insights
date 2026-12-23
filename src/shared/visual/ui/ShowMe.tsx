import { useEffect, useRef, useState } from 'react'
import { deviceStore } from '../../data/deviceStorage'
import { helperName } from '../../product/product'
import { useProduct } from '../../product/useProduct'
import { Button } from '../../ui/Button'
import { Companion } from '../../ui/Companion'
import { ArrowLeft, ArrowRight, Check, Eye, EyeOff, Play } from '../../ui/icons'
import { readFlag, writeFlag } from '../logic/prefs'
import type { Point } from '../logic/showMe'

/**
 * The companion's one line beside a picture and the step-through (3.4). The words are fixed rules over the page's own data; no language model and no request.
 * It can be hidden, and that is kept per device.
 */
export function ShowMe({ id, points, onSpot }: { id: string; points: readonly Point[]; onSpot: (markId: string | null) => void }) {
  const product = useProduct().id
  const key = `campus.visuals.quiet.${id}`
  const [hidden, setHidden] = useState(() => readFlag(deviceStore(), key))
  const [step, setStep] = useState<number | null>(null)
  // The buttons change with the step, so focus is put back on the one that carries on; without this a keyboard user is dropped to the top of the page.
  const root = useRef<HTMLDivElement>(null)
  const refocus = useRef(false)
  useEffect(() => {
    if (!refocus.current) return
    refocus.current = false
    const at = root.current
    ;(at?.querySelector<HTMLButtonElement>('[data-next]') ?? at?.querySelector<HTMLButtonElement>('button:not(:disabled)'))?.focus()
  }, [step, hidden])
  const go = (i: number | null) => { refocus.current = true; setStep(i); onSpot(i === null ? null : points[i]!.markId) }
  const hide = (on: boolean) => { setHidden(on); writeFlag(deviceStore(), key, on); go(null) }
  if (hidden) return <div ref={root} className="vis-showme vis-showme--off"><Button icon={Eye} variant="tertiary" className="btn--small" onClick={() => hide(false)}>Show {helperName(product)}</Button></div>
  const at = step !== null && step < points.length ? step : null
  return (
    <div ref={root} className="vis-showme">
      <Companion pose={at === null ? 'idea' : 'checklist'} size={48} className="vis-showme__face" />
      <p className="vis-showme__line" aria-live="polite">{points[at ?? 0]!.text}</p>
      <div className="vis-showme__actions">
        {at === null ? (
          <>
            <Button icon={Play} variant="secondary" className="btn--small" onClick={() => go(0)}>Show me</Button>
            <Button icon={EyeOff} variant="tertiary" className="btn--small" onClick={() => hide(true)}>Hide</Button>
          </>
        ) : (
          <>
            <Button icon={ArrowLeft} variant="tertiary" className="btn--small" disabled={at === 0} onClick={() => go(at - 1)}>Back</Button>
            {at < points.length - 1 && <Button data-next icon={ArrowRight} variant="secondary" className="btn--small" onClick={() => go(at + 1)}>Next</Button>}
            <Button data-next={at === points.length - 1 ? true : undefined} icon={Check} variant="tertiary" className="btn--small" onClick={() => go(null)}>Done</Button>
          </>
        )}
      </div>
    </div>
  )
}
