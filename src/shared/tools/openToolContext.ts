import { createContext } from 'react'

/** Opens the tool drawer on one tool. Null outside the app frame. */
export const OpenToolContext = createContext<((code: string) => void) | null>(null)
