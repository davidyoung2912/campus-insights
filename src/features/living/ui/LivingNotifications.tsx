import { useId, useState } from 'react'
import type { NotificationPrefsData } from '../../../shared/api/types'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { BellOff, ChevronDown, ChevronUp, Lock, Save } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { CATEGORY_LABELS, CHANNEL_LABELS, hourLabel, minutesToTime, OUTCOME_LABELS, timeToMinutes } from '../domain/touchpointView'
import { useDeliveryLog, useNotificationPrefs, useSaveNotificationPrefs } from '../hooks/useTouchpoints'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { quietPicture } from '../domain/residentPictures'

const key = (category: string, channel: string) => `${category}:${channel}`
const LOG_SHOWN = 12

function PrefsForm({ data }: { data: NotificationPrefsData }) {
  const startId = useId()
  const endId = useId()
  const save = useSaveNotificationPrefs()
  const [on, setOn] = useState<Record<string, boolean>>(() => Object.fromEntries(data.preferences.map((p) => [key(p.category, p.channel), p.on])))
  const [start, setStart] = useState(minutesToTime(data.quietStartMinute))
  const [end, setEnd] = useState(minutesToTime(data.quietEndMinute))
  const [saved, setSaved] = useState(false)
  const locked = new Set(data.preferences.filter((p) => p.locked).map((p) => key(p.category, p.channel)))
  const startMin = timeToMinutes(start)
  const endMin = timeToMinutes(end)
  const invalid = startMin === null || endMin === null

  const submit = () => {
    if (startMin === null || endMin === null) return
    setSaved(false)
    save.mutate(
      { preferences: data.preferences.map((p) => ({ category: p.category, channel: p.channel, on: locked.has(key(p.category, p.channel)) ? true : Boolean(on[key(p.category, p.channel)]) })), quietStartMinute: startMin, quietEndMinute: endMin },
      { onSuccess: () => setSaved(true) },
    )
  }

  return (
    <form onSubmit={(e) => { e.preventDefault(); submit() }} noValidate className="stack">
      <Card labelledBy="lv-pref-h">
        <h2 id="lv-pref-h">How you want to be told</h2>
        <p className="muted">Everything always reaches your updates in the app. Push, text message and email are simulated in this demonstration: nothing is sent anywhere.</p>
        <div className="table-wrap">
          <table className="living-prefs">
            <caption className="visually-hidden">Choose how each kind of update reaches you</caption>
            <thead>
              <tr><th scope="col">Kind of update</th>{data.channels.map((c) => <th key={c.code} scope="col">{CHANNEL_LABELS[c.code] ?? c.label}</th>)}</tr>
            </thead>
            <tbody>
              {data.categories.map((cat) => (
                <tr key={cat.code}>
                  <th scope="row">{CATEGORY_LABELS[cat.code] ?? cat.label}<span className="muted living-prefs__note">{cat.description}</span></th>
                  {data.channels.map((ch) => {
                    const k = key(cat.code, ch.code)
                    const isLocked = locked.has(k)
                    return (
                      <td key={ch.code}>
                        <input type="checkbox" checked={isLocked ? true : Boolean(on[k])} disabled={isLocked} onChange={(e) => setOn((prev) => ({ ...prev, [k]: e.target.checked }))}
                          aria-label={`${CATEGORY_LABELS[cat.code] ?? cat.label} by ${CHANNEL_LABELS[ch.code] ?? ch.label}${isLocked ? ', always on' : ''}`} />
                        {isLocked && <Lock aria-hidden="true" className="living-prefs__lock" />}
                      </td>
                    )
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <p className="muted">A padlock means the choice is fixed. Urgent updates always reach you, and so does everything in the app.</p>
      </Card>
      <Card labelledBy="lv-quiet-h">
        <h2 id="lv-quiet-h">Quiet hours</h2>
        <p className="muted">Push, text message and email wait until quiet hours end. Urgent updates ignore them.</p>
        <div className="row">
          <div className="field"><div className="field__top"><label htmlFor={startId}>Quiet from</label></div><input id={startId} type="time" className="field__input" value={start} onChange={(e) => setStart(e.target.value)} /></div>
          <div className="field"><div className="field__top"><label htmlFor={endId}>Quiet until</label></div><input id={endId} type="time" className="field__input" value={end} onChange={(e) => setEnd(e.target.value)} /></div>
        </div>
        {invalid && <p className="field__error" role="alert">Enter both times, for example 22:00 and 07:00.</p>}
        {start === end && !invalid && <p className="muted">The two times are the same, so there are no quiet hours.</p>}
      </Card>
      <div role="status" aria-live="polite">{saved && <Banner kind="success" title="Saved" />}</div>
      {save.error && <Banner kind="warning" title="Not saved"><p>{isApiError(save.error) ? save.error.message : 'That did not go through. Nothing was changed.'}</p></Banner>}
      <p className="row"><Button icon={Save} type="submit" disabled={invalid || save.isPending}>{save.isPending ? 'Saving…' : 'Save my choices'}</Button></p>
    </form>
  )
}

function DeliveryLog() {
  const log = useDeliveryLog()
  const [all, setAll] = useState(false)
  if (log.status === 'pending') return <PageLoading label="Loading what would be sent" />
  if (!log.data) return <Banner kind="warning" title="The list of what would be sent could not load"><p>Nothing was changed.</p></Banner>
  const rows = all ? log.data.entries : log.data.entries.slice(0, LOG_SHOWN)
  return (
    <Card labelledBy="lv-log-h">
      <h2 id="lv-log-h">What would be sent</h2>
      <p className="muted">{log.data.note}</p>
      <div className="table-wrap">
        <table className="living-log">
          <caption className="visually-hidden">What would have been sent for each update under your current choices</caption>
          <thead><tr><th scope="col">Update</th><th scope="col">Channel</th><th scope="col">What would happen</th><th scope="col">When</th></tr></thead>
          <tbody>
            {rows.map((e, i) => (
              <tr key={`${e.touchpointId}-${e.channel}-${i}`}>
                <th scope="row">{e.title}</th>
                <td>{CHANNEL_LABELS[e.channel] ?? e.channel}</td>
                <td>{OUTCOME_LABELS[e.outcome] ?? e.outcome}</td>
                <td>{e.on} at {hourLabel(e.hour)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {log.data.entries.length > LOG_SHOWN && (
        <p className="row"><Button icon={all ? ChevronUp : ChevronDown} variant="secondary" aria-expanded={all} onClick={() => setAll((v) => !v)}>{all ? 'Show fewer' : `Show all ${log.data.entries.length}`}</Button></p>
      )}
    </Card>
  )
}

/** Notification choices: which kinds of update reach the resident on which channel, quiet hours, and a log of what would have been sent. All rules are the server's. */
export default function LivingNotifications() {
  const prefs = useNotificationPrefs()
  const ask = useHelpAboutPictures()
  return (
    <>
      <PageHeader title="How you are told" subtext="Choose how updates reach you" icon={BellOff} back />
      <div className="page">
        {prefs.status === 'pending' && <PageLoading label="Loading your choices" />}
        {prefs.status === 'error' && <Banner kind="warning" title="Your choices could not load"><p>Nothing was changed.</p></Banner>}
        {prefs.data && <Picture id="living-quiet" data={quietPicture(prefs.data)} points={[]} onAsk={ask} />}
        {prefs.data && <PrefsForm data={prefs.data} />}
        <DeliveryLog />
      </div>
    </>
  )
}
