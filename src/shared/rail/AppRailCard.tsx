import { Link } from 'react-router'
import { useSession } from '../auth/useSession'
import { Bell } from '../ui/icons'
import { railStorageKey, type RailEntry } from './railCard'
import { RailFrame } from './RailFrame'
import { RailPages } from './RailPages'
import { useRailPages } from './useRailPages'

interface Props {
  /** Keeps one app's and one kind of person's pages apart from another's on a shared device. */
  scope: string
  entry: RailEntry | null
  /** The page keys this person can open. */
  allowed: ReadonlySet<string>
  /** A line about what is waiting, with where to see it. */
  waiting?: { text: string; to: string }
}

/** The rail card of the apps other than Campus Insights: what is waiting, then pinned and recent pages. */
export function AppRailCard({ scope, entry, allowed, waiting }: Props) {
  const userId = useSession()?.user.userId ?? ''
  const pages = useRailPages(railStorageKey(userId, scope), entry, allowed)
  if (pages.empty && !waiting) return null
  return (
    <RailFrame>
      {waiting && (
        <div className="rail-card__group">
          <Link className="rail-card__link" to={waiting.to}>
            <Bell aria-hidden="true" />
            <span>{waiting.text}</span>
          </Link>
        </div>
      )}
      <RailPages pages={pages} />
    </RailFrame>
  )
}
