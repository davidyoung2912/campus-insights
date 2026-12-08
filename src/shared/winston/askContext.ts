import { createContext } from 'react'
import type { chartContext } from '../widgets/logic/winstonHandoff'

/** A question an "Ask Winston" button hands to the sheet, optionally about one property (a public id) or a chart (its display words only). */
export interface AskRequest { question: string; propertyId?: string; chart?: ReturnType<typeof chartContext> }

/** Null where the person may not ask, or the page has no Winston: the buttons then do not render. */
export const AskWinstonContext = createContext<((r: AskRequest) => void) | null>(null)
