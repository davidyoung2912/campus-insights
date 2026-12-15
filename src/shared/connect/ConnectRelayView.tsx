import type { ConnectRelayShownData } from '../api/types'
import { Card } from '../ui/Card'
import { CalendarDays, ExternalLink, Link2, Megaphone } from '../ui/icons'
import { freshnessTone, noticeProvenance, relaySummary } from './connectRelay'

/**
 * What Campus Connect shares for the person's own property, drawn the same way in Campus Living and Campus Family. Relayed emergency notices come first and are always labelled with
 * their source, issue time, relay time and freshness, apart from the property's own service notices. Links are shown with the site they open. Nothing is drawn when nothing is shared.
 * Everything here is what the server sent; the browser decides nothing about who may see what.
 */
export function ConnectRelayView({ data, idPrefix }: { data: ConnectRelayShownData; idPrefix: string }) {
  if (data.notices.length === 0 && data.links.length === 0) return null
  return (
    <>
      {data.notices.length > 0 && (
        <Card labelledBy={`${idPrefix}-notices-h`}>
          <h2 id={`${idPrefix}-notices-h`}><Megaphone className="btn__icon" aria-hidden="true" /> Emergency notices passed on</h2>
          <p role="status">{relaySummary({ notices: data.notices, links: [] })}</p>
          <ul className="plain">
            {data.notices.map((n) => (
              <li key={n.id}>
                <strong>{n.categoryTitle}</strong> <span className={`badge badge--${freshnessTone(n.freshness)}`}>{n.freshnessLabel}</span>
                <p>{n.note}</p>
                <p className="muted">{noticeProvenance(n)}</p>
              </li>
            ))}
          </ul>
          <p className="muted">{data.noticesNote}</p>
        </Card>
      )}
      {data.links.length > 0 && (
        <Card labelledBy={`${idPrefix}-links-h`}>
          <h2 id={`${idPrefix}-links-h`}><Link2 className="btn__icon" aria-hidden="true" /> Links from your university</h2>
          <ul className="plain">
            {data.links.map((l) => (
              <li key={l.id}>
                {l.kind === 'CALENDAR' ? <CalendarDays className="btn__icon" aria-hidden="true" /> : <ExternalLink className="btn__icon" aria-hidden="true" />}{' '}
                <a href={l.url} target="_blank" rel="noopener noreferrer">{l.title}<span className="visually-hidden"> (opens {l.host} in a new tab)</span></a>
                <span className="muted"> {l.kindTitle}, {l.host}</span>
              </li>
            ))}
          </ul>
          <p className="muted">{data.linksNote}</p>
        </Card>
      )}
    </>
  )
}
