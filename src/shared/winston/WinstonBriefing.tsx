import { useId, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { Mascot } from '../ui/Mascot'
import { useWorkspace } from '../workspace/useWorkspace'
import { deviceStore } from '../data/deviceStorage'
import { X } from '../ui/icons'
import { DIGEST_KEY, digestLine, itemText, parseDigestDay, safeBriefingRoute, severityLabel, severityTone, shouldShowDigest, split, summaryLine } from './briefing'
import { useBriefing, useDismissed } from './useBriefing'

/**
 * Winston's briefing (Winston everywhere, X4): up to five one-sentence items from the server's rules, each with the rule that raised it and one next step. `inbox` also lists what the
 * person dismissed, so nothing is lost. Dismissals live on this device. A quiet day says so. Nothing here uses a model, so it works with no key.
 */
export function WinstonBriefing({ inbox = false }: { inbox?: boolean }) {
  const { user } = useWorkspace()
  const enabled = (user?.permissions ?? []).includes('PORTFOLIO.READ')
  const query = useBriefing(enabled)
  const { dismissed, dismiss, restore } = useDismissed()
  const navigate = useNavigate()
  const headingId = useId()
  const [digestDay, setDigestDay] = useState<string | null>(() => parseDigestDay(deviceStore()?.getItem(DIGEST_KEY) ?? null))
  if (!enabled || query.isError) return null
  if (query.isPending) return null
  const { shown, hidden } = split(query.data.data.items, dismissed)
  const today = query.data.data.asOf
  const canAct = (user?.permissions ?? []).includes('ACTIONS.WRITE')
  return (
    <Card labelledBy={headingId}>
      <div className="briefing__head">
        <Mascot pose="thinking" size={64} />
        <h2 id={headingId}>{inbox ? 'What Winston has Flagged' : 'Winston’s Briefing'}</h2>
      </div>
      <p className="muted" role="status">{summaryLine(shown.length)} As of {query.data.data.asOf}.</p>
      {!inbox && shouldShowDigest(digestDay, today, shown.length) && (
        <p className="briefing__digest">
          {digestLine(shown)}{' '}
          <Button variant="secondary" className="tip__got" onClick={() => { setDigestDay(today); try { deviceStore()?.setItem(DIGEST_KEY, today) } catch { /* a blocked store only means the digest shows again */ } }}>Got It!</Button>
        </p>
      )}
      {shown.length === 0 && <div className="empty"><Mascot pose="idea" size={72} /></div>}
      <ul className="briefing__list">
        {shown.map((i) => {
          const route = safeBriefingRoute(i.route)
          const text = itemText(i)
          return (
            <li key={i.code} className="briefing__item">
              <span className={`badge badge--${severityTone(i.severity)} briefing__badge`}>{severityLabel(i.severity)}</span>
              <div className="briefing__body">
                <p className="briefing__text">{text}</p>
                <p className="briefing__rule">{i.rule}</p>
                <div className="briefing__actions">
                  {route && <Link className="btn btn--secondary btn--small" to={route} aria-label={`Open: ${text}`}>Open</Link>}
                  {i.proposal === 'CREATE_ACTION' && i.exceptionId && canAct && (
                    <Button variant="secondary" className="btn--small" onClick={() => void navigate('/work', { state: { draftException: { exceptionId: i.exceptionId, propertyId: i.propertyId, title: i.subject ?? i.text } } })}>Draft an action</Button>
                  )}
                </div>
              </div>
              <button type="button" className="icon-btn briefing__dismiss" aria-label={`Dismiss: ${text}`} title="Dismiss" onClick={() => dismiss(i.code)}><X aria-hidden="true" /></button>
            </li>
          )
        })}
      </ul>
      {inbox && hidden.length > 0 && (
        <>
          <h3>Dismissed on this device</h3>
          <ul className="plain-list">
            {hidden.map((i) => <li key={i.code}>{itemText(i)} <Button variant="tertiary" onClick={() => restore(i.code)}>Show again</Button></li>)}
          </ul>
        </>
      )}
      {!inbox && hidden.length > 0 && <p className="muted">{hidden.length} dismissed. They are listed under Work.</p>}
    </Card>
  )
}
