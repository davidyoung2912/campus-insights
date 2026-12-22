import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { listPlaces } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem, placeKindLabel, placeRoute } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { MapPin } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'

/** The places I belong to (ROM-01): read from access every time. */
export default function PlacesScreen() {
  const query = useQuery({ queryKey: ['places'], queryFn: ({ signal }) => listPlaces(signal) })
  const places = query.data?.data.places ?? []
  const kinds = [...new Set(places.map((p) => p.kind))]
  return (
    <>
      <PageHeader title="Places" subtext="One standing page for each property, region, duty and project" icon={MapPin} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading places" />}
        {query.isError && <Banner kind="warning" title="Places could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {kinds.map((kind) => (
          <Card key={kind} labelledBy={`pl-${kind}`}>
            <h2 id={`pl-${kind}`}>{placeKindLabel(kind)}</h2>
            <ul>
              {places.filter((p) => p.kind === kind).map((p) => (
                <li key={p.id ?? p.dutyCode}>
                  <Link to={placeRoute(p)}>{p.name}</Link>
                  {p.conversations > 0 && <span className="muted"> {p.conversations === 1 ? '1 conversation' : `${p.conversations} conversations`}</span>}
                  {p.archived && <span className="badge badge--info">Archived</span>}
                </li>
              ))}
            </ul>
          </Card>
        ))}
      </div>
    </>
  )
}
