import { Card } from '../ui/Card'

/** Who the person works with and how: a heading for each, then what passes between them. */
export type Together = readonly (readonly [who: string, what: string])[]

export function WorkingTogether({ rows, note }: { rows: Together; note?: string }) {
  return (
    <section aria-labelledby="pi-together">
      <h2 id="pi-together">Who you work with, and how</h2>
      {note && <p className="muted">{note}</p>}
      <div className="persona__pair">
        {rows.map(([who, what]) => <Card key={who}><h3>{who}</h3><p>{what}</p></Card>)}
      </div>
    </section>
  )
}
