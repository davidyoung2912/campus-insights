import { use } from 'react'
import { askQuestion } from '../visual/logic/ask'
import type { Mark } from '../visual/logic/model'
import { AskWinstonContext } from './askContext'

/** "Ask about this" for a picture in Campus Insights; undefined where the person may not ask, so the button does not show. */
export function useAskAboutMark(title: string): ((mark: Mark) => void) | undefined {
  const ask = use(AskWinstonContext)
  return ask ? (mark) => ask({ question: askQuestion(title, mark) }) : undefined
}
