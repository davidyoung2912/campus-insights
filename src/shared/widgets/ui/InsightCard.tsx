import { HowWeDoThis } from '../../knowledge/HowWeDoThis'
import { Link } from 'react-router'
import type { MycroftChartMarker, Recommendation } from '../../api/types'
import { ListChecks } from '../../ui/icons'
import { buildInsightCard } from '../logic/insightCard'
import { draftOf, labelHelp, labelWord, orderedEvidence, playbookWords, roleWords, wordingNote } from '../logic/recommendation'

/**
 * The shared insight card (Phase 27 C9): the same nine answers, in the same order, under every chart that offers next steps. Each row is a term and its description, so a screen reader reads
 * them as pairs. Below it the evidence lines (each labelled Known, Indicated, Possible or Unknown), the steps with a Draft an Action link (the person reviews and saves; nothing is created
 * here) and the limits. It states what was measured and what to check, never why, and promises no result.
 */
export function InsightCard({ rec, marks, monitored }: { rec: Recommendation; marks: readonly MycroftChartMarker[]; monitored: boolean }) {
  const card = buildInsightCard(rec, marks, monitored)
  return (
    <article className="insight-card" aria-label="Insight card">
      <dl className="insight-card__rows">
        {card.rows.map((r) => (
          <div key={r.key} className={`insight-card__row${r.tone ? ` insight-card__row--${r.tone}` : ''}`}>
            <dt>{r.label}</dt>
            <dd>{r.text}</dd>
          </div>
        ))}
      </dl>
      {rec.evidence.length > 0 && (
        <details className="fold">
          <summary><h5>Evidence ({rec.evidence.length})</h5></summary>
          <ul className="plain-list">
            {orderedEvidence(rec.evidence).map((e) => (
              <li key={`${e.label}|${e.text}`}>
                <span className="chip" title={labelHelp(e.label)}>{labelWord(e.label)}</span> {e.route ? <Link to={e.route}>{e.text}</Link> : e.text}
              </li>
            ))}
          </ul>
        </details>
      )}
      {card.steps.length > 0 && <p className="muted">{wordingNote(rec)}</p>}
      {card.steps.length > 0 && (
        <ol className="plain-list">
          {card.steps.map((s) => (
            <li key={s.playbookCode}>
              <strong>{s.title}</strong>
              <p>{s.stepText}</p>
              {playbookWords(s) && <details className="fold"><summary><h5>Playbook wording</h5></summary><p>{playbookWords(s)}</p></details>}
              <HowWeDoThis playbookCode={s.playbookCode} />
              <p className="muted">Owner: {roleWords(s.ownerRoleCode)}. {s.dueReason}</p>
              <Link className="chip" to="/work" state={draftOf(s)}><ListChecks aria-hidden="true" focusable="false" className="btn__icon" /> Draft an Action</Link>
            </li>
          ))}
        </ol>
      )}
      {rec.hypotheses.length > 0 && (
        <ul className="plain-list">
          {rec.hypotheses.map((h) => <li key={`${h.label}|${h.text}`}><span className="chip" title={labelHelp(h.label)}>{labelWord(h.label)}</span> {h.text}</li>)}
        </ul>
      )}
    </article>
  )
}
