import { useQuery } from '@tanstack/react-query'
import { listActions } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { myWeekPicture } from '../logic/myWeek'

/** The weeks around the dashboard's as-of date with my due actions on them. Without that date, or anything due, nothing is drawn. */
export function MyWeek({ asOfUtc }: { asOfUtc?: string }) {
  const { owner, user } = useWorkspace()
  const onAsk = useAskAboutMark('My deadlines')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'home-week'), queryFn: ({ signal }) => listActions({ assignedToMe: true, pageSize: 100 }, signal), enabled: !!user?.permissions.includes('ACTIONS.WRITE') })
  if (!asOfUtc || !query.data) return null
  return <Picture id="home-week" data={myWeekPicture(query.data.data.items, asOfUtc)} onAsk={onAsk} />
}
