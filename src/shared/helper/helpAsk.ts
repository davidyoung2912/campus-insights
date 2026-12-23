import { createContext } from 'react'

/** A frame offers its helper here, so a picture's "Ask about this" can open a help topic. It calls no server and passes no account data. */
export const HelpAskContext = createContext<((topicId: string) => void) | null>(null)
