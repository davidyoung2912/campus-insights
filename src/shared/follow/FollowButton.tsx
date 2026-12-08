import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../api/queryKeys'
import { follow, listFollows, unfollow } from '../api/teamworkEndpoints'
import type { FollowRequest } from '../api/types'
import { Button } from '../ui/Button'
import { Eye, X } from '../ui/icons'
import { useWorkspace } from '../workspace/useWorkspace'

/** Follow or stop following a property, one of its measures, or an action. The server tells you when it changes materially. */
export function FollowButton({ target, label }: { target: FollowRequest; label: string }) {
  const { owner, user } = useWorkspace()
  const client = useQueryClient()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const list = useQuery({ queryKey: queryKeys.team(owner, 'follows'), queryFn: ({ signal }) => listFollows(signal), enabled: allowed })
  const existing = list.data?.data.items.find((f) => f.kindCode === target.kindCode && (target.actionId ? f.actionId === target.actionId : f.propertyId === target.propertyId && (f.measureCode ?? undefined) === target.measureCode))
  const change = useMutation({
    mutationFn: () => (existing ? unfollow(existing.followId) : follow(target)),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.team(owner) }),
  })
  if (!allowed || !list.isSuccess) return null
  return (
    <Button icon={existing ? X : Eye} variant="secondary" disabled={change.isPending} aria-pressed={!!existing} onClick={() => change.mutate()}>
      {existing ? `Stop following ${label}` : `Follow ${label}`}
    </Button>
  )
}
