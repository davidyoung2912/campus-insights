import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { addActionComment, addProjectGateEvidence, addReportRecipient, createForecastVersion, listNotifications, markNotificationRead, recordMeetingHeld, saveSchedule, submitReport, updateAction, countWinstonProposal, createAction, createAnnotation, createPartnerIssue, createReport, createSavedView, createScenario, downloadTable, saveDashboardLayout, getDashboard, listMeetingPacks, previewWinstonProposal, updateException, updateMeetingPack, type DashboardPage } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { viaWinston } from '../../../shared/api/http'
import type { MeetingPackData, ProposalOutcomeRequest, ProposalPreviewData, WinstonProposalParams } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { exportFileName, exportFilters, exportableTables, reportModule } from '../../../shared/widgets/logic/exportModel'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { cleanParams, KIND_LABEL, missingField, priorityFor, TABLED, TITLED, type ProposalKind } from '../../../shared/winston/proposals'
import { ProposalFields, type BulkChoice } from './ProposalFields'
import { newId } from '../../../shared/data/newId'
import { ArrowLeft, SquarePen, Check, Eye, X } from '../../../shared/ui/icons'

/** Counting is best effort: a failed count never gets in the way of the person's step. */
const count = (kind: ProposalKind, outcome: ProposalOutcomeRequest['outcome'], pageCode: string) => void countWinstonProposal({ kind, outcome, pageCode }).catch(() => undefined)

const message = (e: unknown): string => (isApiError(e) ? e.message : e instanceof Error && e.message.startsWith('Created ') ? e.message : 'That did not work. Nothing was changed; try again.')

function save(blob: Blob, name: string): void {
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = name
  a.click()
  URL.revokeObjectURL(url)
}

/** What a step needs beyond its parameters. Each case below calls its endpoint before any await, so the request carries the Winston mark. */
type Context = { pack: MeetingPackData | undefined; filters: Record<string, string>; personaCode: string }

async function confirm(kind: ProposalKind, p: WinstonProposalParams, { pack, filters, personaCode }: Context): Promise<void> {
  switch (kind) {
    case 'SUBMIT_REPORT':
      await submitReport(p.reportId!)
      return
    case 'REQUEST_RECIPIENT':
      await addReportRecipient(p.reportId!, p.recipientUserId!)
      return
    case 'SET_SCHEDULE':
      await saveSchedule(p.reportId!, { frequencyCode: p.frequencyCode!, timeZoneCode: p.timeZoneCode!, isEnabled: true })
      return
    case 'UPDATE_ACTION':
      await updateAction(p.actionId!, { statusCode: p.actionStatusCode, dueDate: p.dueDate, assignedToUserId: p.assigneeUserId })
      return
    case 'FORECAST_VERSION':
      await createForecastVersion({ modelCode: p.modelCode as 'LEASING_PACE' | 'OCCUPANCY', regionId: filters.regionId, marketId: filters.marketId, campusId: filters.campusId, propertyId: filters.propertyId })
      return
    case 'RECORD_MEETING':
      await recordMeetingHeld(p.packId!, { heldOn: p.heldOn!, ...(p.text ? { notes: p.text } : {}) })
      return
    case 'SAVE_SCENARIO':
      await createScenario({ name: p.title!, paceShiftPoints: p.paceShiftPoints!, rentChangePercent: p.rentChangePercent!, offlineBeds: p.offlineBeds!, regionId: filters.regionId, marketId: filters.marketId, campusId: filters.campusId, propertyId: filters.propertyId })
      return
    case 'RESET_HOME':
      await saveDashboardLayout({ personaCode, layoutCode: 'HOME', layout: { order: [], hidden: [] } })
      return
    case 'PARTNER_ISSUE':
      await createPartnerIssue(p.agreementId!, { title: p.title!, severityCode: p.severityCode! })
      return
    case 'GATE_EVIDENCE':
      await addProjectGateEvidence(p.projectId!, p.gateId!, { title: p.title!, referenceCode: p.referenceCode! })
      return
    case 'SAVE_VIEW':
      await createSavedView({ viewName: p.title!, moduleCode: p.moduleCode!, filter: exportFilters(filters) })
      return
    case 'EXPORT_TABLE':
      save(await downloadTable(p.dashboard!, p.widgetKey!, exportFilters(filters), 'CSV'), exportFileName(p.dashboard!, p.widgetKey!, filters.asOfDate ?? 'latest'))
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
  const [problem, setProblem] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState(false)
  const navigate = useNavigate()
  const client = useQueryClient()
  const textId = useId()
  const titleId = useId()
  const statusId = useId()
  const headingId = useId()
  // The button or the typed command that opened the review is gone or above it, so focus moves to the review.
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const tableId = useId()
  const { selection, user } = useWorkspace()
  const [bulk, setBulk] = useState<BulkChoice>(new Map())
  // One idempotency key per exception for the life of the sheet, so trying again never creates the same action twice.
  const keys = useRef(new Map<string, string>())
  const filters = selection ? dashboardQuery(selection) : {}
  // The page's own dashboard, read again to list its tables; the server applies the same permission and scope.
  const dashboard = useQuery({ queryKey: ['winston', 'tables', seed.dashboard, filters], queryFn: ({ signal }) => getDashboard(seed.dashboard as DashboardPage, filters, signal), enabled: TABLED.includes(kind), staleTime: 0, gcTime: 0 })
  const tables = dashboard.data ? exportableTables(dashboard.data.data.widgets) : []
  const counted = useRef(false)
  const packs = useQuery({ queryKey: ['winston', 'meeting-packs'], queryFn: ({ signal }) => listMeetingPacks(signal), enabled: kind === 'ADD_MEETING_ITEM', staleTime: 0, gcTime: 0 })
  const pack = packs.data?.data.items.find((x) => x.packId === params.packId)

  useEffect(() => {
    if (counted.current) return
    counted.current = true
    count(kind, 'OFFERED', pageCode)
  }, [kind, pageCode])

  const set = (patch: WinstonProposalParams) => { setParams((p) => ({ ...p, ...patch })); setPreview(null); setProblem(null) }

  const review = async () => {
    const missing = missingField(kind, params)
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
      if (kind === 'BULK_ACTIONS') await createEach()
      else if (kind === 'MARK_NOTIFICATIONS_READ') await readAll()
      else await viaWinston(() => confirm(kind, p, { pack, filters, personaCode: user?.activeRoleCode ?? '' }))
      count(kind, 'CONFIRMED', pageCode)
      setDone(true)
      await client.invalidateQueries()
    } catch (e) { setProblem(message(e)) } finally { setBusy(false) }
  }

  const readAll = async () => {
    const unread = (await listNotifications({ unreadOnly: true, pageSize: 100 })).data.items
    for (const n of unread) await viaWinston(() => markNotificationRead(n.notificationId))
  }

  const createEach = async () => {
    let made = 0
    for (const [exceptionId, { exception, title }] of bulk) {
      const key = keys.current.get(exceptionId) ?? newId()
      keys.current.set(exceptionId, key)
      try {
        await viaWinston(() => createAction({ title: title.trim() || exception.title, priorityCode: priorityFor(exception.severityCode), propertyId: exception.propertyId, exceptionId }, key))
      } catch (e) {
        throw new Error(`Created ${made} of ${bulk.size}. Confirm again to try the rest. ${message(e)}`)
      }
      made++
    }
  }

  const cancel = () => { count(kind, 'DISMISSED', pageCode); onDone() }

  return (
    <section aria-labelledby={headingId} className="stack winston-review">
      <h3 id={headingId} ref={heading} tabIndex={-1}>{KIND_LABEL[kind]}</h3>
      {done ? (
        <>
          <p role="status">{kind === 'EXPORT_TABLE' ? 'Download started.' : 'Done.'}</p>
          <Button icon={ArrowLeft} variant="secondary" onClick={onDone}>Back</Button>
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
          <ProposalFields kind={kind} params={params} set={set} bulk={bulk} setBulk={setBulk} filters={filters} onLeave={onLeave} />
          {TITLED.includes(kind) && (
            <div className="field">
              <div className="field__top"><label htmlFor={titleId}>Title</label></div>
              <input id={titleId} className="field__input" maxLength={200} value={params.title ?? ''} onChange={(e) => set({ title: e.target.value })} />
            </div>
          )}
          {(kind === 'COMMENT_ACTION' || kind === 'ANNOTATE' || kind === 'UPDATE_EXCEPTION' || kind === 'RECORD_MEETING') && (
            <div className="field">
              <div className="field__top"><label htmlFor={textId}>{kind === 'COMMENT_ACTION' ? 'Comment' : kind === 'ANNOTATE' ? 'Note' : 'Note (optional)'}</label></div>
              <textarea id={textId} className="field__input" rows={3} maxLength={1000} value={params.text ?? ''} onChange={(e) => set({ text: e.target.value })} />
            </div>
          )}
          {preview && (
            <div role="status">
              <ul className="plain-list">{preview.lines.map((l) => <li key={l}>{l}</li>)}</ul>
              <p className="muted">{preview.willNot}</p>
            </div>
          )}
          {problem && <p role="alert" className="field__error"><span>{problem}</span></p>}
          <div className="briefing__actions">
            {preview
              ? <Button icon={preview.effect === 'FORM' ? SquarePen : Check} disabled={busy} onClick={() => void apply()}>{preview.effect === 'FORM' ? 'Open the form' : 'Confirm'}</Button>
              : <Button icon={Eye} disabled={busy} onClick={() => void review()}>Review</Button>}
            <Button icon={X} variant="secondary" disabled={busy} onClick={cancel}>Cancel</Button>
          </div>
        </>
      )}
    </section>
  )
}
