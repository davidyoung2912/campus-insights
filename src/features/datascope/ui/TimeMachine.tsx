import { useEffect, useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Pause, Play } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { asOfSteps } from '../logic/method'

/** A starting value, untuned. */
const STEP_MS = 2000

/** The as-of date as a slider over month ends, paused until Play is pressed. */
export function TimeMachine({ today, value, busy, onChange }: { today: string; value?: string; busy: boolean; onChange: (asOf: string | undefined) => void }) {
  const steps = asOfSteps(today)
  const last = steps.length - 1
  const found = value ? steps.indexOf(value) : last
  const at = found < 0 ? last : found
  const [playing, setPlaying] = useState(false)
  const show = (i: number) => onChange(i >= last ? undefined : steps[i])

  useEffect(() => {
    // The next step waits for the answer on screen.
    if (!playing || busy) return
    const timer = window.setTimeout(() => {
      if (at + 1 >= last) setPlaying(false)
      show(at + 1)
    }, STEP_MS)
    return () => window.clearTimeout(timer)
  })

  return (
    <div className="ds-time">
      <Button icon={playing ? Pause : Play} variant="secondary" onClick={() => {
        if (!playing && at >= last) show(0)
        setPlaying(!playing)
      }}>{playing ? 'Pause' : 'Play'}</Button>
      <label className="ds-time__label">
        <span>As of {formatDate(steps[at])}</span>
        <input type="range" min={0} max={last} value={at} aria-label="As of date" aria-valuetext={formatDate(steps[at])} onChange={(e) => { setPlaying(false); show(Number(e.target.value)) }} />
      </label>
    </div>
  )
}
