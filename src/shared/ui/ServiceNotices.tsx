import { useQuery } from '@tanstack/react-query'
import { listActiveServiceNotices } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { noticeKind, runbookLabel, sortNotices } from '../notices/notices'
import { useWorkspace } from '../workspace/useWorkspace'
import { Banner } from './Banner'

/** Active service notices (OPS-003): an incident, a warning or a note from the data team, shown above the page for everyone. Checked every five minutes; a failed check shows nothing. */
export function ServiceNotices() {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'service-notices'), queryFn: ({ signal }) => listActiveServiceNotices(signal), refetchInterval: 300_000, retry: false })
  const items = sortNotices(q.data?.data.items ?? [])
  if (items.length === 0) return null
  return (
    <>
      {items.map((n) => (
        <Banner key={n.noticeId} kind={noticeKind(n.severityCode)} title={n.title}>
          <p>{n.body}</p>
          {n.runbookCode && <p className="muted">Runbook: {runbookLabel(n.runbookCode)}</p>}
        </Banner>
      ))}
    </>
  )
}
