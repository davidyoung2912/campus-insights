import { useCallback } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'
import { useLiveChanges } from './useLiveChanges'

/** Mounted once in the staff frame. It draws nothing: a change makes the work lists (actions, exceptions, notices, inbox) read again through REST. */
export function LiveUpdates() {
  const client = useQueryClient()
  const { owner, user } = useWorkspace()
  const refresh = useCallback(() => void client.invalidateQueries({ queryKey: queryKeys.work(owner) }), [client, owner])
  useLiveChanges(!!user?.permissions.includes('PORTFOLIO.READ'), owner.userId, refresh)
  return null
}
