import { Circle, CircleCheck, CircleHelp, Minus, TriangleAlert } from '../../../shared/ui/icons'
import type { StatusWord } from '../domain/statusCell'

/** Each word with its colour and icon, so that colour is never the only signal. */
const LOOK: Readonly<Record<StatusWord, readonly ['built' | 'partly' | 'open' | 'proposed', typeof Circle]>> = {
  Built: ['built', CircleCheck],
  'Partly built': ['partly', Circle],
  Proposed: ['proposed', Circle],
  'Not planned': ['proposed', Minus],
  'Not built': ['proposed', Minus],
  PARTLY: ['partly', Circle],
  OPEN: ['open', TriangleAlert],
  'N/A': ['proposed', Minus],
  'One by one': ['built', CircleCheck],
  'By phase': ['partly', Circle],
  'Not checked': ['open', CircleHelp],
  Yes: ['partly', CircleCheck],
  'Yes, for that request': ['partly', CircleCheck],
  'Marks only': ['partly', Circle],
  No: ['proposed', Minus],
  'Not until approved in writing': ['open', TriangleAlert],
}

export function StatusBubble({ status }: { status: StatusWord }) {
  const [tone, Icon] = LOOK[status]
  return <span className={`mk-build mk-build--${tone}`}><Icon aria-hidden="true" className="mk-build__icon" />{status}</span>
}
