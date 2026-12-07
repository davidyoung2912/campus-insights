import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { addActionComment, countWinstonProposal, createAnnotation, createReport, createSavedView, downloadTable, getDashboard, listMeetingPacks, previewWinstonProposal, updateException, updateMeetingPack, type DashboardPage } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { MeetingPackData, ProposalOutcomeRequest, ProposalPreviewData, WinstonProposalParams } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { csvFileName, exportFilters, exportableTables, reportModule } from '../../../shared/widgets/logic/exportModel'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { cleanParams, KIND_LABEL, missingField, TABLED, TITLED, type ProposalKind } from '../../../shared/winston/proposals'

/** Counting is best effort: a failed count never gets in the way of the person's step. */
const count = (kind: ProposalKind, outcome: ProposalOutcomeRequest['outcome'], pageCode: string) => void countWinstonProposal({ kind, outcome, pageCode }).catch(() => undefined)

const message = (e: unknown): string => (isApiError(e) ? e.message : 'That did not work. Nothing was changed; try again.')

function save(blob: Blob, name: string): void {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = name
  a.click()
  URL.revokeObjectURL(url)
}

async function confirm(kind: ProposalKind, p: WinstonProposalParams, pack: MeetingPackData | undefined, filters: Record<string, string>): Promise<void> {
  switch (kind) {
    case 'SAVE_VIEW':
      await createSavedView({ viewName: p.title!, moduleCode: p.moduleCode!, filter: exportFilters(filters) })
      return
    case 'EXPORT_TABLE':
      save(await downloadTable(p.dashboard!, p.widgetKey!, exportFilters(filters), 'CSV'), csvFileName(p.dashboard!, p.widgetKey!, filters.asOfDate ?? 'latest'))
      return
    case 'CREATE_REPORT_DRAFT':
      await createReport({ reportName: p.title!, moduleCode: reportModule(p.dashboard!), definition: { dashboard: p.dashboard, widget: p.widgetKey, filters: exportFilters(filters) } })
      return
    case 'COMMENT_ACTION':
      await addActionComment(p.actionId!, p.text!)
      return
    case 'UPDATE_EXCEPTION':
      await updateException(p.exceptionId!, { statusCode: p.statusCode!, ...(p.text ? { note: p.text } : {}) })
      return
    case 'ANNOTATE':
      await createAnnotation({ propertyId: p.propertyId, body: p.text })
      return
    case 'ADD_MEETING_ITEM':
      await updateMeetingPack(pack!.packId, {
        title: pack!.title, cadenceCode: pack!.cadenceCode, nextMeetingDate: pack!.nextMeetingDate, isActive: pack!.isActive,
        items: [...[...pack!.items].sort((a, b) => a.position - b.position).map((i) => ({ title: i.title, viewRoute: i.viewRoute, reportId: i.reportId })), { title: p.title, viewRoute: p.route }],
      })
      return
    default:
      throw new Error('Not a step that writes.')
  }
}

/**
 * Review and confirm (Winston everywhere, X2 and X3). The person fills or edits the fields, the server says what confirming would do and what it will not do, and only Confirm calls the
 * existing endpoint under the person's own token. A drafted action opens the New action form instead. It sits inside the Winston sheet, so there is one dialog, not two.
 */
export function ProposalReview({ kind, seed, pageCode, onDone, onLeave }: { kind: ProposalKind; seed: WinstonProposalParams; pageCode: string; onDone: () => void; onLeave: () => void }) {
  const [params, setParams] = useState(seed)
  const [preview, setPreview] = useState<ProposalPreviewData | null>(null)
  const [packId, setPackId] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)
  const navigate = useNavigate()
  const client = useQueryClient()
  const textId = useId()
  const titleId = useId()
  const statusId = useId()
  const packSelectId = useId()
  const headingId = useId()
  const tableId = useId()
  const { selection } = useWorkspace()
  const filters = selection ? dashboardQuery(selection) : {}
  // The page's own dashboard, read again to list its tables; the server applies the same permission and scope.
  const dashboard = useQuery({ queryKey: ['winston', 'tables', seed.dashboard, filters], queryFn: ({ signal }) => getDashboard(seed.dashboard as DashboardPage, filters, signal), enabled: TABLED.includes(kind), staleTime: 0, gcTime: 0 })
  const tables = dashboard.data ? exportableTables(dashboard.data.data.widgets) : []
  const counted = useRef(false)
  const packs = useQuery({ queryKey: ['winston', 'meeting-packs'], queryFn: ({ signal }) => listMeetingPacks(signal), enabled: kind === 'ADD_MEETING_ITEM', staleTime: 0, gcTime: 0 })
  const pack = packs.data?.data.items.find((x) => x.packId === packId)

  useEffect(() => {
    if (counted.current) return
    counted.current = true
    count(kind, 'OFFERED', pageCode)
  }, [kind, pageCode])

  const set = (patch: WinstonProposalParams) => { setParams((p) => ({ ...p, ...patch })); setPreview(null); setProblem(null) }

  const review = async () => {
    const missing = missingField(kind, params) ?? (kind === 'ADD_MEETING_ITEM' && !pack ? 'Choose a meeting pack.' : null)
    if (missing) { setProblem(missing); return }
    setBusy(true)
    setProblem(null)
    try {
      setPreview((await previewWinstonProposal({ kind, params: cleanParams(params) })).data)
    } catch (e) { setProblem(message(e)) } finally { setBusy(false) }
  }

  const apply = async () => {
    const p = cleanParams(params)
    if (preview?.effect === 'FORM') {
      count(kind, 'CONFIRMED', pageCode)
      onLeave()
      void navigate('/work', { state: p.exceptionId ? { draftException: { exceptionId: p.exceptionId, propertyId: p.propertyId, title: p.title } } : { draftAction: p.title } })
      return
    }
    setBusy(true)
    setProblem(null)
    try {
      await confirm(kind, p, pack, filters)
      count(kind, 'CONFIRMED', pageCode)
      setDone(true)
      await client.invalidateQueries()
    } catch (e) { setProblem(message(e)) } finally { setBusy(false) }
  }

  const cancel = () => { count(kind, 'DISMISSED', pageCode); onDone() }

  return (
    <section aria-labelledby={headingId} className="stack winston-review">
      <h3 id={headingId}>{KIND_LABEL[kind]}</h3>
      {done ? (
        <>
          <p role="status">{kind === 'EXPORT_TABLE' ? 'Download started.' : 'Done. It is saved under your name.'}</p>
          <Button variant="secondary" onClick={onDone}>Back</Button>
        </>
      ) : (
        <>
          {kind === 'UPDATE_EXCEPTION' && (
            <div className="field">
              <div className="field__top"><label htmlFor={statusId}>New status</label></div>
              <select id={statusId} className="field__input" value={params.statusCode ?? 'IN_PROGRESS'} onChange={(e) => set({ statusCode: e.target.value as WinstonProposalParams['statusCode'] })}>
                <option value="IN_PROGRESS">In progress</option>
                <option value="RESOLVED">Resolved</option>
                <option value="DISMISSED">Dismissed</option>
              </select>
            </div>
          )}
          {TABLED.includes(kind) && dashboard.data && tables.length === 0 && <p>This page has no table to use right now.</p>}
          {TABLED.includes(kind) && tables.length > 0 && (
            <div className="field">
              <div className="field__top"><label htmlFor={tableId}>Table</label></div>
              <select id={tableId} className="field__input" value={params.widgetKey ?? ''} onChange={(e) => set({ widgetKey: e.target.value })}>
                <option value="">Choose a table</option>
                {tables.map((t) => <option key={t.key} value={t.key}>{t.title}</option>)}
              </select>
            </div>
          )}
          {dashboard.isError && <p role="alert">{message(dashboard.error)}</p>}
          {TITLED.includes(kind) && (
            <div className="field">
              <div className="field__top"><label htmlFor={titleId}>Title</label></div>
              <input id={titleId} className="field__input" maxLength={200} value={params.title ?? ''} onChange={(e) => set({ title: e.target.value })} />
            </div>
          )}
          {(kind === 'COMMENT_ACTION' || kind === 'ANNOTATE' || kind === 'UPDATE_EXCEPTION') && (
            <div className="field">
              <div className="field__top"><label htmlFor={textId}>{kind === 'COMMENT_ACTION' ? 'Comment' : kind === 'ANNOTATE' ? 'Note' : 'Note (optional)'}</label></div>
              <textarea id={textId} className="field__input" rows={3} maxLength={1000} value={params.text ?? ''} onChange={(e) => set({ text: e.target.value })} />
            </div>
          )}
          {kind === 'ADD_MEETING_ITEM' && packs.data && packs.data.data.items.length === 0 && <p>You have no meeting pack yet. <Link to="/me/meetings" onClick={onLeave}>Create one first</Link>.</p>}
          {kind === 'ADD_MEETING_ITEM' && (packs.data?.data.items.length ?? 0) > 0 && (
            <div className="field">
              <div className="field__top"><label htmlFor={packSelectId}>Meeting pack</label></div>
              <select id={packSelectId} className="field__input" value={packId} onChange={(e) => { setPackId(e.target.value); setPreview(null); setProblem(null) }}>
                <option value="">Choose a pack</option>
                {packs.data!.data.items.map((x) => <option key={x.packId} value={x.packId}>{x.title}</option>)}
              </select>
            </div>
          )}
          {packs.isError && <p role="alert">{message(packs.error)}</p>}
          {preview && (
            <div role="status">
              <ul className="plain-list">{preview.lines.map((l) => <li key={l}>{l}</li>)}</ul>
              <p className="muted">{preview.willNot}</p>
            </div>
          )}
          {problem && <p role="alert" className="field__error"><span>{problem}</span></p>}
          <div className="briefing__actions">
            {preview
              ? <Button disabled={busy} onClick={() => void apply()}>{preview.effect === 'FORM' ? 'Open the form' : 'Confirm'}</Button>
              : <Button disabled={busy} onClick={() => void review()}>Review</Button>}
            <Button variant="tertiary" disabled={busy} onClick={cancel}>Cancel</Button>
          </div>
        </>
      )}
    </section>
  )
}
