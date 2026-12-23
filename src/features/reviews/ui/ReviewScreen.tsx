import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { use, useState } from 'react'
import { useParams } from 'react-router'
import { queryKeys } from '../../../shared/api/queryKeys'
import { actOnReview, actOnReviewRows, getReview, getReviewWorkbook } from '../../../shared/api/reviewEndpoints'
import type { ReviewAction, ReviewData, ReviewList, ReviewListRow } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { ShareButton } from '../../../shared/share/ShareButton'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { ChartColumn, Download, List, ListChecks, RefreshCw, Send } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { WhoHandlesButton } from '../../../shared/responsibility/WhoHandles'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { RightSlotContext } from '../../../shared/tools/openToolContext'
import { usePageSubject } from '../../../shared/hooks/usePageSubject'
import { useReportFigures } from '../../../shared/tools/useReportFigures'
import { ChartPickContext } from '../../../shared/widgets/ui/ChartPickContext'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { sameLabel } from '../../../shared/widgets/logic/chartLink'
import { formatValue } from '../../../shared/widgets/logic/format'
import { cellText, type ColumnInput } from '../../../shared/widgets/logic/table'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { reviewIcon } from '../logic/reviewIcons'
import { actionRequest, incomplete, pickable, queueCounts, startValues } from '../logic/reviewModel'
import { ReviewActionButtons } from './ReviewActionButtons'
import { ReviewListCard, type ListHandlers } from './ReviewListCard'
import { ReviewRowPanel } from './ReviewRowPanel'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'

interface Picked { action: ReviewAction; rowRef?: string; rowRefs?: string[]; subject?: string }
/** The row panel: which list it came from and the rows it steps through, fixed when it was opened so a change does not reshuffle them. */
interface Opened { listKey: string; rowRefs: string[]; rowRef: string }

const headlines = (d: ReviewData) => d.figures.map((f) => ({ label: f.label, value: formatValue(f.value, f.unit) }))

/** One review: headline figures, charts and lists, with whatever the server says this person may do. */
export default function ReviewScreen() {
  const { reviewCode = '' } = useParams()
  const { owner, selection, user } = useWorkspace()
  const propertyId = selection?.propertyId
  const client = useQueryClient()
  // The one choice a page may offer (the benchmark's measure); it belongs to the review it was made on.
  const [choice, setChoice] = useState<{ review: string; value: string } | null>(null)
  const measure = choice?.review === reviewCode ? choice.value : undefined
  const key = queryKeys.analytics(owner, `review-${reviewCode}`, { propertyId, ...(measure ? { measure } : {}) })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getReview(reviewCode, propertyId, signal, measure) })
  const [outcome, setOutcome] = useState<{ done: number; failed: string[] } | null>(null)
  const [opened, setOpened] = useState<Opened | null>(null)
  const save = useMutation({
    mutationFn: async ({ picked, values }: { picked: Picked; values: Record<string, string> }) => {
      const body = actionRequest(propertyId, picked.rowRef, values)
      if (!picked.rowRefs) return { page: await actOnReview(reviewCode, picked.action.actionCode, body), results: null }
      const { data: bulk, ...rest } = await actOnReviewRows(reviewCode, picked.action.actionCode, { propertyId, rowRefs: picked.rowRefs, values: body.values })
      return { page: { ...rest, data: bulk.review }, results: bulk.results }
    },
    onSuccess: ({ page, results }) => {
      client.setQueryData(key, page)
      setOutcome(results && { done: results.filter((r) => r.done).length, failed: results.filter((r) => !r.done).map((r) => r.message) })
      void client.invalidateQueries({ queryKey: queryKeys.analytics(owner, `review-${reviewCode}-row`, {}).slice(0, -1) })
      void client.invalidateQueries({ queryKey: queryKeys.work(owner) })
      setPicked(null)
    },
  })
  const [picked, setPicked] = useState<Picked | null>(null)
  // The row last opened or acted on stays selected for the tool drawer after its panel or dialog closes.
  const slot = use(RightSlotContext)
  const [row, setRow] = useState<{ scope: string; rowRef: string; label: string } | null>(null)
  const scope = `${reviewCode}-${propertyId ?? ''}`
  const select = (rowRef: string) => {
    for (const list of query.data?.data.lists ?? []) {
      const found = list.rows.find((r) => r.rowRef === rowRef)
      const first = (list.columns as ColumnInput[])[0]
      if (found) return setRow({ scope, rowRef, label: first ? cellText(first, found.cells) : rowRef })
    }
  }
  const selectedRef = row?.scope === scope ? row.rowRef : undefined
  const selectedList = query.data?.data.lists.find((l) => l.rows.some((r) => r.rowRef === selectedRef))
  const selectedRow = selectedList?.rows.find((r) => r.rowRef === selectedRef)
  usePageSubject('reviewRow', selectedRef, row?.label, undefined,
    selectedList && selectedRow && { title: selectedList.title, columns: selectedList.columns as ColumnInput[], cells: selectedRow.cells, actions: selectedRow.actions.map((a) => a.label) })
  const pick = (next: Picked) => {
    if (next.rowRef) select(next.rowRef)
    save.reset()
    setOutcome(null)
    if (next.action.fields.length === 0) save.mutate({ picked: next, values: {} })
    else setPicked(next)
  }
  const data = query.data?.data
  const handlers: ListHandlers = {
    busy: save.isPending,
    onPick: (action, rowRef, subject) => pick({ action, rowRef, subject }),
    onBulk: (action, rowRefs) => pick({ action, rowRefs, subject: `${rowRefs.length} rows` }),
    onOpen: (list, rows, rowRef) => { slot?.release(); select(rowRef); setOpened({ listKey: list.key, rowRefs: rows.map((r) => r.rowRef), rowRef }) },
  }
  const openList: ReviewList | undefined = data?.lists.find((l) => l.key === opened?.listKey)
  const openRow: ReviewListRow | undefined = openList?.rows.find((r) => r.rowRef === opened?.rowRef)
  useReportFigures(query.data, headlines)
  return (
    <>
      <PageHeader title={data?.title ?? 'Review'} icon={reviewIcon(reviewCode)} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the review" />}
        {query.isError && (
          <Banner kind="warning" title="This could not be loaded" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
            <p>{saveProblem(query.error)}</p>
          </Banner>
        )}
        {save.isError && !picked && <Banner kind="danger" title="That was not saved"><p>{saveProblem(save.error)}</p></Banner>}
        {outcome && (
          <Banner kind={outcome.failed.length ? 'warning' : 'info'} title={`${outcome.done} done${outcome.failed.length ? `, ${outcome.failed.length} not` : ''}`}>
            {outcome.failed.length > 0 && <p>{[...new Set(outcome.failed)].join(' ')}</p>}
          </Banner>
        )}
        {data?.picker && <SelectField label={data.picker.label} value={data.picker.selected} options={data.picker.options} onChange={(value) => setChoice({ review: reviewCode, value })} />}
        {data && <Body key={`${reviewCode}-${propertyId ?? ''}-${measure ?? ''}`} data={data} pick={pick} handlers={handlers} />}
        <div className="work-actions">
          {data && user?.permissions.includes('REPORTS.EXPORT') && (
            <FileDownload icon={Download} label="Download as Excel" fileName={`${reviewCode}-review-${data.asOfDate}.xlsx`} fetchFile={() => getReviewWorkbook(reviewCode, propertyId, data.picker?.selected)} />
          )}
          <ShareButton />
          {propertyId && <WhoHandlesButton propertyId={propertyId} askRoute={`/reviews/${reviewCode}`} />}
        </div>
        {propertyId && <NotesPanel anchor={{ propertyId }} heading="Notes on this property" />}
      </div>
      {opened && openList && openRow && !picked && !slot?.taken && (
        <ReviewRowPanel reviewCode={reviewCode} list={openList} row={openRow} at={opened.rowRefs.indexOf(opened.rowRef)} of={opened.rowRefs.length} busy={save.isPending}
          problem={save.isError ? saveProblem(save.error) : undefined}
          onTools={slot?.openTools}
          onStep={(by) => { save.reset(); const next = opened.rowRefs[opened.rowRefs.indexOf(opened.rowRef) + by]; if (next) { select(next); setOpened({ ...opened, rowRef: next }) } }}
          onAct={(action, subject) => pick({ action, rowRef: openRow.rowRef, subject })} onClose={() => setOpened(null)} />
      )}
      {picked && (
        <ActionDialog picked={picked} busy={save.isPending} error={save.isError ? saveProblem(save.error) : undefined}
          onSubmit={(values) => save.mutate({ picked, values })} onClose={() => setPicked(null)} />
      )}
    </>
  )
}

/** Charts shown before the rest are asked for. */
const FIRST_CHARTS = 4

function Body({ data, pick, handlers }: { data: ReviewData; pick: (p: Picked) => void; handlers: ListHandlers }) {
  const [queue, setQueue] = useState<string | null>(null)
  const [label, setLabel] = useState<string | null>(null)
  const [moreViews, setMoreViews] = useState(false)
  const queues = queueCounts(data.lists)
  const labels = pickable(data.lists, data.charts.flatMap((c) => c.series.flatMap((s) => s.points.map((p) => p.label ?? String(p.x)))))
  const choose = (next: string) => setLabel(labels.find((l) => sameLabel(l, next)) ?? null)
  return (
    <>
      <dl className="review-figures">
        {data.figures.map((f) => (
          <div key={f.key} className="card review-figure">
            <dt>{f.label}</dt>
            <dd>{formatValue(f.value, f.unit)}</dd>
            {f.note && <dd className="muted">{f.note}</dd>}
          </div>
        ))}
      </dl>
      {data.commands.length > 0 && <div className="work-actions"><ReviewActionButtons actions={data.commands} busy={handlers.busy} onPick={(action) => pick({ action })} /></div>}
      {(queues.length > 0 || labels.length > 0) && (
        <div className="chart__views" role="group" aria-label="Narrow the lists">
          <button type="button" className="chip" aria-pressed={queue === null} onClick={() => setQueue(null)}><List aria-hidden="true" focusable="false" className="btn__icon" />Everything</button>
          {queues.map((q) => <button key={q.code} type="button" className="chip" aria-pressed={queue === q.code} onClick={() => setQueue(q.code)}><ListChecks aria-hidden="true" focusable="false" className="btn__icon" />{q.label} {q.count}</button>)}
          {labels.length > 0 && <SelectField label="Rows about" value={label ?? ''} emptyLabel="Anything" options={labels.map((l) => ({ value: l, label: l }))} onChange={(v) => setLabel(v || null)} />}
        </div>
      )}
      {data.lists.map((list) => <ReviewListCard key={list.key} list={list} queue={queue} label={label} {...handlers} />)}
      <ChartPickContext value={choose}>
        {data.charts.slice(0, moreViews ? undefined : FIRST_CHARTS).map((chart) => <ChartWidget key={chart.title} chart={chart} headingLevel={2} />)}
      </ChartPickContext>
      {data.charts.length > FIRST_CHARTS && (
        <Button icon={ChartColumn} variant="secondary" aria-expanded={moreViews} onClick={() => setMoreViews(!moreViews)}>{moreViews ? 'Fewer views' : `More views (${data.charts.length - FIRST_CHARTS})`}</Button>
      )}
      <p className="muted">{data.basis} As of {data.asOfDate}.</p>
    </>
  )
}

function ActionDialog({ picked, busy, error, onSubmit, onClose }: { picked: Picked; busy: boolean; error?: string; onSubmit: (values: Record<string, string>) => void; onClose: () => void }) {
  const [values, setValues] = useState(() => startValues(picked.action))
  const set = (key: string) => (value: string) => setValues((v) => ({ ...v, [key]: value }))
  return (
    <Dialog title={picked.action.label} subtext={picked.subject ?? 'Fill in what is needed'} icon={Send} onClose={onClose}>
      {error && <Banner kind="danger" title="That was not saved"><p>{error}</p></Banner>}
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); onSubmit(values) }}>
        {picked.action.fields.map((f) => f.type === 'CHOICE'
          ? <SelectField key={f.key} label={f.label} value={values[f.key] ?? ''} emptyLabel="Choose…" options={f.options ?? []} onChange={set(f.key)} />
          : <Field key={f.key} label={f.label} type={f.type === 'DATE' ? 'date' : 'text'} inputMode={f.type === 'NUMBER' ? 'decimal' : undefined} value={values[f.key] ?? ''} onChange={(e) => set(f.key)(e.target.value)} />)}
        <Button icon={Send} type="submit" disabled={busy || incomplete(picked.action, values)}>{picked.action.label}</Button>
      </form>
    </Dialog>
  )
}
