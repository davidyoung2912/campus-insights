import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { listKnowledge } from '../api/knowledgeEndpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'

/** The saved pages attached to a playbook step, read only when somebody opens them (KNW-04). */
export function HowWeDoThis({ playbookCode }: { playbookCode: string }) {
  const { owner } = useWorkspace()
  const [open, setOpen] = useState(false)
  const query = useQuery({ queryKey: queryKeys.work(owner, 'knowledge', { playbookCode }), queryFn: ({ signal }) => listKnowledge({ playbookCode }, signal), enabled: open })
  const notes = query.data?.data.notes ?? []
  return (
    <details className="fold" onToggle={(e) => setOpen(e.currentTarget.open)}>
      <summary><h5>How we do this</h5></summary>
      {query.isError && <p>The pages could not be loaded.</p>}
      {query.isSuccess && notes.length === 0 && <p className="muted">No page has been saved for this step.</p>}
      {notes.map((n) => (
        <div key={n.id}>
          <p><strong>{n.title}</strong></p>
          <p>{n.answer}</p>
          <p className="muted">{n.ownerName}{n.reviewDue ? '. Due for review.' : ''}</p>
        </div>
      ))}
    </details>
  )
}
