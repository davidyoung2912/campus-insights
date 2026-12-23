import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { listSeenBefore, proposeCaseTemplate } from '../../../shared/api/knowledgeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { BookOpen } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { outcomeLabel } from '../logic/cases'
import { problemText } from '../logic/problemText'

/** What closed cases like this one found, and, once closed, saving it as a starting point. */
export function CaseKnowledge({ caseId, closed, canEdit }: { caseId: string; closed: boolean; canEdit: boolean }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'seen-before', { id: caseId }), queryFn: ({ signal }) => listSeenBefore(caseId, signal) })
  const seen = query.data?.data ?? []
  const [label, setLabel] = useState('')
  const propose = useWorkMutation(() => proposeCaseTemplate(caseId, label.trim()))
  if (seen.length === 0 && !(closed && canEdit)) return null
  return (
    <Card>
      {seen.length > 0 && (
        <>
          <h2>Seen before</h2>
          <ul className="ranking__list">
            {seen.map((s) => (
              <li className="item" key={s.id}>
                <p className="item__title"><Link to={`/work/cases/${s.id}`}>{s.title}</Link></p>
                <p className="item__meta"><span>{s.propertyName}</span><span>Closed {formatDate(s.closedAtUtc)}</span>{s.outcome && <span>{outcomeLabel(s.outcome)}</span>}</p>
                {s.cause && <p>Cause then: {s.cause}</p>}
                {s.outcomeText && <p>{s.outcomeText}</p>}
              </li>
            ))}
          </ul>
        </>
      )}
      {closed && canEdit && (
        <details>
          <summary>Save as a case template</summary>
          {propose.isSuccess ? <p role="status">Sent for a manager to review.</p> : (
            <div className="form-flow">
              <Field label="Name of the template" value={label} maxLength={60} onChange={(e) => setLabel(e.target.value)} />
              <Button icon={BookOpen} disabled={propose.isPending || !label.trim()} onClick={() => propose.mutate(undefined)}>Send for review</Button>
              {propose.isError && <p role="alert">{problemText(propose.error, 'saving the template')}</p>}
            </div>
          )}
        </details>
      )}
    </Card>
  )
}
