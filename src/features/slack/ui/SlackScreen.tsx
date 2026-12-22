import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { backfillSlack, clearSlackFaults, getSlackWorkspace, pressSlackButton, sendSlackDigests, setSlackFault } from '../../../shared/api/slackEndpoints'
import type { SlackMessage, SlackWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, ExternalLink, MessageSquare, RefreshCw, RotateCcw, Send, Settings, TriangleAlert, UserPlus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { SelectField } from '../../../shared/ui/Field'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useSlackChange } from '../hooks/useSlackChange'
import { cardView, FAULTS, threads } from '../../../shared/slack/card'
import { SlackAccount } from './SlackAccount'

/** The pretend Slack (SIM-03 and 04): your own Slack account, and each card drawn from the stored JSON in our own design. Nothing is sent to Slack. */
export default function SlackScreen() {
  const { owner } = useWorkspace()
  const [channel, setChannel] = useState('')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'workspace', channel), queryFn: ({ signal }) => getSlackWorkspace(channel, signal), refetchInterval: 4000 })
  return (
    <>
      <PageHeader title="Slack (simulated)" subtext="Nothing is sent to Slack" back icon={MessageSquare} />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the simulated workspace" />}
        {query.isError && (
          <Banner kind="danger" title="Could not load the workspace" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
            <p>{isApiError(query.error) && query.error.code === 'notFound' ? 'The simulation is switched off on this server.' : 'Something went wrong. Try again.'}</p>
          </Banner>
        )}
        <SlackAccount />
        {query.data && <Workspace data={query.data.data} onChannel={setChannel} />}
      </div>
    </>
  )
}

function Workspace({ data, onChannel }: { data: SlackWorkspace; onChannel: (name: string) => void }) {
  const backfill = useSlackChange(() => backfillSlack())
  const digest = useSlackChange(() => sendSlackDigests())
  const fault = useSlackChange((code: string) => setSlackFault(code, 1))
  const clear = useSlackChange(() => clearSlackFaults())
  const [actAs, setActAs] = useState('')
  const press = useSlackChange((p: { messageId: string; actionId: string }) => pressSlackButton(p.messageId, p.actionId, actAs || null))
  const onPress = (messageId: string, actionId: string) => press.mutate({ messageId, actionId })
  return (
    <>
      <Banner kind="info" title={data.notice}><p>These are the messages that would have been posted.</p></Banner>
      {data.canSteer && (
        <>
          <div className="work-actions">
            <LinkButton icon={Settings} variant="secondary" to="/me/slack/channels">Channels and health</LinkButton>
            <Button icon={Send} variant="secondary" disabled={backfill.isPending} onClick={() => backfill.mutate(undefined)}>Post current items</Button>
            <Button icon={Send} variant="secondary" disabled={digest.isPending} onClick={() => digest.mutate(undefined)}>Send daily summaries</Button>
          </div>
          <p className="muted" role="status">{backfill.isSuccess ? `${backfill.data.data.cards} cards queued.` : ''}{backfill.isError ? 'The cards were not queued.' : ''}
            {digest.isSuccess ? `${digest.data.data.cards} summaries queued.` : ''}{digest.isError ? 'The summaries were not queued.' : ''}</p>
        </>
      )}
      {data.actAs.length > 0 && (
        <SelectField label="Press buttons as" value={actAs} emptyLabel="Myself" options={data.actAs.map((m) => ({ value: m.userId, label: m.name }))} onChange={setActAs} />
      )}
      <div className="work-actions" role="group" aria-label="Channels">
        {data.channels.map((c) => (
          <button type="button" className="chip" key={c.name} aria-pressed={c.name === data.channel} onClick={() => onChannel(c.name)}>
            <MessageSquare className="btn__icon" aria-hidden="true" />
            #{c.name} ({c.messages})
          </button>
        ))}
      </div>
      <p role="status">
        {press.isSuccess && (press.data.data.status === 200 ? 'Sent. The answer appears in the channel in a few seconds.' : 'The receiver refused it. Nothing was changed.')}
        {press.isError && 'The press was not sent.'}
      </p>
      <Card>
        <h2 className="chart__title">{data.channel ? `#${data.channel}` : 'No channel'}</h2>
        {data.messages.length === 0 ? <p>Nothing has been posted here.</p> : (
          <section className="item-list"><ul>
            {threads(data.messages).map((t) => (
              <li className="item" key={t.message.messageId}>
                <Message message={t.message} busy={press.isPending} onPress={onPress} />
                {t.replies.length > 0 && (
                  <ul className="slack-thread" aria-label="Replies">
                    {t.replies.map((r) => <li key={r.messageId}><Message message={r} busy={press.isPending} onPress={onPress} /></li>)}
                  </ul>
                )}
              </li>
            ))}
          </ul></section>
        )}
      </Card>
      {data.canSteer && (
        <Card>
          <details>
            <summary>Make the next send or press fail</summary>
            <div className="work-actions">
              {FAULTS.map((f) => <Button key={f.code} icon={TriangleAlert} variant="secondary" disabled={fault.isPending} onClick={() => fault.mutate(f.code)}>{f.label}</Button>)}
              <Button icon={RefreshCw} variant="secondary" disabled={clear.isPending || data.faults.length === 0} onClick={() => clear.mutate(undefined)}>Clear</Button>
            </div>
            <p role="status">{data.faults.length === 0 ? 'No fault is set.' : `Set: ${data.faults.map((f) => FAULTS.find((x) => x.code === f.code)?.label ?? f.code).join(', ')}.`}</p>
          </details>
        </Card>
      )}
    </>
  )
}

function Message({ message, busy, onPress }: { message: SlackMessage; busy: boolean; onPress: (messageId: string, actionId: string) => void }) {
  const card = cardView(message.blocks)
  return (
    <>
      <p className="item__title">{card.header || (card.lines.length === 0 ? message.text : '')}</p>
      {card.lines.map((l) => <p key={l.label + l.value}>{l.label && <strong>{l.label}: </strong>}{l.value}</p>)}
      {card.notes.map((n) => <p className="muted" key={n}>{n}</p>)}
      {(message.onlyYou || message.edited) && <p className="muted">{message.onlyYou ? 'Only visible to the person who pressed.' : 'Updated since it was posted.'}</p>}
      <div className="work-actions">
        {card.actions.map((a) => (
          <Button key={a.actionId} icon={a.actionId.endsWith('assign_to_me') ? UserPlus : Check} variant="secondary" disabled={busy} onClick={() => onPress(message.messageId, a.actionId)}>{a.label}</Button>
        ))}
        {card.links.map((l) => <Link className="btn btn--secondary" key={l.to} to={l.to}><ExternalLink className="btn__icon" aria-hidden="true" />{l.label}</Link>)}
      </div>
    </>
  )
}
