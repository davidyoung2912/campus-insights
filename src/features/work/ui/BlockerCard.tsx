import { useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { addBlocker, clearBlocker, getBlockers } from '../../../shared/api/caseEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { BlockerAddRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, X } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { BLOCKER_KINDS, waitingOn } from '../logic/cases'
import { problemText } from '../logic/problemText'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { blockerFlow } from '../logic/pictures'

/** What an action or a case is waiting on, as a chain: the first thing to unstick is marked. */
export function BlockerCard({ itemType, itemId }: { itemType: 'ACTION' | 'CASE'; itemId: string }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'blockers', { id: itemId }), queryFn: ({ signal }) => getBlockers(itemType, itemId, signal) })
  const clear = useWorkMutation((blockerId: string) => clearBlocker(blockerId))
  const [adding, setAdding] = useState(false)
  const onAsk = useAskAboutMark('Waiting on')
  const list = query.data?.data
  if (!list || (list.blockers.length === 0 && !list.canAdd)) return null
  return (
    <Card>
      <div className="item-row">
        <h2>Waiting on</h2>
        {list.canAdd && <Button icon={Ban} variant="secondary" onClick={() => setAdding(true)}>{itemType === 'ACTION' ? 'Mark blocked' : 'Add a blocker'}</Button>}
      </div>
      {list.blockers.length === 0 && <p className="muted">Nothing is in the way.</p>}
      <Picture id="waiting-on" data={blockerFlow(list.blockers, itemId)} onAsk={onAsk} />
      <ul className="ranking__list">
        {list.blockers.map((b) => (
          <li className="item" key={b.blockerId} style={{ marginInlineStart: `calc(var(--space-4) * ${b.depth})` }}>
            <p className="item__title">{b.onId ? <Link to={`/work/actions/${b.onId}`}>{waitingOn(b)}</Link> : waitingOn(b)}</p>
            <p className="item__meta">
              {b.first && list.blockers.length > 1 && <span className="badge badge--bad">Unstick this first</span>}
              {b.itemId !== itemId && <span>Holds up: {b.itemTitle}</span>}
              <span>Recorded by {b.byName}</span>
            </p>
            {b.canClear && <Button icon={Check} variant="secondary" disabled={clear.isPending} onClick={() => clear.mutate(b.blockerId)}>Cleared</Button>}
          </li>
        ))}
      </ul>
      {clear.isError && <Banner kind="danger" title="The blocker was not cleared"><p>{problemText(clear.error, 'clearing the blocker')}</p></Banner>}
      {adding && <BlockerDialog itemType={itemType} itemId={itemId} people={list.people} actions={list.actions} onClose={() => setAdding(false)} />}
    </Card>
  )
}

function BlockerDialog({ itemType, itemId, people, actions, onClose }: {
  itemType: 'ACTION' | 'CASE'
  itemId: string
  people: readonly { userId: string; displayName: string }[]
  actions: readonly { actionId: string; title: string }[]
  onClose: () => void
}) {
  const [kind, setKind] = useState('')
  const [onActionId, setAction] = useState('')
  const [onUserId, setUser] = useState('')
  const [note, setNote] = useState('')
  const add = useWorkMutation((body: BlockerAddRequest) => addBlocker(body))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    add.mutate({ itemType, itemId, kind, onActionId: kind === 'ACTION' ? onActionId || undefined : undefined, onUserId: kind === 'ACTION' ? undefined : onUserId || undefined, note: note.trim() || undefined },
      { onSuccess: onClose })
  }
  return (
    <Dialog title="What is it waiting on?" icon={Ban} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <SelectField label="Waiting on" value={kind} emptyLabel="Choose one" options={BLOCKER_KINDS.map((k) => ({ value: k.value, label: k.label }))} onChange={setKind} />
        {kind === 'ACTION'
          ? <SelectField label="Which action" value={onActionId} emptyLabel="Choose an action" options={actions.map((a) => ({ value: a.actionId, label: a.title }))} onChange={setAction} />
          : <SelectField label="Who can unstick it" value={onUserId} emptyLabel="Nobody named" options={people.map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setUser} />}
        <Field label="Note" value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} />
        {add.isError && <Banner kind="danger" title="That was not saved"><p>{problemText(add.error, 'recording the blocker')}</p></Banner>}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={Ban} type="submit" disabled={add.isPending || !kind}>{add.isPending ? 'Saving' : 'Save'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
