import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { acknowledgePublication, askAboutPublication, getOwnerPublications } from '../../../shared/api/publicationEndpoints'
import type { OwnerPublicationsData } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { PublicationBody } from '../../../shared/publications/ui/PublicationBody'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { CircleCheck, Send } from '../../../shared/ui/icons'

const KEY = ['owner-publications']

/** What Campus has shared with this owner (collaboration C9). Staff get an empty list and see nothing here. */
export function OwnerShared() {
  const query = useQuery({ queryKey: KEY, queryFn: ({ signal }) => getOwnerPublications(signal) })
  const items = query.data?.data.items ?? []
  if (items.length === 0) return null
  return (
    <Card labelledBy="owner-shared-h">
      <h2 id="owner-shared-h">Shared with you</h2>
      <section className="item-list" aria-label="Publications from Campus">
        <ul>{items.map((p) => <Publication key={p.item.id} publication={p} />)}</ul>
      </section>
    </Card>
  )
}

function Publication({ publication: p }: { publication: OwnerPublicationsData['items'][number] }) {
  const client = useQueryClient()
  const [text, setText] = useState('')
  const done = () => client.invalidateQueries({ queryKey: KEY })
  const acknowledge = useMutation({ mutationFn: () => acknowledgePublication(p.item.id!), onSuccess: done })
  const ask = useMutation({ mutationFn: () => askAboutPublication(p.item.id!, text), onSuccess: () => { setText(''); void done() } })
  const error = acknowledge.error ?? ask.error
  return (
    <li className="item">
      <p className="muted">{p.vehicleName}</p>
      <PublicationBody item={p.item} />
      {p.replyNote && <p role="status" className="muted">{p.replyNote}</p>}
      {error && <p role="alert" className="field__error">{coordinationProblem(error)}</p>}
      {p.canAcknowledge && <Button icon={CircleCheck} variant="secondary" disabled={acknowledge.isPending} onClick={() => acknowledge.mutate()}>Acknowledge</Button>}
      {!p.item.withdrawn && (
        <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); ask.mutate() }}>
          <Field label={`Ask about ${p.item.title ?? 'this'}`} maxLength={500} value={text} onChange={(e) => setText(e.target.value)} />
          <Button icon={Send} type="submit" disabled={!text.trim() || ask.isPending}>Send question</Button>
        </form>
      )}
    </li>
  )
}
