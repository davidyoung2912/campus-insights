import { useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Copy } from '../../../shared/ui/icons'
import { resultText } from '../logic/handoffs'
import type { NextStepsProps } from './toolHost'

/** The one step after a result in the other apps: copy it. Insights actions, notes and Winston do not apply there. */
export function CopyResult({ tool, context, data, asOf }: NextStepsProps) {
  const [said, setSaid] = useState('')
  const copy = () => {
    // Over plain http (not localhost) there is no clipboard.
    if (!navigator.clipboard) { setSaid('Copying needs an https or localhost address.'); return }
    void navigator.clipboard.writeText(resultText(tool.title, context.line, data, asOf)).then(() => setSaid('Copied, with how it was worked out.'), () => setSaid('The result could not be copied.'))
  }
  return (
    <section className="stack" aria-label="Next steps">
      <div><Button icon={Copy} variant="secondary" className="btn--small" onClick={copy}>Copy result</Button></div>
      <p role="status" className="muted">{said}</p>
    </section>
  )
}
