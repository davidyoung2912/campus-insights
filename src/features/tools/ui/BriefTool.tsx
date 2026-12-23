import { useId, useState, useSyncExternalStore } from 'react'
import { pageRows } from '../../../shared/tools/pageRows'
import { Button } from '../../../shared/ui/Button'
import { briefingText } from '../logic/figures'
import { NO_FIGURES, usePageFigures } from './usePageFigures'
import type { ToolViewProps } from './toolViews'
import { Copy } from '../../../shared/ui/icons'

export default function BriefTool({ context }: ToolViewProps) {
  const figures = usePageFigures()
  const tables = useSyncExternalStore(pageRows.subscribe, pageRows.get)
  const [said, setSaid] = useState('')
  const id = useId()
  if (figures.cards.length === 0 && !figures.plain?.length && tables.length === 0) return <p>{NO_FIGURES}</p>
  const text = briefingText(context.pageTitle ?? 'Campus Insights', context.line, figures, tables)
  const copy = () => {
    // Over plain http (not localhost) there is no clipboard; the box below can still be selected and copied by hand.
    if (!navigator.clipboard) { setSaid('Copying needs an https or localhost address. Select the text below instead.'); return }
    void navigator.clipboard.writeText(text).then(() => setSaid('Copied.'), () => setSaid('The text could not be copied. Select it below instead.'))
  }
  return (
    <div className="stack tool-card">
      <div><Button icon={Copy} onClick={copy}>Copy the briefing</Button></div>
      <p role="status">{said}</p>
      <label htmlFor={id}>The briefing</label>
      <textarea id={id} className="field__input tool-brief" readOnly rows={12} value={text} />
    </div>
  )
}
