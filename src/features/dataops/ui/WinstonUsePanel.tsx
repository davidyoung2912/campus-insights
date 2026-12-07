import { useQuery } from '@tanstack/react-query'
import { useId } from 'react'
import { getWinstonUse } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The Winston use report (X7), for data administrators: what was offered, confirmed and dismissed. Counts only; the time saved is an untuned estimate the server computes. */
export function WinstonUsePanel() {
  const { owner } = useWorkspace()
  const headingId = useId()
  const query = useQuery({ queryKey: queryKeys.analytics(owner, 'winston-use'), queryFn: ({ signal }) => getWinstonUse(signal), staleTime: 60_000 })
  if (query.isPending) return null
  if (query.isError) return <Card labelledBy={headingId}><h2 id={headingId}>Winston use</h2><p role="alert">The use report could not load.</p></Card>
  const d = query.data.data
  const used = d.kinds.filter((k) => k.offered + k.confirmed + k.dismissed > 0)
  return (
    <Card labelledBy={headingId}>
      <h2 id={headingId}>Winston use, last {d.days} days</h2>
      {!d.enabled && <p>Winston is switched off.</p>}
      {d.enabled && d.disabledKinds.length > 0 && <p>Switched off: {d.disabledKinds.join(', ')}.</p>}
      {used.length === 0 ? <p>No prepared steps have been opened in this period.</p> : (
        // oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex -- a scrollable region must be reachable by keyboard
        <div style={{ overflowX: 'auto' }} tabIndex={0} role="region" aria-labelledby={headingId}>
          <table>
            <thead><tr><th scope="col">Step</th><th scope="col">Opened</th><th scope="col">Confirmed</th><th scope="col">Cancelled</th></tr></thead>
            <tbody>{used.map((k) => <tr key={k.kind}><th scope="row">{k.title}</th><td>{k.offered}</td><td>{k.confirmed}</td><td>{k.dismissed}</td></tr>)}</tbody>
          </table>
        </div>
      )}
      <p className="muted">Estimated time saved: {d.estimatedMinutesSaved} minutes, assuming {d.minutesPerConfirmedStep} minutes per confirmed step (an untuned starting value).</p>
      <p className="muted">{d.notice}</p>
    </Card>
  )
}
