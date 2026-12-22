import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { listCases } from '../../../shared/api/caseEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { FolderOpen } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { stageLabel } from '../logic/cases'
import { NewCaseDialog, type CaseSource } from './NewCaseDialog'

/** On a record's own page: the cases it is part of, and a way to open one from it. */
export function CasesCard({ source }: { source: CaseSource }) {
  const { owner, user } = useWorkspace()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const query = useQuery({ queryKey: queryKeys.work(owner, 'cases-for', { id: source.id }), queryFn: ({ signal }) => listCases({ subjectType: source.type, subjectId: source.id }, signal) })
  const cases = query.data?.data ?? []
  const mayWrite = user?.permissions.includes('ACTIONS.WRITE') ?? false
  if (!mayWrite && cases.length === 0) return null
  return (
    <Card>
      <div className="item-row">
        <h2>Cases</h2>
        {mayWrite && <Button icon={FolderOpen} variant="secondary" onClick={() => setOpen(true)}>Open a case</Button>}
      </div>
      {cases.length > 0 && (
        <ul className="ranking__list">
          {cases.map((c) => <li className="item" key={c.caseId}><Link to={`/work/cases/${c.caseId}`}>{c.title}</Link> <span className="badge badge--info">{stageLabel(c.stage)}</span></li>)}
        </ul>
      )}
      {open && <NewCaseDialog source={source} onClose={() => setOpen(false)} onCreated={(c) => void navigate(`/work/cases/${c.caseId}`)} />}
    </Card>
  )
}
