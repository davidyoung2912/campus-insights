import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createAnnotation, listAnnotations, removeAnnotation } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import type { AnnotationCreateRequest } from '../../api/types'
import { useWorkspace } from '../../workspace/useWorkspace'

export type NoteAnchor = { propertyId?: string; reportId?: string }

export function useNotes(anchor: NoteAnchor) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'notes', { propertyId: anchor.propertyId ?? '', reportId: anchor.reportId ?? '' }), queryFn: ({ signal }) => listAnnotations(anchor, signal) })
}

function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}

export const useAddNote = () => useChange((b: AnnotationCreateRequest) => createAnnotation(b))
export const useRemoveNote = () => useChange((id: string) => removeAnnotation(id))
