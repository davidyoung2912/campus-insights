import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { listAnnouncements } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { AnnouncementRows, AnnouncementView } from '../../../shared/coordination/ui/Announcements'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Megaphone, Plus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { NewAnnouncementDialog } from './NewAnnouncementDialog'

/** Say it once and see who has confirmed it (BRD). The list, or one announcement when the address names it. */
export default function AnnouncementsScreen() {
  const { announcementId } = useParams()
  const navigate = useNavigate()
  const [writing, setWriting] = useState(false)
  const query = useQuery({ queryKey: ['announcements', ''], queryFn: ({ signal }) => listAnnouncements('', signal), enabled: !announcementId })
  const list = query.data?.data
  useReportRows(...LISTS.announcements, list?.items ?? [])
  return (
    <>
      <PageHeader title="Announcements" subtext="Said once, with who has confirmed it" icon={Megaphone} back />
      <div className="page">
        {announcementId ? <AnnouncementView base="" announcementId={announcementId} /> : (
          <>
            {list?.canCompose && <div className="button-row"><Button icon={Plus} onClick={() => setWriting(true)}>New announcement</Button></div>}
            {query.isPending && <PageLoading label="Loading announcements" />}
            {query.isError && <Banner kind="warning" title="Announcements could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
            {list && <AnnouncementRows items={list.items} />}
          </>
        )}
        {writing && list && <NewAnnouncementDialog options={list} onClose={() => setWriting(false)} onCreated={(id) => { setWriting(false); void navigate(`/work/announcements/${id}`) }} />}
      </div>
    </>
  )
}
