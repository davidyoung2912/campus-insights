/** "Ask about this" (3.4): a fixed question from the labels on a mark, with no identifiers. */
import { markText, type Mark } from './model'

export const askQuestion = (title: string, mark: Mark): string => `Tell me about "${mark.label}" on the "${title}" picture. It shows: ${markText(mark)}.`
