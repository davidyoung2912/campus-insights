import { Link, useLocation } from 'react-router'
import { Lightbulb } from '../../ui/icons'
import { canUseAssistant } from '../../workspace/access'
import { useWorkspace } from '../../workspace/useWorkspace'
import type { ChartSeriesInput } from '../logic/chart'
import type { Insight } from '../logic/chartInsight'
import { contributors, nextSteps } from '../logic/chartNextSteps'
import { buildHandoff } from '../logic/winstonHandoff'

/**
 * The drill-down under the active observation: the drawn points it is about (with each one's change or share) and up to three suggested next steps.
 * Steps are suggestions from fixed rules over the numbers on screen, not findings about cause, and the Winston step shows only to people who may use it.
 */
export function InsightDetail({ insight, series, title, metricCode }: { insight: Insight; series: readonly ChartSeriesInput[]; title: string; metricCode?: string }) {
  const { user } = useWorkspace()
  const { pathname } = useLocation()
  const rows = contributors(series, insight.marks)
  const allowAsk = canUseAssistant(user?.permissions ?? [])
  const steps = nextSteps(insight, series).filter((s) => s.kind !== 'ask' || allowAsk)
  if (rows.length === 0 && steps.length === 0) return null
  const showChange = rows.some((r) => r.change !== null)
  const showShare = rows.some((r) => r.share !== null)
  const multi = new Set(rows.map((r) => r.series)).size > 1
  return (
    <div className="insight-detail">
      {rows.length > 0 && (
        <div className="table-wrap">
          <table className="table insight-detail__table">
            <caption className="insight-detail__cap">Behind this observation</caption>
            <thead><tr><th scope="col">Point</th>{multi && <th scope="col">Series</th>}<th scope="col" className="num">Value</th>{showChange && <th scope="col" className="num">Change</th>}{showShare && <th scope="col" className="num">Share</th>}</tr></thead>
            <tbody>
              {rows.map((r, i) => (
                <tr key={`${r.series}-${r.label}-${i}`}>
                  <th scope="row">{r.route && /^\/(?!\/)/.test(r.route) ? <Link to={r.route}>{r.label}</Link> : r.label}</th>
                  {multi && <td>{r.series}</td>}
                  <td className="num">{r.value}</td>
                  {showChange && <td className="num">{r.change ?? '–'}</td>}
                  {showShare && <td className="num">{r.share ?? '–'}</td>}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {steps.length > 0 && (
        <div className="insight-detail__steps">
          <p className="insight-detail__cap insight-detail__cap--steps"><Lightbulb aria-hidden="true" className="insight-detail__bulb" /> Suggested next steps <span className="muted">(suggestions from the numbers shown, not findings about cause)</span></p>
          <ol>
            {steps.map((s) => (
              <li key={s.label} className={`insight-step insight-step--${s.kind}`}>
                {s.route ? <Link to={s.route} state={s.kind === 'ask' ? { handoff: buildHandoff(title, insight, series, metricCode ?? null, pathname) } : undefined} className="insight-step__link">{s.label}</Link> : <strong>{s.label}</strong>}
                <span className="muted"> {s.text}</span>
              </li>
            ))}
          </ol>
        </div>
      )}
    </div>
  )
}
