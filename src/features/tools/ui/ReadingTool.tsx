import { useSyncExternalStore } from 'react'
import { pageReadings } from '../../../shared/tools/pageReadings'
import { CopyBox } from './CopyBox'
import type { ToolViewProps } from './toolViews'

/** A page tool whose text the screen made: show it, to copy. */
export default function ReadingTool({ tool }: ToolViewProps) {
  const text = useSyncExternalStore(pageReadings.subscribe, pageReadings.get)[tool.code]
  return text ? <CopyBox label={tool.title} text={text} note="From the answer on screen. Nothing is saved or sent." /> : <p>This reads the answer on the page. Wait for it, or change the view.</p>
}
