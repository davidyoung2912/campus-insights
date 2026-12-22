import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router'
import { queryKeys } from '../../../shared/api/queryKeys'
import { actOnReview, getReview, getReviewWorkbook } from '../../../shared/api/reviewEndpoints'
import type { ReviewAction, ReviewData } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { ShareButton } from '../../../shared/share/ShareButton'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { Download, RefreshCw, Send } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { WhoHandlesButton } from '../../../shared/responsibility/WhoHandles'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useReportFigures } from '../../../shared/tools/useReportFigures'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { formatValue } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { reviewIcon } from '../logic/reviewIcons'
import { actionRequest, incomplete, startValues } from '../logic/reviewModel'
import { ReviewActionButtons } from './ReviewActionButtons'
import { ReviewListCard } from './ReviewListCard'

interface Picked { action: ReviewAction; rowRef?: string; subject?: string }

const headlines = (d: ReviewData) => d.figures.map((f) => ({ label: f.label, value: formatValue(f.value, f.unit) }))

/** One review: headline figures, charts and lists, with whatever the server says this person may do. */
export default function ReviewScreen() {
  const { reviewCode = '' } = useParams()
  const { owner, selection, user } = useWorkspace()
  const propertyId = selection?.propertyId
  const client = useQueryClient()
  const key = queryKeys.analytics(owner, `review-${reviewCode}`, { propertyId })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getReview(reviewCode, propertyId, signal) })
  const save = useMutation({
    mutationFn: ({ picked, values }: { picked: Picked; values: Record<string, string> }) => actOnReview(reviewCode, picked.action.actionCode, actionRequest(propertyId, picked.rowRef, values)),
    onSuccess: (result) => {
      client.setQueryData(key, result)
      void client.invalidateQueries({ queryKey: queryKeys.work(owner) })
      setPicked(null)
    },
  })
  const [picked, setPicked] = useState<Picked | null>(null)
  const pick = (next: Picked) => {
    save.reset()
    if (next.action.fields.length === 0) save.mutate({ picked: next, values: {} })
    else setPicked(next)
  }
  const data = query.data?.data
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
        {data && <Body key={`${reviewCode}-${propertyId ?? ''}`} data={data} pick={pick} busy={save.isPending} />}
        <div className="work-actions">
          {data && user?.permissions.includes('REPORTS.EXPORT') && (
            <FileDownload icon={Download} label="Download as Excel" fileName={`${reviewCode}-review-${data.asOfDate}.xlsx`} fetchFile={() => getReviewWorkbook(reviewCode, propertyId)} />
          )}
          <ShareButton />
          {propertyId && <WhoHandlesButton propertyId={propertyId} askRoute={`/reviews/${reviewCode}`} />}
        </div>
      </div>
      {picked && (
        <ActionDialog picked={picked} busy={save.isPending} error={save.isError ? saveProblem(save.error) : undefined}
          onSubmit={(values) => save.mutate({ picked, values })} onClose={() => setPicked(null)} />
      )}
    </>
  )
}

function Body({ data, pick, busy }: { data: ReviewData; pick: (p: Picked) => void; busy: boolean }) {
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
      {data.commands.length > 0 && <div className="work-actions"><ReviewActionButtons actions={data.commands} busy={busy} onPick={(action) => pick({ action })} /></div>}
      {data.lists.map((list) => <ReviewListCard key={list.key} list={list} busy={busy} onPick={(action, rowRef, subject) => pick({ action, rowRef, subject })} />)}
      {data.charts.map((chart) => <ChartWidget key={chart.title} chart={chart} headingLevel={2} />)}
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
