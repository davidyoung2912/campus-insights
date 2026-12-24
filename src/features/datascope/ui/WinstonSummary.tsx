import { useMutation } from '@tanstack/react-query'
import { summariseDataScope } from '../../../shared/api/dataScopeEndpoints'
import type { DataScopeAnalysisSpec } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { MessageCircleQuestion } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'

/** The result on screen said in words, when asked. The server runs it again and writes from those figures; a changed analysis drops the old words. */
export function WinstonSummary({ spec }: { spec: DataScopeAnalysisSpec }) {
  const asked = JSON.stringify(spec)
  const summarise = useMutation({ mutationFn: (text: string) => summariseDataScope(JSON.parse(text) as DataScopeAnalysisSpec) })
  const current = summarise.variables === asked
  const summary = current ? summarise.data?.data : undefined
  return (
    <Card labelledBy="ds-summary">
      <h2 id="ds-summary">Winston summary</h2>
      <Button icon={MessageCircleQuestion} variant="secondary" disabled={current && summarise.isPending} onClick={() => summarise.mutate(asked)}>Summarise this result</Button>
      {current && summarise.isError && <Banner kind="danger" title="The result could not be summarised"><p>{saveProblem(summarise.error)}</p></Banner>}
      <div role="status">
        {current && summarise.isPending && <p className="muted">Working it out.</p>}
        {summary && (
          <>
            {summary.notice && <p className="muted">{summary.notice}</p>}
            {summary.sentences.map((s, i) => <p key={i}>{s}</p>)}
            <p className="muted">
              {formatDate(summary.fromDate)} to {formatDate(summary.toDate)}. Filters: {summary.filters.length === 0 ? 'none' : summary.filters.join('; ')}. {summary.freshness}
            </p>
            <p className="muted">{summary.mode === 'MODEL' ? 'Worded by Winston from these figures. Check them against the table.' : 'Put together by fixed rules from these figures.'}</p>
          </>
        )}
      </div>
    </Card>
  )
}
