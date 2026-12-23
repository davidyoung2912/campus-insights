import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Button } from '../../../shared/ui/Button'
import { Radar, RefreshCw } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { sourceBars } from '../logic/pictures'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftEvents, useMycroftQuarantine, useMycroftSources, useReplayEvent } from '../hooks/useMycroft'
import { canReplay } from '../logic/consoleModel'
import { EVENT_CATEGORIES, changedText, eventTypeLabel, processingView, quarantineReason, shortLsn } from '../logic/mycroftModel'

/** The newest events Mycroft has accepted, and the changes it set aside instead of guessing at them. */
export default function MycroftEventsScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const [source, setSource] = useState('')
  const [category, setCategory] = useState('')
  const events = useMycroftEvents(source, category)
  const quarantine = useMycroftQuarantine()
  const sources = useMycroftSources()
  const replay = useReplayEvent()
  const onAsk = useAskAboutMark('Mycroft events')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft events" subtext="Accepted events and quarantine" icon={Radar} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const sourceOptions = (sources.data?.data.items ?? []).map((s) => ({ value: s.sourceCode, label: s.sourceCode }))
  return (
    <>
      <PageHeader title="Mycroft events" subtext="What Mycroft has noticed, newest first" icon={Radar} back />
      <div className="page">
        {sources.data && <Picture id="mycroft-source-events" data={sourceBars(sources.data.data.items)} onAsk={onAsk} />}
        <section aria-labelledby="events-heading" className="page__section">
          <h3 id="events-heading">Accepted events</h3>
          <p className="muted">One event for each change to a watched table. An update shows which columns changed. Nothing here is a finding yet: findings come from rules.</p>
          <SelectField label="Source" value={source} options={sourceOptions} emptyLabel="Every source" onChange={setSource} />
          <SelectField label="Kind of event" value={category} options={EVENT_CATEGORIES.map((c) => ({ value: c.value, label: c.label }))} emptyLabel="Every kind" onChange={setCategory} />
          {events.isError && <Banner kind="danger" title="Events could not be loaded">Try again shortly.</Banner>}
          {replay.isSuccess && <Banner kind="success" title="Put back for another pass">The planner will read that event again. Replay sends no notification itself: a notification is written only for a person newly added to a finding's audience, so a replay that reaches the same result tells no one.</Banner>}
          {replay.isError && <Banner kind="danger" title="That event could not be replayed">{isApiError(replay.error) ? replay.error.message : 'Try again shortly.'}</Banner>}
          {events.data && events.data.data.items.length === 0 && (
            <Card><MycroftArt pose="searching-together" size={160} /><p>No events yet. Change a row in a watched table, such as a work order's status, and it appears here within a few seconds.</p></Card>
          )}
          {events.data && events.data.data.items.length > 0 && (
            <ManagedTable
              tableId="mycroft-events"
              title="Accepted events"
              guideOnly
              columns={[
                { key: 'when', label: 'Accepted', dataType: 'DATE' },
                { key: 'what', label: 'What happened', dataType: 'TEXT' },
                { key: 'entity', label: 'Entity', dataType: 'TEXT' },
                { key: 'property', label: 'Property', dataType: 'TEXT' },
                { key: 'changed', label: 'Changed columns', dataType: 'TEXT' },
                { key: 'status', label: 'Processing', dataType: 'TEXT' },
                { key: 'replay', label: 'Replay', dataType: 'TEXT' },
              ]}
              rows={events.data.data.items.map((e) => ({
                id: e.id,
                code: e.processingStatus,
                when: e.ingestedAtUtc,
                what: eventTypeLabel(e.typeCode),
                entity: e.entityCode ?? (e.entityId ? `${e.entityType ?? 'Item'} ${e.entityId.slice(0, 8)}` : e.entityType ?? ''),
                property: e.propertyCode ?? '',
                changed: changedText(e.changedColumns),
                status: processingView(e.processingStatus).label,
                replay: canReplay(e.processingStatus) ? 'yes' : '',
              }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => {
                if (c.key === 'status') return <span className={`badge badge--${processingView(String(r.code)).tone}`}>{String(r.status)}</span>
                if (c.key === 'replay') return r.replay ? <Button variant="tertiary" icon={RefreshCw} disabled={replay.isPending} onClick={() => replay.mutate(String(r.id))}>Replay</Button> : undefined
                return undefined
              }}
            />
          )}
        </section>
        <section aria-labelledby="quarantine-heading" className="page__section">
          <h3 id="quarantine-heading">Set aside for review</h3>
          <p className="muted">A change that does not match the registry is kept here rather than guessed at.</p>
          {quarantine.isError && <p role="alert">The quarantine could not be loaded.</p>}
          {quarantine.data && quarantine.data.data.items.length === 0 && <p>Nothing has been set aside.</p>}
          {quarantine.data && quarantine.data.data.items.length > 0 && (
            <ManagedTable
              tableId="mycroft-quarantine"
              title="Quarantined changes"
              guideOnly
              columns={[
                { key: 'when', label: 'Set aside', dataType: 'DATE' },
                { key: 'source', label: 'Source', dataType: 'TEXT' },
                { key: 'reason', label: 'Why', dataType: 'TEXT' },
                { key: 'position', label: 'Position', dataType: 'TEXT' },
                { key: 'note', label: 'Detail', dataType: 'TEXT' },
              ]}
              rows={quarantine.data.data.items.map((q) => ({
                id: q.id,
                when: q.quarantinedAtUtc,
                source: q.sourceCode ?? q.captureInstance ?? '',
                reason: quarantineReason(q.reasonCode),
                position: q.lsn ? shortLsn(q.lsn) : '',
                note: q.reasonText,
              }))}
              rowKey={(r) => String(r.id)}
            />
          )}
        </section>
      </div>
    </>
  )
}
