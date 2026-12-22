import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { getPlaceThread } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { ThreadPanel } from '../../../shared/threads/ui/ThreadPanel'
import { Banner } from '../../../shared/ui/Banner'
import { MessageSquare } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'

/** One titled conversation on a place (ROM-02). The messages are the app's one conversation system. */
export default function PlaceThreadScreen() {
  const { threadId = '' } = useParams()
  const query = useQuery({ queryKey: ['place-thread', threadId], queryFn: ({ signal }) => getPlaceThread(threadId, signal) })
  const thread = query.data?.data
  return (
    <>
      <PageHeader title={thread?.title ?? 'Conversation'} subtext={thread ? `${thread.place.name}${thread.canPost ? '' : ', archived: read only'}` : undefined} icon={MessageSquare} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading" />}
        {query.isError && <Banner kind="warning" title="This conversation could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {thread && <ThreadPanel subjectType="ROOM_THREAD" subjectId={thread.id} />}
      </div>
    </>
  )
}
