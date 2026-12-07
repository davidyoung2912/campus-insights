import { createContext } from 'react'

/** A question an "Ask Winston" button hands to the sheet, optionally about one property (a public id). */
export interface AskRequest { question: string; propertyId?: string }

/** Null where the person may not ask, or the page has no Winston: the buttons then do not render. */
export const AskWinstonContext = createContext<((r: AskRequest) => void) | null>(null)
