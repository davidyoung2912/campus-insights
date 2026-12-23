import { useQuery } from '@tanstack/react-query'
import { useDeferredValue } from 'react'
import { Link } from 'react-router'
import { findEarlierAnswers } from '../api/knowledgeEndpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'

/** What has been answered before, shown while a question is being written (KNW-02). */
export function EarlierAnswers({ question }: { question: string }) {
  const { owner } = useWorkspace()
  const asked = useDeferredValue(question.trim())
  const query = useQuery({ queryKey: queryKeys.work(owner, 'knowledge-earlier', { q: asked }), queryFn: ({ signal }) => findEarlierAnswers(asked, signal), enabled: asked.length >= 12, placeholderData: (previous) => previous })
  const hits = asked.length >= 12 ? (query.data?.data ?? []) : []
  if (hits.length === 0) return null
  return (
    <section aria-label="Answered before">
      <p><strong>Answered before</strong></p>
      <ul className="plain-list">{hits.map((h) => <li key={h.id}><Link to={h.route}>{h.title}</Link>: {h.snippet}</li>)}</ul>
    </section>
  )
}
