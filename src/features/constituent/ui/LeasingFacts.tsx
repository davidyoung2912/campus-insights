import type { LeasingPropertyDetail } from '../../../shared/api/types'
import { Card } from '../../../shared/ui/Card'
import { formatDay } from '../domain/familyTasks'
import { factGroups, factText, nearbyText } from '../domain/leasingFacts'

/** A property's dated facts, nearby places and the approved answers built from them (LSG9). A fee is shown with its period and never added up. */
export function PropertyFacts({ d }: { d: LeasingPropertyDetail }) {
  return (
    <>
      <Card labelledBy="ls-facts-h">
        <h2 id="ls-facts-h">Fees, utilities and policies</h2>
        <p className="muted">Published figures, each with its review date. They are not added into a total, and a person confirms them before you apply.{d.reviewedOn ? ` This listing was last reviewed ${formatDay(d.reviewedOn)}.` : ''}</p>
        {factGroups(d.facts).map((g) => (
          <section key={g.topic} id={`fact-${g.topic}`} aria-label={g.label}>
            <h3>{g.label}</h3>
            <ul>{g.facts.map((f) => <li key={f.code}><strong>{f.label}</strong>: {factText(f)} <span className="muted">Reviewed {formatDay(f.reviewedOn)}.</span></li>)}</ul>
          </section>
        ))}
        {d.facts.length === 0 && <p>Nothing is published yet. Ask a person.</p>}
      </Card>
      {d.nearby.length > 0 && (
        <Card labelledBy="ls-near-h">
          <h2 id="ls-near-h">Nearby</h2>
          <p className="muted">Estimated times. No area is scored or ranked.</p>
          <ul>{d.nearby.map((n) => <li key={n.name}>{nearbyText(n)} <span className="muted">{n.source}, reviewed {formatDay(n.reviewedOn)}.</span></li>)}</ul>
        </Card>
      )}
      {d.answers.length > 0 && (
        <Card labelledBy="ls-qa-h">
          <h2 id="ls-qa-h">Questions about {d.name}</h2>
          {d.answers.map((a) => (
            <details key={a.topic}>
              <summary>{a.question}</summary>
              <p>{a.answer}</p>
              <p className="muted">Reviewed {formatDay(a.reviewedOn)}. <a href={`#fact-${a.topic}`}>See the published facts</a></p>
            </details>
          ))}
        </Card>
      )}
    </>
  )
}
