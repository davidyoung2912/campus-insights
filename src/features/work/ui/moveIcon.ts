import { Ban, CircleCheck, CircleSlash, Eye, Play, RotateCcw, X, type LucideIcon } from '../../../shared/ui/icons'

const ICONS: Readonly<Record<string, LucideIcon>> = { OPEN: RotateCcw, IN_PROGRESS: Play, BLOCKED: Ban, COMPLETED: CircleCheck, CANCELLED: X, ACKNOWLEDGED: Eye, RESOLVED: CircleCheck, DISMISSED: CircleSlash }

/** The icon beside a status move, matching the words from `moveLabel`. */
export const moveIcon = (to: string): LucideIcon => ICONS[to] ?? CircleCheck
