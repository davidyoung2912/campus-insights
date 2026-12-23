import { useId, useState } from 'react'
import type { Shelf } from '../domain/tools/catalogue.gen'

/** Every tool an app's drawer can offer, searchable. Each shelf is a disclosure; typing a word opens the ones that match. */
export function ToolCatalogueBrowser({ shelves }: { shelves: readonly Shelf[] }) {
  const [text, setText] = useState('')
  const id = useId()
  const words = text.toLowerCase().split(/\s+/).filter(Boolean)
  const found = shelves
    .map((s) => ({ ...s, tools: s.tools.filter(([, title, summary]) => words.every((w) => `${title} ${summary} ${s.title}`.toLowerCase().includes(w))) }))
    .filter((s) => s.tools.length > 0)
  const shown = new Set(found.flatMap((s) => s.tools.map(([code]) => code))).size
  return (
    <div className="stack">
      <div className="field">
        <label htmlFor={id}>Search the tools</label>
        <input id={id} type="search" value={text} onChange={(e) => setText(e.target.value)} placeholder="Try deadline, draft or rent" />
      </div>
      <p className="muted" role="status">{shown === 0 ? 'No tool matches those words.' : `${shown} ${shown === 1 ? 'tool' : 'tools'} shown.`}</p>
      {found.map((s, i) => (
        <details key={s.title + (words.length ? '-found' : '')} open={words.length > 0 || i === 0}>
          <summary><strong>{s.title}</strong> · {s.tools.length}</summary>
          <ul className="mk-grid mk-grid--3">{s.tools.map(([code, title, summary]) => <li key={code} className="mk-tile"><h3>{title}</h3><p>{summary}</p></li>)}</ul>
        </details>
      ))}
    </div>
  )
}
