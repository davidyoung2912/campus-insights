import type { CrewPerformanceData, CrewScorecardData } from '../api/types'
import { measureCounts, measureValue, performanceSummary, scorecardHeading, smallSampleNote } from '../../domain/crewPerformance'
import { Card } from './Card'

function Scorecard({ card }: { card: CrewScorecardData }) {
  return (
    <li className="card-item">
      <h3>{scorecardHeading(card)}</h3>
      {card.smallSample && <p className="muted">{smallSampleNote}</p>}
      <dl className="crew-measures">
        {card.measures.map((m) => (
          <div key={m.code}>
            <dt>{m.title} <span className="muted">({m.code})</span></dt>
            <dd>
              <strong>{measureValue(m)}</strong> <span className="muted">{measureCounts(m)}</span>
              <span className="muted"> {m.basis}</span>
            </dd>
          </div>
        ))}
      </dl>
    </li>
  )
}

/** Campus Crew measures (CRW6): the overall row, then one per company when the server sent them. Presentation only; every figure is the server's. */
export function CrewScorecards({ data, heading, headingId }: { data: CrewPerformanceData; heading: string; headingId: string }) {
  return (
    <Card labelledBy={headingId}>
      <h2 id={headingId}>{heading}</h2>
      <p role="status"><strong>{performanceSummary(data)}</strong></p>
      <p className="muted">From {data.from} to {data.to}. {data.note}</p>
      <ul className="card-list">
        <Scorecard card={data.overall} />
        {data.companies.map((c) => <Scorecard key={c.companyId ?? c.companyName} card={c} />)}
      </ul>
    </Card>
  )
}
