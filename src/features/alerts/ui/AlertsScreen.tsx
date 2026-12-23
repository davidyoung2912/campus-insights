import { NotificationList } from '../../../shared/notifications/NotificationList'
import { Bell } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { NoticePicture } from './NoticePicture'

/** Alerts: what Winston's rules flagged and the messages addressed to the person, in one place for every role (many have no Work tab). */
export default function AlertsScreen() {
  return (
    <>
      <PageHeader title="Alerts" subtext="What needs you, and messages addressed to you" icon={Bell} back />
      <div className="page">
        <WinstonBriefing inbox />
        <section className="page__section" aria-labelledby="notifications-heading">
          <h2 id="notifications-heading">Notifications</h2>
          <NoticePicture />
          <NotificationList />
        </section>
      </div>
    </>
  )
}
