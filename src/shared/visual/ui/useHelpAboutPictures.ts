import { use } from 'react'
import { HelpAskContext } from '../../helper/helpAsk'
import { PICTURE_TOPIC_ID } from '../logic/ask'

/** "Ask about this" outside Insights: open the helper on how the pictures read. No server call and nothing from the mark is sent. Absent without a helper. */
export function useHelpAboutPictures(): (() => void) | undefined {
  const open = use(HelpAskContext)
  return open ? () => open(PICTURE_TOPIC_ID) : undefined
}
