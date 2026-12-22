import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { choosePackCommentary, listPackCommentary } from '../../../shared/api/cycleEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Button } from '../../../shared/ui/Button'
import { StickyNote } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'

/** The locked commentary a pack carries (COM-04): chosen while the pack is a draft, and covered by its second approval. */
export function PackCommentary({ agreementId, packId, label }: { agreementId: string; packId: string; label: string }) {
  const [open, setOpen] = useState(false)
  const client = useQueryClient()
  const key = ['pack-commentary', agreementId, packId]
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => listPackCommentary(agreementId, packId, signal), enabled: open })
  const choose = useMutation({ mutationFn: (ids: string[]) => choosePackCommentary(agreementId, packId, ids), onSuccess: (r) => client.setQueryData(key, r) })
  const data = query.data?.data
  const chosen = data?.items.filter((i) => i.chosen).map((i) => i.id) ?? []
  return (
    <div>
      <Button icon={StickyNote} variant="tertiary" aria-expanded={open} onClick={() => setOpen(!open)}>Commentary in the pack of {label}</Button>
      {open && (
        <>
          {query.isError && <p role="alert" className="field__error">{coordinationProblem(query.error)}</p>}
          {data && data.items.length === 0 && <p className="muted">{data.canChange ? 'No locked block fits this period.' : 'This pack carries no commentary.'}</p>}
          <ul className="plain">
            {data?.items.map((i) => (
              <li key={i.id}>
                <label className="check-row">
                  <input
                    type="checkbox"
                    checked={i.chosen}
                    disabled={!data.canChange || choose.isPending}
                    onChange={(e) => choose.mutate(e.target.checked ? [...chosen, i.id] : chosen.filter((c) => c !== i.id))}
                  />{' '}
                  {i.subjectLabel}, {formatDate(i.periodStart)}: {i.what}
                </label>
              </li>
            ))}
          </ul>
          {choose.isError && <p role="alert" className="field__error">{coordinationProblem(choose.error)}</p>}
        </>
      )}
    </div>
  )
}
