/** "Ask about this" (3.4): a fixed question from the labels on a mark, with no identifiers. */
import { markText, type Mark } from './model'

/** The helper topic every app carries about reading a picture. */
export const PICTURE_TOPIC_ID = 'pictures'
export const PICTURE_TOPIC = {
  id: PICTURE_TOPIC_ID, title: 'Reading the pictures',
  text: 'A picture shows the same items as the list below it. Tap a mark for its details, Show in list to find its row, or View as list to read it as text. A picture changes nothing by itself.',
  keywords: ['picture', 'chart', 'timeline', 'board', 'show me'],
}

export const askQuestion = (title: string, mark: Mark): string => `Tell me about "${mark.label}" on the "${title}" picture. It shows: ${markText(mark)}.`
