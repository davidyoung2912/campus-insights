import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { listCases } from '../../../shared/api/caseEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { FolderOpen, Plus } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { stageLabel } from '../logic/cases'
import { problemText } from '../logic/problemText'
import { NewCaseDialog } from './NewCaseDialog'

/** The cases at the properties I can see; the context bar's property narrows them. */
export function CasesSection() {
  const { owner, selection, user } = useWorkspace()
  const navigate = useNavigate()
  const [closed, setClosed] = useState(false)
  const [creating, setCreating] = useState(false)
  const propertyId = selection?.propertyId
  const query = useQuery({
    queryKey: queryKeys.work(owner, 'cases', { state: closed ? 'closed' : 'open', propertyId: propertyId ?? '' }),
    queryFn: ({ signal }) => listCases({ state: closed ? 'closed' : undefined, propertyId }, signal),
  })
  const cases = query.data?.data ?? []
  useReportRows(...LISTS.cases, cases)
  return (
    <>
      <div className="button-row">
        {user?.permissions.includes('ACTIONS.WRITE') && <Button icon={Plus} onClick={() => setCreating(true)}>Open a case</Button>}
        <Button icon={FolderOpen} variant="secondary" aria-pressed={closed} onClick={() => setClosed(!closed)}>Closed cases</Button>
      </div>
      {query.isPending && <PageLoading label="Loading cases" />}
      {query.isError && <Banner kind="warning" title="Cases could not be loaded"><p>{problemText(query.error, 'loading cases')}</p></Banner>}
      {query.isSuccess && cases.length === 0 && <p className="muted">{closed ? 'No closed cases.' : 'No open cases.'}</p>}
      {cases.length > 0 && (
        <section className="item-list" aria-label={closed ? 'Closed cases' : 'Open cases'}>
          <ul>
            {cases.map((c) => (
              <li className="item" key={c.caseId}>
                <p className="item__title"><Link to={`/work/cases/${c.caseId}`}>{c.title}</Link></p>
                <p className="item__meta">
                  <span className="badge badge--info">{stageLabel(c.stage)}</span>
                  {c.offeredToMe && <span className="badge badge--watch">Offered to you</span>}
                  {c.openBlockers > 0 && <span className="badge badge--bad">Blocked</span>}
                  <span>{c.propertyName}</span>
                  <span>Lead: {c.lead ? 'you' : c.leadName}</span>
                  {c.nextDate && <span>Next: {formatDate(c.nextDate)}</span>}
                </p>
                {c.stands && <p>{c.stands}</p>}
              </li>
            ))}
          </ul>
        </section>
      )}
      {creating && <NewCaseDialog onClose={() => setCreating(false)} onCreated={(c) => void navigate(`/work/cases/${c.caseId}`)} />}
    </>
  )
}
