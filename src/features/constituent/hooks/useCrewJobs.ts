import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  acceptCrewJob, addCrewEvidence, addCrewUnitRecord, addCrewLine, arriveCrewJob, askCrewJob, assignCrewJob, blockCrewJob, completeCrewJob, declineCrewJob, getCrewBatches, getCrewField, getCrewJobs, planCrewBatch,
  removeCrewLine, setCrewBatchUnit, setCrewCheck,
} from '../../../shared/api/crewEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'

function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return queryKeys.constituent({ userId, persona: null }, 'crew')
}

/** The jobs offered to the signed-in vendor person's company, for one relationship (a public id). The key is owned by the signed-in person. */
export function useCrewJobs(relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'jobs', relationshipId ?? ''], queryFn: ({ signal }) => getCrewJobs(relationshipId, signal) })
}

/** Every change answers with the refreshed queue, which replaces the cached one; the company page is refreshed too (it shows what can be offered). */
export function useCrewJobActions(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const base = useOwnKey()
  const key = [...base, 'jobs', relationshipId ?? '']
  const onSuccess = (data: Awaited<ReturnType<typeof getCrewJobs>>) => qc.setQueryData(key, data)
  return {
    accept: useMutation({ mutationFn: (jobId: string) => acceptCrewJob(jobId, relationshipId), onSuccess }),
    decline: useMutation({ mutationFn: (v: { jobId: string; reasonCode: string }) => declineCrewJob(v.jobId, v.reasonCode, relationshipId), onSuccess }),
    assign: useMutation({ mutationFn: (v: { jobId: string; workerId: string }) => assignCrewJob(v.jobId, v.workerId, relationshipId), onSuccess }),
    record: useMutation({ mutationFn: (v: { jobId: string; kind: string; note: string }) => addCrewUnitRecord(v.jobId, v.kind, v.note, relationshipId) }),
    ask: useMutation({ mutationFn: (v: { jobId: string; topic: string; note: string | null }) => askCrewJob(v.jobId, v.topic, v.note, relationshipId), onSuccess }),
  }
}

/** The work on site for one job (a public id). Opened only from an accepted job in the queue. */
export function useCrewField(jobId: string, relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'field', jobId, relationshipId ?? ''], queryFn: ({ signal }) => getCrewField(jobId, relationshipId, signal) })
}

/** Every change answers with the refreshed job, which replaces the cached one; the queue is refreshed too because it shows where each job stands. */
export function useCrewFieldActions(jobId: string, relationshipId: string | undefined) {
  const qc = useQueryClient()
  const base = useOwnKey()
  const onSuccess = (data: Awaited<ReturnType<typeof getCrewField>>) => {
    qc.setQueryData([...base, 'field', jobId, relationshipId ?? ''], data)
    void qc.invalidateQueries({ queryKey: [...base, 'jobs', relationshipId ?? ''] })
  }
  return {
    arrive: useMutation({ mutationFn: () => arriveCrewJob(jobId, relationshipId), onSuccess }),
    check: useMutation({ mutationFn: (v: { itemCode: string; done: boolean }) => setCrewCheck(jobId, v.itemCode, v.done, relationshipId), onSuccess }),
    addLine: useMutation({ mutationFn: (v: { kind: string; itemCode: string | null; quantity: number }) => addCrewLine(jobId, v, relationshipId), onSuccess }),
    removeLine: useMutation({ mutationFn: (lineId: string) => removeCrewLine(jobId, lineId, relationshipId), onSuccess }),
    evidence: useMutation({ mutationFn: (sampleCode: string) => addCrewEvidence(jobId, sampleCode, relationshipId), onSuccess }),
    block: useMutation({ mutationFn: (reasonCode: string) => blockCrewJob(jobId, reasonCode, relationshipId), onSuccess }),
    complete: useMutation({ mutationFn: () => completeCrewJob(jobId, relationshipId), onSuccess }),
  }
}

/** The signed-in vendor person's crew batches (CRW5), for one relationship (a public id). The key is owned by the signed-in person. */
export function useCrewBatches(relationshipId: string | undefined) {
  const base = useOwnKey()
  return useQuery({ queryKey: [...base, 'batches', relationshipId ?? ''], queryFn: ({ signal }) => getCrewBatches(relationshipId, signal) })
}

/** Every change answers with the refreshed list, which replaces the cached one. */
export function useCrewBatchActions(relationshipId: string | undefined) {
  const qc = useQueryClient()
  const base = useOwnKey()
  const key = [...base, 'batches', relationshipId ?? '']
  const onSuccess = (data: Awaited<ReturnType<typeof getCrewBatches>>) => qc.setQueryData(key, data)
  return {
    plan: useMutation({ mutationFn: (v: { propertyId: string; phaseCode: string; workDate: string; leadId: string; turnIds: readonly string[] }) => planCrewBatch(v, relationshipId), onSuccess }),
    mark: useMutation({ mutationFn: (v: { batchId: string; turnId: string; status: string; reasonCode: string | null }) => setCrewBatchUnit(v.batchId, v.turnId, v.status, v.reasonCode, relationshipId), onSuccess }),
  }
}
