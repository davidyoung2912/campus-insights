import { Banner } from '../ui/Banner'
import { formatDate } from '../widgets/logic/format'
import { useDemoDate } from './useDemoDate'

/** Shown on every page while the demonstration date is moved, so nobody mistakes it for today. */
export function DemoDateNote() {
  const date = useDemoDate().data?.data
  if (!date?.isMoved) return null
  return <Banner kind="info" title={`Demonstration date: ${formatDate(date.today)}`}><p>Figures are as of this date. What happens in the data was written in advance and does not respond to decisions made here.</p></Banner>
}
