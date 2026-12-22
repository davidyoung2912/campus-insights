import { Link } from 'react-router'
import { titleCase } from '../ui/titleCase'
import { isApiError } from '../api/errors'
import { useMinimumDuration } from '../hooks/useMinimumDuration'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { PageLoading } from '../ui/Skeleton'
import { SwipeItem } from '../ui/SwipeItem'
import { formatAge } from '../widgets/logic/format'
import { actionNeeded, notificationLink } from './notificationLink'
import { useMarkRead, useNotifications } from './useNotifications'
import { RotateCcw, ArrowRight, CheckCheck } from '../ui/icons'

/** In-app notifications, on the Alerts page and the Work tab. */
export function NotificationList() {
  const query = useNotifications()
  const read = useMarkRead()
  const loading = useMinimumDuration(query.isPending)
  if (loading) return <PageLoading label="Loading notifications" />
  if (query.isError) {
    const reference = isApiError(query.error) ? query.error.reference : undefined
    return (
      <Banner kind="danger" title="Could not load notifications" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        {reference && <p>Reference {reference}.</p>}
      </Banner>
    )
  }
  const rows = query.data?.data.items ?? []
  if (rows.length === 0) return <Card info><p>No notifications. You will see one when something is addressed to you, such as an action assigned or a report ready.</p></Card>
  return (
    <>
      {read.isError && <p role="alert" className="field__error">That was not marked read. Try again.</p>}
      <section className="item-list" aria-label="Notifications">
        <ul>
          {rows.map((n) => {
            const link = notificationLink(n)
            return (
              <SwipeItem key={n.notificationId} action={n.isRead ? undefined : { label: 'Mark read', icon: CheckCheck, run: () => read.mutate(n.notificationId) }}>
                <p className="item__title">{n.title}{!n.isRead && <span className="badge badge--info" style={{ marginInlineStart: 'var(--space-2)' }}>New</span>}</p>
                <p>{n.summary}</p>
                <p className="item__meta">
                  {actionNeeded(n.typeCode) ? <span className="badge badge--watch">Action needed</span> : <span className="muted">For information</span>}
                  <span className="muted">{formatAge(n.createdAtUtc, query.dataUpdatedAt)}</span>
                  {link && <Link className="btn btn--secondary btn--small" to={link.to} aria-label={`${link.label}: ${n.summary}`}><ArrowRight aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(link.label)}</Link>}
                </p>
              </SwipeItem>
            )
          })}
        </ul>
      </section>
    </>
  )
}
