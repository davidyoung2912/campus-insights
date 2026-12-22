import { IncidentStatusLines } from '../../../shared/coordination/ui/IncidentStatusLines'
import { DayView } from '../../../shared/coordination/ui/DayView'
import { CalendarCheck } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

export default function DayScreen() {
  return (
    <>
      <PageHeader title="The day" subtext="The morning board and day book for one property" icon={CalendarCheck} back />
      <div className="page">
        <IncidentStatusLines source="/incidents/status" />
        <DayView base="" />
      </div>
    </>
  )
}
