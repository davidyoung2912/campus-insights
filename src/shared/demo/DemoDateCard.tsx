import { useMutation, useQueryClient } from '@tanstack/react-query'
import { setDemoDate } from '../api/expansionEndpoints'
import { saveProblem } from '../property/saveProblem'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { ArrowRight, CalendarClock, CalendarPlus, RotateCcw } from '../ui/icons'
import { formatDate } from '../widgets/logic/format'
import { stepDate } from './demoDate'
import { useDemoDate } from './useDemoDate'

/** The time machine, for a data administrator. Every cached figure is fetched again after a move. */
export function DemoDateCard() {
  const query = useDemoDate()
  const client = useQueryClient()
  const move = useMutation({ mutationFn: setDemoDate, onSuccess: () => client.invalidateQueries() })
  const date = query.data?.data
  if (!date) return null
  const to = (days: number) => move.mutate(stepDate(date.today, days, date.earliest, date.latest))
  return (
    <Card>
      <h2>Demonstration date</h2>
      <p><strong>{formatDate(date.today)}</strong>{date.isMoved ? ' (moved)' : ' (the real date)'}</p>
      <p className="muted">Moves the date for everyone using this demonstration, from {formatDate(date.earliest)} to {formatDate(date.latest)}. It returns to the real date when the service restarts.</p>
      <div className="work-actions">
        <Button icon={ArrowRight} variant="secondary" disabled={move.isPending || date.today >= date.latest} onClick={() => to(7)}>Forward a week</Button>
        <Button icon={CalendarPlus} variant="secondary" disabled={move.isPending || date.today >= date.latest} onClick={() => to(28)}>Forward four weeks</Button>
        <Button icon={CalendarClock} variant="tertiary" disabled={move.isPending || date.today <= date.earliest} onClick={() => to(-7)}>Back a week</Button>
        {date.isMoved && <Button icon={RotateCcw} variant="secondary" disabled={move.isPending} onClick={() => move.mutate(null)}>Return to today</Button>}
      </div>
      {move.isError && <Banner kind="danger" title="The date was not changed"><p>{saveProblem(move.error)}</p></Banner>}
    </Card>
  )
}
