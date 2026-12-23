import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { listAnnouncements, type TeamBase } from '../../../shared/api/coordinationEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { AnnouncementRows, AnnouncementView } from '../../../shared/coordination/ui/Announcements'
import { DayView } from '../../../shared/coordination/ui/DayView'
import { HeadsUps } from '../../../shared/coordination/ui/HeadsUps'
import { TeamIncidentList } from '../../../shared/coordination/ui/Incidents'
import { IncidentStatusLines } from '../../../shared/coordination/ui/IncidentStatusLines'
import { ResidentNotices } from '../../../shared/coordination/ui/ResidentNotices'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, CalendarCheck, Flag, Megaphone, Siren } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'

/** These pages sit beside the app's tabs, so their tip id is their address. */
const tipId = (base: TeamBase, page: string): string => `${base.slice(1)}/${page}`

/** Staff announcements in a team app: read, confirm and ask. Written in Campus Insights. */
export function TeamAnnouncements({ base }: { base: TeamBase }) {
  const [open, setOpen] = useState<string | null>(null)
  const query = useQuery({ queryKey: ['announcements', base], queryFn: ({ signal }) => listAnnouncements(base, signal) })
  return (
    <>
      <PageHeader title="Announcements" subtext="For staff" icon={Megaphone} back tipId={tipId(base, 'announcements')} />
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
      <PageHeader title="Heads-ups" subtext="Say something may happen" icon={Flag} back tipId={tipId(base, 'heads-ups')} />
      <div className="page"><HeadsUps base={base} /></div>
    </>
  )
}

/** Incidents at the Living team's properties: what is open, and the reachable-and-safe check. */
export function TeamIncidents() {
  return (
    <>
      <PageHeader title="Incidents" subtext="Storms, leaks and outages at your properties" icon={Siren} back tipId={tipId('/living/team', 'incidents')} />
      <div className="page"><TeamIncidentList /></div>
    </>
  )
}

/** The community manager's resident notices. */
export function TeamNotices() {
  return (
    <>
      <PageHeader title="Resident notices" subtext="Approved by a second person before residents see them" icon={Megaphone} back tipId={tipId('/living/team', 'notices')} />
      <div className="page"><ResidentNotices base="/living/team/notices" /></div>
    </>
  )
}

/** The Living team's morning board and day book. */
export function TeamDay() {
  return (
    <>
      <PageHeader title="The day" subtext="The morning board and day book for one property" icon={CalendarCheck} back tipId={tipId('/living/team', 'day')} />
      <div className="page">
        <IncidentStatusLines source="/living/team/incidents/status" />
        <DayView base="/living/team" />
      </div>
    </>
  )
}
