import { useState } from 'react'
import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { History } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { activityTimeline } from '../logic/pictures'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftActivity } from '../hooks/useMycroft'
import { ACTIVITY_KINDS, ACTIVITY_WINDOWS, activityKindLabel, activityRoute, severityView } from '../logic/mycroftModel'

const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'medium' })

/** What Mycroft has done, newest first: changes it saw, checks it ran, findings it opened or recovered, bell items it sent, Simulator runs and administrator changes. */
export default function MycroftActivityScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const [kind, setKind] = useState('')
  const [hours, setHours] = useState('24')
  const activity = useMycroftActivity(kind, Number(hours))
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft activity" subtext="What Mycroft has done" icon={History} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const items = activity.data?.data.items ?? []
  return (
    <>
      <PageHeader title="Mycroft activity" subtext="What Mycroft has done, newest first" icon={History} back />
      <div className="page">
        <Picture id="mycroft-activity" data={activityTimeline(items)} />
        <section aria-labelledby="activity-heading" className="page__section">
          <h3 id="activity-heading">Timeline</h3>
          <p className="muted">Each line is one thing Mycroft did or saw. A line about a finding opens the findings page.</p>
          <SelectField label="Kind" value={kind} options={ACTIVITY_KINDS} emptyLabel="Everything" onChange={setKind} />
          <SelectField label="Window" value={hours} options={ACTIVITY_WINDOWS} onChange={setHours} />
          {activity.isPending && <p role="status">Loading the timeline&hellip;</p>}
          {activity.isError && <Banner kind="danger" title="The timeline could not be loaded">Try again shortly.</Banner>}
          {activity.data && items.length === 0 && <Card><MycroftArt pose="mycroft-checklist" size={96} /><p>Nothing happened in this window. Try a wider one, or run a scenario from the Simulator.</p></Card>}
          {items.length > 0 && (
            <ul className="list" aria-label="Activity">
              {items.map((i, n) => {
                const to = activityRoute(i)
                const sev = i.severityCode ? severityView(i.severityCode) : null
                return (
                  <li key={i.atUtc + ':' + n} className="list__row">
                    <span className="badge badge--info">{activityKindLabel(i.kind)}</span>{' '}
                    {to ? <Link to={to}><strong>{i.title}</strong></Link> : <strong>{i.title}</strong>}
                    {sev && <> <span className={'badge badge--' + sev.tone}>{sev.label}</span></>}
                    <span className="muted"> {i.propertyCode ?? ''} {when(i.atUtc)}</span>
                    {i.detail && <p className="muted">{i.detail}</p>}
                  </li>
                )
              })}
            </ul>
          )}
        </section>
      </div>
    </>
  )
}
