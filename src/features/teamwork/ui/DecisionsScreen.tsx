import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../../../shared/api/queryKeys'
import { listDecisions, recordDecision } from '../../../shared/api/teamworkEndpoints'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ClipboardCheck, Save } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { DecisionRows } from './DecisionList'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { decisionRiver } from '../logic/pictures'

/** The decision register: decisions noted by people and meetings, and requests approved or rejected on the reviews. */
export default function DecisionsScreen() {
  const { owner, filters } = useWorkspace()
  const client = useQueryClient()
  const [propertyId, setPropertyId] = useState('')
  const [title, setTitle] = useState('')
  const [detail, setDetail] = useState('')
  const onAsk = useAskAboutMark('Decision register')
  const list = useQuery({ queryKey: queryKeys.team(owner, 'decisions', { propertyId }), queryFn: ({ signal }) => listDecisions(propertyId || undefined, signal) })
  useReportRows(...LISTS.decisions, list.data?.data.items ?? [])
  const save = useMutation({
    mutationFn: () => recordDecision({ title: title.trim(), detail: detail.trim() || undefined, propertyId: propertyId || undefined }),
    onSuccess: () => { setTitle(''); setDetail(''); void client.invalidateQueries({ queryKey: queryKeys.team(owner) }) },
  })
  return (
    <>
      <PageHeader title="Decision register" subtext="What was decided, by whom and when" icon={ClipboardCheck} back />
      <div className="page">
        <SelectField label="Property" value={propertyId} emptyLabel="All your properties" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        <Card>
          {list.isPending && <PageLoading label="Loading decisions" />}
          {list.isError && <Banner kind="danger" title="Not available"><p>{saveProblem(list.error)}</p></Banner>}
          {list.data && <Picture id="decisions" data={decisionRiver(list.data.data.items)} onAsk={onAsk} />}
          {list.data && <DecisionRows items={list.data.data.items} />}
        </Card>
        <Card labelledBy="note-decision-h">
          <h2 id="note-decision-h">Note a decision</h2>
          <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (title.trim()) save.mutate() }} noValidate>
            <Field label="Decision" maxLength={160} value={title} onChange={(e) => setTitle(e.target.value)} />
            <Field label="Why (optional)" maxLength={1000} value={detail} onChange={(e) => setDetail(e.target.value)} />
            <p className="muted">{propertyId ? 'People who can see this property will see it.' : 'With no property chosen, only you will see it.'}</p>
            <Button icon={Save} type="submit" disabled={save.isPending || !title.trim()}>Save decision</Button>
          </form>
          {save.isError && <Banner kind="danger" title="Not saved"><p>{saveProblem(save.error)}</p></Banner>}
        </Card>
      </div>
    </>
  )
}
