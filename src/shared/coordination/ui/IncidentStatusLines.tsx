import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { listIncidentStatus, type StatusSource } from '../../api/incidentEndpoints'
import { Banner } from '../../ui/Banner'

/** The one line shown where work or home is affected (INC-06). Nothing is drawn while there is no incident, or if it cannot be read. */
export function IncidentStatusLines({ source }: { source: StatusSource }) {
  const query = useQuery({ queryKey: ['incident-status', source], queryFn: ({ signal }) => listIncidentStatus(source, signal) })
  return (
    <>
      {query.data?.data.items.map((i) => (
        <Banner kind={i.severity === 'CRITICAL' ? 'danger' : 'warning'} title={`${i.property}: ${i.reference}`} key={`${i.id}-${i.property}`}>
          <p>{i.text}</p>
          {source === '/incidents/status' && <p><Link to={`/work/incidents/${i.id}`}>Open the incident</Link></p>}
        </Banner>
      ))}
    </>
  )
}
