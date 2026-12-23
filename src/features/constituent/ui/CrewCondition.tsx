import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getCrewConditionChecks, recordCrewConditionCheck } from '../../../shared/api/fieldEndpoints'
import { isApiError } from '../../../shared/api/errors'
import type { CrewConditionCheckRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { FieldCheckForm } from '../../../shared/ui/FieldCheckForm'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { unitChecksPicture } from '../domain/crewMorePictures'

/** A technician's pest, water or unit check on the job they are at. */
export function CrewCondition({ jobId, relationshipId }: { jobId: string; relationshipId: string | undefined }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = ['crew-condition', owner, jobId, relationshipId] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getCrewConditionChecks(jobId, relationshipId, signal) })
  const save = useMutation({ mutationFn: (body: CrewConditionCheckRequest) => recordCrewConditionCheck(jobId, relationshipId, body), onSuccess: (r) => client.setQueryData(key, r) })
  const d = query.data?.data
  if (!d) return null
  return (
    <section>
      <h3>Unit checks{d.unitCode ? <span className="muted"> {d.unitCode}</span> : null}</h3>
      <Picture id="crew-unit-checks" data={unitChecksPicture(d)} points={[]} />
      {d.checks.map((c) => <p key={c.checkId}>{c.kindLabel}: {c.findings.length ? c.findings.join('; ') : 'nothing needs attention'}.</p>)}
      {d.canRecord ? <FieldCheckForm kinds={d.kinds} busy={save.isPending} onSave={(check, done) => save.mutate(check, { onSuccess: done })} /> : <p className="muted">{d.block}</p>}
      {save.isError && <Banner kind="warning" title="The check was not saved"><p>{isApiError(save.error) ? save.error.message : 'Try again.'}</p></Banner>}
    </section>
  )
}
