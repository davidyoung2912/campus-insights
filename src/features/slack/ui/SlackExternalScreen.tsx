import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { approveSlackExternal, getSlackExternal, proposeSlackExternal, revokeSlackExternal } from '../../../shared/api/slackEndpoints'
import type { SlackExternal, SlackExternalShare } from '../../../shared/api/types'
import { words } from '../../../shared/slack/card'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, MessageSquare, PowerOff, RotateCcw, Send } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useSlackChange } from '../hooks/useSlackChange'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { shareRail } from '../logic/pictures'

const SCOPES = [
  { value: 'NOTICE', label: 'A notice only: that there is an update' },
  { value: 'TEXT', label: 'The notice and the published words' },
]

/** Channels shared with a vendor or a university partner: ask, approve and end (SL5). */
export default function SlackExternalScreen() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'external'), queryFn: ({ signal }) => getSlackExternal(signal) })
  return (
    <>
      <PageHeader title="Shared Slack channels" subtext="Simulated: nothing is sent to Slack" back icon={MessageSquare} />
      <div className="page">
        {query.isPending && <PageLoading label="Loading shared channels" />}
        {query.isError && (
          <Banner kind="danger" title="Could not load shared channels" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
            <p>Something went wrong. Try again.</p>
          </Banner>
        )}
        {query.data && <External data={query.data.data} />}
      </div>
    </>
  )
}

function External({ data }: { data: SlackExternal }) {
  const onAsk = useAskAboutMark('Shared channels')
  return (
    <>
      <Banner kind="info" title="Outside organisations"><p>{data.notice}</p></Banner>
      <Card>
        <h2 className="chart__title">Shared channels</h2>
        <Picture id="slack-shares" data={shareRail(data.shares)} onAsk={onAsk} />
        {data.shares.length === 0 ? <p>No channel is shared.</p> : (
          <section className="item-list"><ul>{data.shares.map((s) => <Share key={s.shareId} share={s} />)}</ul></section>
        )}
      </Card>
      {data.canPropose && <Propose data={data} />}
    </>
  )
}

function Share({ share }: { share: SlackExternalShare }) {
  const approve = useSlackChange(() => approveSlackExternal(share.shareId))
  const revoke = useSlackChange(() => revokeSlackExternal(share.shareId))
  const failed = approve.error ?? revoke.error
  return (
    <li className="item">
      <p className="item__title">{share.organisation}: #{share.channel}</p>
      <p className="item__meta">
        <span>{share.status === 'PROPOSED' ? 'Waiting for approval' : words(share.status)}</span>
        <span>{share.scope === 'TEXT' ? 'Published words included' : 'Notice only'}</span>
        <span>Ends {share.expiresOn}</span>
        <span>Asked by {share.requestedBy}</span>
        {share.decidedBy && <span>Approved by {share.decidedBy}</span>}
        {share.revokedBy && <span>Ended by {share.revokedBy}</span>}
      </p>
      {(share.canApprove || share.canRevoke) && (
        <div className="work-actions">
          {share.canApprove && <Button icon={Check} disabled={approve.isPending} aria-label={`Approve #${share.channel}`} onClick={() => approve.mutate(undefined)}>Approve</Button>}
          {share.canRevoke && <Button icon={PowerOff} variant="secondary" disabled={revoke.isPending} aria-label={`End #${share.channel}`} onClick={() => revoke.mutate(undefined)}>End</Button>}
        </div>
      )}
      {failed && <p role="alert" className="field__error">{isApiError(failed) ? failed.message : 'Nothing was changed.'}</p>}
    </li>
  )
}

function Propose({ data }: { data: SlackExternal }) {
  const [organisation, setOrganisation] = useState('')
  const [scope, setScope] = useState('NOTICE')
  const [ends, setEnds] = useState('')
  const add = useSlackChange(() => proposeSlackExternal(organisation, scope, ends))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    add.mutate(undefined, { onSuccess: () => { setOrganisation(''); setEnds('') } })
  }
  return (
    <Card>
      <h2 className="chart__title">Ask for a shared channel</h2>
      <p className="muted">Somebody else approves it before anything is posted.</p>
      <form onSubmit={submit}>
        <SelectField label="Organisation" value={organisation} emptyLabel="Choose an organisation" options={data.organisations.map((o) => ({ value: o.organisationId, label: o.name }))} onChange={setOrganisation} />
        <SelectField label="What may be posted" value={scope} options={SCOPES} onChange={setScope} />
        <Field label="Ends on" type="date" max={data.latestEnd} value={ends} onChange={(e) => setEnds(e.target.value)} />
        <div className="work-actions"><Button icon={Send} type="submit" disabled={add.isPending || !organisation || !ends}>Ask for approval</Button></div>
        {add.isError && <p role="alert" className="field__error">{isApiError(add.error) ? add.error.message : 'It was not asked.'}</p>}
      </form>
    </Card>
  )
}
