import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getAction, getException, getExceptionPlan, listActionAssignees, listActionComments, listActions, listExceptions } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** What a failed query tells a screen: the code to choose wording from and the reference to quote. */
export const failureOf = (error: unknown) => ({ errorCode: isApiError(error) ? error.code : error ? 'server' : undefined, reference: isApiError(error) ? error.reference : undefined })

/** Actions in the user's scope; the context bar's property narrows them. The list is filtered into views in `workRules`. */
export function useActions(assignedToMe: boolean) {
  const { owner, selection } = useWorkspace()
  const params = { assignedToMe: assignedToMe ? 'true' : 'false', ...(selection?.propertyId ? { propertyId: selection.propertyId } : {}) }
  return useQuery({
    queryKey: queryKeys.work(owner, 'actions', params),
    queryFn: ({ signal }) => listActions({ assignedToMe, propertyId: selection?.propertyId, pageSize: 100 }, signal),
    enabled: selection !== null,
  })
}

export function useExceptions() {
  const { owner, selection } = useWorkspace()
  const params: Record<string, string> = selection?.propertyId ? { propertyId: selection.propertyId } : {}
  return useQuery({
    queryKey: queryKeys.work(owner, 'exceptions', params),
    queryFn: ({ signal }) => listExceptions({ ...params, pageSize: 100 }, signal),
    enabled: selection !== null,
  })
}

export function useAction(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'action', { id }), queryFn: ({ signal }) => getAction(id, signal) })
}

/** The notes on an action, oldest first. Refreshed after any work write (same key prefix). */
export function useActionNotes(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'action-notes', { id }), queryFn: ({ signal }) => listActionComments(id, signal) })
}

/** Who an action at this property can go to; waits until a property is chosen. */
export function useAssignees(propertyId: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'assignees', { propertyId }), queryFn: ({ signal }) => listActionAssignees(propertyId, signal), enabled: propertyId !== '' })
}

export function useException(id: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'exception', { id }), queryFn: ({ signal }) => getException(id, signal) })
}

/** The suggested plan of the rule that raised an exception; asked for only where a rule did. */
export function useExceptionPlan(id: string, raisedByRule: boolean) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'exception-plan', { id }), queryFn: ({ signal }) => getExceptionPlan(id, signal), enabled: raisedByRule })
}

/** A write. Any success refreshes every work list and record (one key prefix), so a status change shows everywhere at once. */
export function useWorkMutation<TArgs, TResult>(fn: (args: TArgs) => Promise<TResult>) {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.work(owner) }) })
}
