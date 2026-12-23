import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { isApiError } from '../../../shared/api/errors'
import type { FamilyScopeData, FamilyShareTopicData } from '../../../shared/api/types'
import { authProvider } from '../../../shared/auth/instance'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Ban, ListChecks, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { accessSpanPicture, scopeTilesPicture } from '../domain/familySharedPictures'
import { accessEndsText, type SharingView } from '../domain/familySharing'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilySharing, useLeaveFamilySharing } from '../hooks/useFamilySharing'

function Topics({ items, empty }: { items: readonly FamilyShareTopicData[]; empty: string }) {
  if (items.length === 0) return <p>{empty}</p>
  return <ul>{items.map((t) => <li key={t.code}><strong>{t.label}.</strong> {t.explanation}</li>)}</ul>
}

function Invitation({ d }: { d: FamilyScopeData }) {
  return (
    <Card labelledBy="family-inv-h">
      <h2 id="family-inv-h">Your access</h2>
      <dl>
        <dt>Role</dt><dd>{d.relationshipName}</dd>
        {d.propertyName && <><dt>Property</dt><dd>{d.propertyName}</dd></>}
        <dt>How it was given</dt><dd>{d.source}, {formatDay(d.sinceUtc.slice(0, 10))}</dd>
        {d.purpose && <><dt>Why</dt><dd>{d.purpose}</dd></>}
        <dt>How long</dt><dd>{accessEndsText(d)}</dd>
      </dl>
      <p className="muted">A new invitation is accepted into your own account with a code shown on the invitation page. Nothing is emailed or texted.</p>
    </Card>
  )
}

function Scope({ d }: { d: FamilyScopeData }) {
  return (
    <>
      <Card labelledBy="family-scope-h">
        <h2 id="family-scope-h">Shared with you</h2>
        <Topics items={d.shared} empty="Nothing private is shared with you at the moment." />
        <p>{accessEndsText(d)}</p>
        <p className="muted">{d.note}</p>
      </Card>
      <Card labelledBy="family-not-h">
        <h2 id="family-not-h">Not shared</h2>
        <Topics items={d.notShared} empty="Everything that can be shared with your role is shared." />
        <h3>Never shared</h3>
        <ul>{d.never.map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
    </>
  )
}

function End({ relationshipId }: { relationshipId: string | undefined }) {
  const leave = useLeaveFamilySharing(relationshipId)
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [asking, setAsking] = useState(false)
  // The server ends every session of the account, so this device signs out and forgets what it had read.
  const end = () => leave.mutate(undefined, {
    onSuccess: async () => {
      await authProvider.signOut()
      queryClient.clear()
      void navigate(PRODUCTS.family.signInPath)
    },
    onSettled: () => setAsking(false),
  })
  return (
    <Card labelledBy="family-end-h">
      <h2 id="family-end-h">End your access</h2>
      <p>You can stop helping at any time. You are signed out, what was shared is closed to you, and the resident would need to invite you again. A record of the access is kept.</p>
      {leave.error && <Banner kind="warning" title="Not ended"><p>{isApiError(leave.error) ? leave.error.message : 'That did not go through. Nothing was changed.'}</p></Banner>}
      <div className="row"><Button icon={Ban} variant="secondary" onClick={() => setAsking(true)}>End my access</Button></div>
      {asking && (
        <Dialog title="End your access?" icon={Ban} onClose={() => setAsking(false)} compact>
          <p>This cannot be undone from here.</p>
          <div className="row">
            <Button icon={Ban} disabled={leave.isPending} onClick={end}>End access</Button>
            <Button icon={X} variant="secondary" onClick={() => setAsking(false)}>Keep it</Button>
          </div>
        </Dialog>
      )}
    </Card>
  )
}

/** The Access pages of a family supporter and a move-in delegate (FAM6). */
export function FamilySharingPage({ view }: { view: SharingView }) {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  const query = useFamilySharing(relationshipId)
  const ask = useHelpAboutPictures()
  const d = query.data
  if (!d) {
    if (query.isPending) return <Skeleton height="8rem" />
    return (
      <Banner kind="warning" title="Your access could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>{isApiError(query.error) && query.error.code === 'forbidden' ? 'You have no open access from a resident.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  }
  const span = <Picture id="family-access-span" data={accessSpanPicture(d)} points={[]} onAsk={ask} />
  // The invitation page shows what the role shares and leaves out, as the invitation itself did.
  const tiles = <Picture id="family-access-tiles" data={scopeTilesPicture(d)} points={[]} onAsk={ask} />
  if (view === 'invitation') return <>{tiles}<Invitation d={d} /></>
  if (view === 'scope') return <>{span}{tiles}<Scope d={d} /></>
  if (view === 'end') return <>{span}<End relationshipId={relationshipId} /></>
  return <>{span}<Scope d={d} /><End relationshipId={relationshipId} /></>
}
