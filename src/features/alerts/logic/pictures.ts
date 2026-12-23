import type { Notification } from '../../../shared/api/types'
import { actionNeeded, notificationLink } from '../../../shared/notifications/notificationLink'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/** The notices in two lanes, by date (docs/visual-pages-plan.md, VI1). A notice has no severity of its own, so the lane is whether it asks for something. */
export function noticePicture(items: readonly Notification[]): PictureData {
  return {
    kind: 'swimlanes', title: 'Notices by date',
    marks: items.map((n): Mark => {
      const needed = actionNeeded(n.typeCode)
      const link = notificationLink(n)
      return {
        id: n.notificationId, label: n.title, lane: needed ? 'Action needed' : 'For information', date: n.createdAtUtc.slice(0, 10),
        state: n.isRead ? 'done' : needed ? 'watch' : 'neutral', stateText: n.isRead ? 'Read' : 'New', detail: [n.summary], ...(link ? { href: link.to } : {}),
      }
    }),
  }
}
