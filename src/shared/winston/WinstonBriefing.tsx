import { useId, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { LISTS } from '../tools/listColumns'
import { useReportRows } from '../tools/useReportRows'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { Mascot } from '../ui/Mascot'
import { useWorkspace } from '../workspace/useWorkspace'
import { deviceStore } from '../data/deviceStorage'
import { X, ThumbsUp, ArrowRight, ListPlus, AlarmClock, BellOff, ChevronUp, ChevronDown, Eye, Bell } from '../ui/icons'
import { DIGEST_KEY, HOME_BRIEFING_ITEMS, SNOOZE_DAYS, canMute, digestLine, dismiss, itemText, kindLabel, kindOf, mute, parseDigestDay, restore, safeBriefingRoute, severityLabel, severityTone, shouldShowDigest, snooze, split, summaryLine, unmute } from './briefing'
import { useAlertPrefs, useBriefing } from './useBriefing'

/**
 * Winston's briefing (Winston everywhere, X4): one-sentence items from the server's rules, each with the rule that raised it and one next step. An item can be dismissed, snoozed or its
 * kind muted; `inbox` lists what was put aside, so nothing is lost. A quiet day says so. Nothing here uses a model, so it works with no key.
 */
export function WinstonBriefing({ inbox = false }: { inbox?: boolean }) {
  const { user } = useWorkspace()
  // Every signed-in person: the server reads each source only with the permission its own screen needs.
  const enabled = !!user
  const query = useBriefing(enabled)
  const { prefs, loading, canEdit, save, failed } = useAlertPrefs()
  const [later, setLater] = useState<string | null>(null)
  const navigate = useNavigate()
  const headingId = useId()
  const listId = useId()
  const [all, setAll] = useState(false)
  const [digestDay, setDigestDay] = useState<string | null>(() => parseDigestDay(deviceStore()?.getItem(DIGEST_KEY) ?? null))
  // Waits for the saved choices too, so a snoozed item does not flash up and vanish.
  const ready = enabled && !query.isError && !query.isPending && !loading && query.data !== undefined
  const today = ready ? query.data.data.asOf : ''
  const { shown, hidden } = split(ready ? query.data.data.items : [], prefs, today)
  // On Alerts the drawer's list tools work on what is flagged (sort my day, a list summary).
  useReportRows(LISTS.alerts[0], LISTS.alerts[1],
    inbox ? shown.map((i) => ({ title: itemText(i), severity: severityLabel(i.severity), rule: i.rule })) : [])
  if (!ready) return null
  // Items arrive most severe first, so the ones kept back on Home are the least urgent.
  const listed = inbox || all ? shown : shown.slice(0, HOME_BRIEFING_ITEMS)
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
          <Button icon={ThumbsUp} variant="secondary" className="tip__got" onClick={() => { setDigestDay(today); try { deviceStore()?.setItem(DIGEST_KEY, today) } catch { /* a blocked store only means the digest shows again */ } }}>Got It!</Button>
        </p>
      )}
      {shown.length === 0 && <div className="empty"><Mascot pose="idea" size={72} /></div>}
      <ul id={listId} className="briefing__list">
        {listed.map((i) => {
          const route = safeBriefingRoute(i.route)
          const text = itemText(i)
          return (
            <li key={i.code} className="briefing__item">
              <span className={`badge badge--${severityTone(i.severity)} briefing__badge`}>{severityLabel(i.severity)}</span>
              <div className="briefing__body">
                <p className="briefing__text">{text}</p>
                <p className="briefing__rule">{i.rule}</p>
                <div className="briefing__actions">
                  {route && <Link className="btn btn--secondary btn--small" to={route} aria-label={`Open: ${text}`}><ArrowRight aria-hidden="true" focusable="false" className="btn__icon" />Open</Link>}
                  {i.proposal === 'CREATE_ACTION' && i.exceptionId && canAct && (
                    <Button icon={ListPlus} variant="secondary" className="btn--small" onClick={() => void navigate('/work', { state: { draftException: { exceptionId: i.exceptionId, propertyId: i.propertyId, title: i.subject ?? i.text } } })}>Draft an action</Button>
                  )}
                  {canEdit && (
                    <Button icon={AlarmClock} variant="secondary" className="btn--small" aria-expanded={later === i.code} aria-label={`Snooze or mute: ${text}`} onClick={() => setLater(later === i.code ? null : i.code)}>Later</Button>
                  )}
                </div>
                {canEdit && later === i.code && (
                  <div className="briefing__actions" role="group" aria-label={`Snooze or mute: ${text}`}>
                    {SNOOZE_DAYS.map((days) => (
                      <Button icon={AlarmClock} key={days} variant="secondary" className="btn--small" onClick={() => { setLater(null); save(snooze(prefs, i.code, days, today)) }}>{days === 1 ? 'Snooze 1 day' : `Snooze ${days} days`}</Button>
                    ))}
                    {canMute(i) && <Button icon={BellOff} variant="secondary" className="btn--small" onClick={() => { setLater(null); save(mute(prefs, kindOf(i.code))) }}>Mute {kindLabel(kindOf(i.code)).toLowerCase()}</Button>}
                  </div>
                )}
              </div>
              {canEdit && <button type="button" className="icon-btn briefing__dismiss" aria-label={`Dismiss: ${text}`} title="Dismiss" onClick={() => save(dismiss(prefs, i.code))}><X aria-hidden="true" /></button>}
            </li>
          )
        })}
      </ul>
      {!inbox && shown.length > HOME_BRIEFING_ITEMS && (
        <Button icon={all ? ChevronUp : ChevronDown} variant="tertiary" aria-expanded={all} aria-controls={listId} onClick={() => setAll(!all)}>{all ? 'Show fewer' : `Show all ${shown.length}`}</Button>
      )}
      {failed && <p role="alert">That choice could not be saved.</p>}
      {inbox && hidden.length > 0 && (
        <>
          <h3>Put aside</h3>
          <ul className="plain-list">
            {hidden.map((i) => (
              <li key={i.code}>
                {itemText(i)}{' '}
                {canMute(i) && prefs.muted.includes(kindOf(i.code))
                  ? <span className="muted">Muted.</span>
                  : <Button icon={Eye} variant="secondary" className="btn--small" onClick={() => save(restore(prefs, i.code))}>Show again</Button>}
              </li>
            ))}
          </ul>
        </>
      )}
      {inbox && prefs.muted.length > 0 && (
        <>
          <h3>Muted</h3>
          <div className="briefing__actions">
            {prefs.muted.map((kind) => <Button icon={Bell} key={kind} variant="secondary" className="btn--small" onClick={() => save(unmute(prefs, kind))}>Unmute {kindLabel(kind).toLowerCase()}</Button>)}
          </div>
        </>
      )}
      {!inbox && hidden.length > 0 && <p className="muted">{hidden.length} put aside. They are listed under <Link to="/alerts">Alerts</Link>.</p>}
    </Card>
  )
}
