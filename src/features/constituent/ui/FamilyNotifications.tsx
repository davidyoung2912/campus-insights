import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Bell, BellOff, ListChecks, Lock } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { logSummary } from '../domain/familyMoveIn'
import { deliverySplitPicture } from '../domain/familySharedPictures'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilyNotificationChoice, useFamilyNotifications } from '../hooks/useFamilyMoveIn'

/**
 * The person's own notification choices for this relationship, apart from the resident's, and the log of what would be sent under them. Nothing is delivered by the demonstration.
 * The server decides which categories a relationship may choose about and that an emergency cannot be turned off.
 */
export function FamilyNotifications() {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  const query = useFamilyNotifications(relationshipId)
  const choice = useFamilyNotificationChoice(relationshipId)
  const ask = useHelpAboutPictures()
  if (!query.data) {
    return query.isPending ? <Skeleton height="6rem" /> : (
      <Banner kind="warning" title="Your notification choices could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>The server could not be reached. Nothing was changed.</p>
      </Banner>
    )
  }
  const d = query.data.data
  const message = choice.isError ? (isApiError(choice.error) ? choice.error.message : 'That did not work and nothing was changed. Try again.') : ''
  return (
    <Card labelledBy="family-notify-h">
      <h2 id="family-notify-h">Notifications</h2>
      <p className="muted">{d.note}</p>
      {message && <Banner kind="warning" title="That did not work"><p>{message}</p></Banner>}
      <ul className="family-tasks">
        {d.categories.map((c) => (
          <li key={c.code} className="family-task">
            <div>
              <strong>{c.title}</strong>
              <p className="muted">{c.explanation}</p>
            </div>
            <div className="family-task__when">
              <span className={`family-badge family-badge--${c.enabled ? 'good' : 'neutral'}`}>{c.enabled ? 'On' : 'Off'}</span>
              {c.locked
                ? <span><Lock className="btn__icon" aria-hidden="true" /> Always on</span>
                : <Button icon={c.enabled ? BellOff : Bell} variant="secondary" disabled={choice.isPending} onClick={() => choice.mutate({ category: c.code, enabled: !c.enabled })}>{c.enabled ? 'Turn off' : 'Turn on'}</Button>}
            </div>
          </li>
        ))}
      </ul>
      <h3>What would be sent</h3>
      <p role="status">{logSummary(d.log)}</p>
      <Picture id="family-delivery" data={deliverySplitPicture(d.log)} points={[]} onAsk={ask} />
      {d.log.length > 0 && (
        <ul className="family-tasks">
          {d.log.map((l, i) => (
            <li key={`${l.category}-${i}`} className="family-task">
              <div><strong>{l.categoryTitle}</strong><p>{l.text}</p></div>
              <div className="family-task__when"><span className={`family-badge family-badge--${l.sent ? 'good' : 'neutral'}`}>{l.sent ? 'Would be sent' : 'Not sent'}</span><span>{l.reason}</span></div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}
