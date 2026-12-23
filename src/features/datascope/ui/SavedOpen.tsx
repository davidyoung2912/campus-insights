import { useQuery } from '@tanstack/react-query'
import { Navigate, useParams } from 'react-router'
import { getDataScopeAnalysis } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Telescope } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { openAddress } from '../logic/saved'

/** A saved link, `/datascope/a/{id}`: looks the arrangement up and opens it. The reader's own access decides what it shows. */
export default function SavedOpen() {
  const { analysisId = '' } = useParams()
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope-opened', analysisId), queryFn: ({ signal }) => getDataScopeAnalysis(analysisId, signal), retry: false })
  if (query.data) return <Navigate replace to={`/datascope?${openAddress(query.data.data)}`} />
  return (
    <>
      <PageHeader icon={Telescope} title="DataScope" back />
      {query.isError ? <Banner kind="danger" title="That analysis cannot be opened"><p>{saveProblem(query.error)}</p></Banner> : <Skeleton height="12rem" />}
    </>
  )
}
