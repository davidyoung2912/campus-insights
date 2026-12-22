import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createMeetingPack, listMeetingPacks, recordMeetingHeld, updateMeetingPack } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { MeetingPackRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useMeetingPacks() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'meeting-packs', {}), queryFn: ({ signal }) => listMeetingPacks(signal) })
}

function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}

export const useCreatePack = () => useChange((b: MeetingPackRequest) => createMeetingPack(b))
export const useUpdatePack = () => useChange((a: { id: string; body: MeetingPackRequest }) => updateMeetingPack(a.id, a.body))
export const useRecordHeld = () => useChange((a: { id: string; heldOn: string; notes?: string; absentIds?: string[] }) => recordMeetingHeld(a.id, { heldOn: a.heldOn, notes: a.notes, absentIds: a.absentIds }))
