import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { listSavedViews } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { addToPageCollection, createPageCollection, getViewShares, listPageCollections, removeFromPageCollection, removePageCollection, setViewShares } from '../../../shared/api/teamworkEndpoints'
import { listShareRecipients } from '../../../shared/api/expansionEndpoints'
import type { PageCollectionList, SavedView } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FolderOpen, Plus, Share2, Trash2, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { COLLECTION_PAGES, TEAM_ROLES, roleLabel } from '../logic/collectionPages'

/** Named sets of pages for a topic, shared with a role, and who may see each of your saved views. Only links are shared, never data. */
export default function CollectionsScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const list = useQuery({ queryKey: queryKeys.team(owner, 'collections'), queryFn: ({ signal }) => listPageCollections(signal) })
  const [title, setTitle] = useState('')
  const [role, setRole] = useState('')
  const change = useMutation({
    mutationFn: (run: () => Promise<unknown>) => run(),
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.team(owner) }),
  })
  const items: PageCollectionList['items'] = list.data?.data.items ?? []
  return (
    <>
      <PageHeader title="Collections" subtext="Pages gathered for a topic, and shared views" icon={FolderOpen} back />
      <div className="page">
        {(list.isError || change.isError) && <Banner kind="danger" title="Something went wrong"><p>{saveProblem(list.error ?? change.error)}</p></Banner>}
        {items.map((c) => (
          <Card key={c.collectionId}>
            <h2>{c.title}</h2>
            <p className="item__meta">{c.ownerName}{c.teamRoleCode ? ` · shared with ${roleLabel(c.teamRoleCode)}` : ' · only you'}</p>
            <ul className="plain">
              {c.items.map((i) => (
                <li key={i.itemId} className="work-actions">
                  <Link to={i.route}>{i.title}</Link>
                  <Button icon={X} variant="tertiary" onClick={() => change.mutate(() => removeFromPageCollection(c.collectionId, i.itemId))}>Remove {i.title}</Button>
                </li>
              ))}
            </ul>
            <SelectField label={`Add a page to ${c.title}`} value="" emptyLabel="Choose a page" options={COLLECTION_PAGES.map((p) => ({ value: p.route, label: p.title }))}
              onChange={(route) => { const page = COLLECTION_PAGES.find((p) => p.route === route); if (page) change.mutate(() => addToPageCollection(c.collectionId, page.title, page.route)) }} />
            {c.isOwner && <Button icon={Trash2} variant="secondary" onClick={() => change.mutate(() => removePageCollection(c.collectionId))}>Delete {c.title}</Button>}
          </Card>
        ))}
        <Card labelledBy="new-collection-h">
          <h2 id="new-collection-h">New collection</h2>
          <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); if (title.trim()) change.mutate(() => createPageCollection(title.trim(), role || undefined), { onSuccess: () => setTitle('') }) }}>
            <Field label="Name" maxLength={120} value={title} onChange={(e) => setTitle(e.target.value)} />
            <SelectField label="Share with" value={role} emptyLabel="Only me" options={TEAM_ROLES} onChange={setRole} />
            <Button icon={Plus} type="submit" disabled={change.isPending || !title.trim()}>Create collection</Button>
          </form>
        </Card>
        <ViewSharing />
      </div>
    </>
  )
}

function ViewSharing() {
  const { owner, user } = useWorkspace()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const views = useQuery({ queryKey: queryKeys.reports(owner, 'views'), queryFn: ({ signal }) => listSavedViews(undefined, signal), enabled: allowed })
  const mine = (views.data?.data.items ?? []).filter((v) => v.isOwner)
  if (!allowed || mine.length === 0) return null
  return (
    <Card labelledBy="view-share-h">
      <h2 id="view-share-h">Share your saved views</h2>
      <p className="muted">The people you choose open the same filters and see only what their own access allows.</p>
      {mine.map((v) => <ViewShareRow key={v.savedViewId} view={v} />)}
    </Card>
  )
}

function ViewShareRow({ view }: { view: SavedView }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const [open, setOpen] = useState(false)
  const key = queryKeys.team(owner, 'view-shares', { id: view.savedViewId })
  const shares = useQuery({ queryKey: key, queryFn: ({ signal }) => getViewShares(view.savedViewId, signal), enabled: open })
  const people = useQuery({ queryKey: queryKeys.team(owner, 'recipients'), queryFn: ({ signal }) => listShareRecipients(undefined, signal), enabled: open })
  const save = useMutation({ mutationFn: (next: { userIds: string[]; roleCodes: string[] }) => setViewShares(view.savedViewId, next), onSuccess: () => client.invalidateQueries({ queryKey: key }) })
  const now = shares.data?.data ?? { userIds: [], roleCodes: [] }
  const name = (id: string) => people.data?.data.find((p) => p.userId === id)?.displayName ?? 'A colleague'
  return (
    <section>
      <Button icon={Share2} variant="secondary" aria-expanded={open} onClick={() => setOpen(!open)}>{view.viewName}</Button>
      {open && (
        <>
          <ul className="plain">
            {now.roleCodes.map((r) => <li key={r} className="work-actions">{roleLabel(r)}<Button icon={X} variant="tertiary" onClick={() => save.mutate({ ...now, roleCodes: now.roleCodes.filter((x) => x !== r) })}>Stop sharing with {roleLabel(r)}</Button></li>)}
            {now.userIds.map((id) => <li key={id} className="work-actions">{name(id)}<Button icon={X} variant="tertiary" onClick={() => save.mutate({ ...now, userIds: now.userIds.filter((x) => x !== id) })}>Stop sharing with {name(id)}</Button></li>)}
          </ul>
          <SelectField label="Add a role" value="" emptyLabel="Choose a role" options={TEAM_ROLES} onChange={(r) => { if (r && !now.roleCodes.includes(r)) save.mutate({ ...now, roleCodes: [...now.roleCodes, r] }) }} />
          <SelectField label="Add a person" value="" emptyLabel="Choose a person" options={(people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={(id) => { if (id && !now.userIds.includes(id)) save.mutate({ ...now, userIds: [...now.userIds, id] }) }} />
          {save.isError && <Banner kind="danger" title="Not saved"><p>{saveProblem(save.error)}</p></Banner>}
        </>
      )}
    </section>
  )
}
