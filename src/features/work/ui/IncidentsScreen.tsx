import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { listIncidents } from '../../../shared/api/incidentEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { EMERGENCY_NOTE, IncidentRows } from '../../../shared/coordination/ui/Incidents'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Plus, Siren } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { DeclareIncidentDialog } from './DeclareIncidentDialog'
import { IncidentView } from './IncidentView'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { incidentsRiver } from '../logic/pictures'

/** Declare a storm, leak or outage once and run it from one place (INC). The list, or one incident when the address names it. */
export default function IncidentsScreen() {
  const { incidentId } = useParams()
  const navigate = useNavigate()
  const [declaring, setDeclaring] = useState(false)
  const onAsk = useAskAboutMark('Incidents')
  const query = useQuery({ queryKey: ['incidents', ''], queryFn: ({ signal }) => listIncidents('', signal), enabled: !incidentId })
  const list = query.data?.data
  useReportRows(...LISTS.incidents, list?.items ?? [])
  return (
    <>
      <PageHeader title="Incidents" subtext="Storms, leaks and outages, run from one place" icon={Siren} back />
      <div className="page">
        <p className="muted">{EMERGENCY_NOTE}</p>
        {incidentId ? <IncidentView incidentId={incidentId} /> : (
          <>
            {list?.canDeclare && <div className="button-row"><Button icon={Plus} onClick={() => setDeclaring(true)}>Declare an incident</Button></div>}
            {query.isPending && <PageLoading label="Loading incidents" />}
            {query.isError && <Banner kind="warning" title="Incidents could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
            {list && <Picture id="incidents" data={incidentsRiver(list.items)} onAsk={onAsk} />}
            {list && <IncidentRows items={list.items} base="" />}
          </>
        )}
        {declaring && list && <DeclareIncidentDialog options={list} onClose={() => setDeclaring(false)} onDeclared={(id) => { setDeclaring(false); void navigate(`/work/incidents/${id}`) }} />}
      </div>
    </>
  )
}
