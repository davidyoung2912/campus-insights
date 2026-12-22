import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { listAnnouncements, type TeamBase } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { AnnouncementRows, AnnouncementView } from '../../../shared/coordination/ui/Announcements'
import { DayView } from '../../../shared/coordination/ui/DayView'
import { HeadsUps } from '../../../shared/coordination/ui/HeadsUps'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, CalendarCheck, Flag, Megaphone } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'

/** Staff announcements in a team app: read, confirm and ask. Written in Campus Insights. */
export function TeamAnnouncements({ base }: { base: TeamBase }) {
  const [open, setOpen] = useState<string | null>(null)
  const query = useQuery({ queryKey: ['announcements', base], queryFn: ({ signal }) => listAnnouncements(base, signal) })
  return (
    <>
      <PageHeader title="Announcements" subtext="For staff" icon={Megaphone} back />
      <div className="page">
        {open ? (
          <>
            <div className="button-row"><Button icon={ArrowLeft} variant="secondary" onClick={() => setOpen(null)}>All announcements</Button></div>
            <AnnouncementView base={base} announcementId={open} />
          </>
        ) : (
          <>
            {query.isPending && <PageLoading label="Loading announcements" />}
            {query.isError && <Banner kind="warning" title="Announcements could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
            {query.data && <AnnouncementRows items={query.data.data.items} onOpen={setOpen} />}
          </>
        )}
      </div>
    </>
  )
}

/** Heads-ups for a team app: say something may happen, and close it. */
export function TeamHeadsUps({ base }: { base: TeamBase }) {
  return (
    <>
      <PageHeader title="Heads-ups" subtext="Say something may happen" icon={Flag} back />
      <div className="page"><HeadsUps base={base} /></div>
    </>
  )
}

/** The Living team's morning board and day book. */
export function TeamDay() {
  return (
    <>
      <PageHeader title="The day" subtext="The morning board and day book for one property" icon={CalendarCheck} back />
      <div className="page"><DayView base="/living/team" /></div>
    </>
  )
}
