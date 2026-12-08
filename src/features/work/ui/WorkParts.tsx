import { useMinimumDuration } from '../../../shared/hooks/useMinimumDuration'
import { Link } from 'react-router'
import { CircleAlert, Info, TriangleAlert, RotateCcw, Check } from '../../../shared/ui/icons'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { problemText, referenceOfError } from '../logic/problemText'
import { PageLoading } from '../../../shared/ui/Skeleton'
import type { ActionSummary } from '../../../shared/api/types'
import { words } from '../logic/workRules'
import { SwipeItem } from '../../../shared/ui/SwipeItem'

const LEVEL: Readonly<Record<string, { tone: 'bad' | 'watch' | 'info'; icon: typeof Info }>> = {
  CRITICAL: { tone: 'bad', icon: CircleAlert },
  HIGH: { tone: 'bad', icon: CircleAlert },
  MEDIUM: { tone: 'watch', icon: TriangleAlert },
  LOW: { tone: 'info', icon: Info },
}

/** Severity or priority as a labelled badge with an icon, never colour alone. */
export function LevelBadge({ code }: { code: string }) {
  const l = LEVEL[code] ?? LEVEL.LOW
  return <span className={`badge badge--${l.tone}`}><l.icon aria-hidden="true" /> {words(code)}</span>
}

export const StatusBadge = ({ code }: { code: string }) => <span className="badge badge--neutral">{words(code)}</span>

/** The shared loading and failure states of a work query; returns null when the data is ready for the caller to draw. */
export function QueryGate({ query, label }: { query: { isPending: boolean; isError: boolean; error: unknown; refetch: () => unknown }; label: string }) {
  const loading = useMinimumDuration(query.isPending)
  if (loading) return <PageLoading label={`Loading ${label}`} />
  if (!query.isError) return null
  const ref = referenceOfError(query.error)
  return (
    <Banner kind="danger" title={`Could not load ${label}`} action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{problemText(query.error, `loading ${label}`)}{ref ? ` Reference ${ref}.` : ''}</p>
    </Banner>
  )
}

export function ActionRow({ a, onComplete }: { a: ActionSummary; onComplete?: () => void }) {
  const open = a.statusCode === 'OPEN' || a.statusCode === 'IN_PROGRESS'
  return (
    <SwipeItem action={onComplete && open ? { label: 'Complete', icon: Check, run: onComplete } : undefined}>
      <p className="item__title"><Link to={`/work/actions/${a.actionId}`}>{a.title}</Link></p>
      <p className="item__meta">
        <LevelBadge code={a.priorityCode} />
        <StatusBadge code={a.statusCode} />
        {a.isOverdue && <span className="badge badge--bad"><TriangleAlert aria-hidden="true" /> Overdue</span>}
        {a.dueDate && <span>Due {a.dueDate}</span>}
        {a.assignedToName && <span className="muted">{a.assignedToName}</span>}
      </p>
    </SwipeItem>
  )
}
