import { Fragment } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { getRecord } from '../../../shared/api/recordEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { RecordData, RecordSection, ThreadSubjectType } from '../../../shared/api/types'
import { WhoHandlesButton } from '../../../shared/responsibility/WhoHandles'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { Card } from '../../../shared/ui/Card'
import { Layers } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { linkMap, momentRiver } from '../logic/pictures'
import { usePageSubject } from '../../../shared/hooks/usePageSubject'
import { isRecordId, isRecordKind, recordColumns, recordRows, recordSubject, recordText, type RecordKind } from '../logic/record'

/** One record and what the domains hold about it (industry expansion V6a). What a person may not read is not sent, so it is not shown. */
export default function RecordScreen() {
  const { kind, recordId } = useParams()
  if (!isRecordKind(kind) || !isRecordId(recordId)) return <NotFound />
  return <Record key={`${kind}-${recordId}`} kind={kind} id={recordId} />
}

function Record({ kind, id }: { kind: RecordKind; id: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'record', { kind, id }), queryFn: ({ signal }) => getRecord(kind, id, signal) })
  const data = query.data?.data
  return (
    <>
      <PageHeader title={data?.title ?? 'Record'} subtext={data ? `${data.kindLabel}${data.subtitle ? `: ${data.subtitle}` : ''}` : 'What is held about one record'} back icon={Layers} />
      <div className="page">
        {query.isPending && <p role="status">Loading the record</p>}
        {query.isError && <p role="alert">This record is not available to you.</p>}
        {data && <Body data={data} />}
      </div>
    </>
  )
}

function Body({ data }: { data: RecordData }) {
  const onAsk = useAskAboutMark('Record')
  const subject = recordSubject(data)
  usePageSubject(subject?.type ?? 'record', subject?.id, subject?.label, subject?.choices)
  return (
    <>
      <div className="work-actions">
        {data.propertyId ? <WhoHandlesButton propertyId={data.propertyId} /> : <span className="muted">No single property, so no duty holder is listed.</span>}
      </div>
      <Card>
        <dl className="facts">
          {data.facts.map((f) => (
            <Fragment key={f.label}>
              <dt>{f.label}</dt>
              <dd>{f.route ? <Link to={safeRoute(f.route) ?? '/'}>{recordText(f.format, f.value)}</Link> : recordText(f.format, f.value)}</dd>
            </Fragment>
          ))}
        </dl>
        {data.links.length > 0 && <p className="item__meta">{data.links.map((l) => <Link key={l.route} to={safeRoute(l.route) ?? '/'}>{l.label}</Link>)}</p>}
      </Card>

      <Picture id="record-links" data={linkMap(data)} onAsk={onAsk} />
      <Picture id="record-moments" data={momentRiver(data)} onAsk={onAsk} />

      {data.openItems.length > 0 && (
        <Card>
          <h2>Open now</h2>
          <ul className="plain">
            {data.openItems.map((o, i) => (
              <li key={`${o.route}-${i}`}><Link to={safeRoute(o.route) ?? '/'}>{o.title}</Link> <span className="muted">{o.kind}, {o.status.toLowerCase().replaceAll('_', ' ')}</span></li>
            ))}
          </ul>
        </Card>
      )}

      {data.sections.map((s) => <Section key={s.code} section={s} />)}

      {data.timeline.length > 0 && (
        <Card>
          <h2>Timeline</h2>
          <ul className="plain">
            {data.timeline.map((m, i) => <li key={i}><span className="muted">{recordText('DATE', { date: m.date })}</span> {m.text}</li>)}
          </ul>
        </Card>
      )}

      <Card>
        <ThreadPanel subjectType={data.threadSubjectType as ThreadSubjectType} subjectId={data.recordId} title="Conversation" />
      </Card>
    </>
  )
}

function Section({ section }: { section: RecordSection }) {
  const first = 'c0'
  return (
    <Card>
      <ManagedTable
        tableId={`record-${section.code}`}
        title={section.title}
        headingLevel={2}
        columns={recordColumns(section.columns)}
        rows={recordRows(section)}
        totalRows={section.total}
        guideOnly
        // The first cell names the row, so it carries the link.
        renderCell={(col, row) => {
          const route = safeRoute(row.route as string | undefined)
          return col.key === first && route ? <Link to={route}>{recordText(section.columns[0].format, section.rows[row.index as number].cells[0])}</Link> : undefined
        }}
      />
    </Card>
  )
}
