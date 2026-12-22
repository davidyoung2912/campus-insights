import { type FormEvent, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { backfillSlack, clearSlackFaults, closeSlackView, getSlackWorkspace, openSlackHome, pressSlackButton, runSlackCommand, runSlackShortcut, saySlack, sendSlackDigests, setSlackFault, submitSlackView } from '../../../shared/api/slackEndpoints'
import type { SlackMessage, SlackWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, ExternalLink, House, MessageSquare, RefreshCw, RotateCcw, Send, Settings, TriangleAlert, UserPlus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Field, SelectField } from '../../../shared/ui/Field'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useSlackChange } from '../hooks/useSlackChange'
import { cardView, FAULTS, homeView, modalView, previewLines, SHORTCUTS, threads } from '../../../shared/slack/card'
import { SlackAccount } from './SlackAccount'
import { SlackModal } from './SlackModal'

/** The pretend Slack (SIM-03 and 04): your own Slack account, and each card drawn from the stored JSON in our own design. Nothing is sent to Slack. */
export default function SlackScreen() {
  const { owner } = useWorkspace()
  const [channel, setChannel] = useState('')
  const [actAs, setActAs] = useState('')
  const [viewAs, setViewAs] = useState('')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'workspace', channel, actAs, viewAs), queryFn: ({ signal }) => getSlackWorkspace(channel, actAs, viewAs, signal), refetchInterval: 4000 })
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
        {!viewAs && <SlackAccount />}
        {query.data && <Workspace data={query.data.data} onChannel={setChannel} actAs={actAs} onActAs={setActAs} viewAs={viewAs} onViewAs={setViewAs} />}
      </div>
    </>
  )
}

function Workspace({ data, onChannel, actAs, onActAs, viewAs, onViewAs }: { data: SlackWorkspace; onChannel: (name: string) => void; actAs: string; onActAs: (userId: string) => void; viewAs: string; onViewAs: (shareId: string) => void }) {
  const { user } = useWorkspace()
  const canApprove = user?.permissions.includes('COMMS.EXTERNAL_APPROVE') ?? false
  const outside = viewAs !== ''
  const shared = data.channels.find((c) => c.name === data.channel)?.sharedWith
  const backfill = useSlackChange(() => backfillSlack())
  const digest = useSlackChange(() => sendSlackDigests())
  const fault = useSlackChange((code: string) => setSlackFault(code, 1))
  const clear = useSlackChange(() => clearSlackFaults())
  const [showHome, setShowHome] = useState(false)
  const home = useSlackChange(() => openSlackHome(actAs || null))
  const shortcut = useSlackChange((s: { messageId: string; callbackId: string }) => runSlackShortcut(s.messageId, s.callbackId, actAs || null))
  const [errors, setErrors] = useState<Record<string, string>>({})
  const submit = useSlackChange(async (values: Record<string, string>) => {
    const answer = await submitSlackView(values, actAs || null)
    setErrors(answer.data.errors)
    return answer
  })
  const close = useSlackChange(() => { setErrors({}); return closeSlackView(actAs || null) })
  const modal = data.modal ? modalView(data.modal) : null
  const onShortcut = (messageId: string, callbackId: string) => shortcut.mutate({ messageId, callbackId })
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
      {canApprove && !data.canSteer && !outside && (
        <div className="work-actions"><LinkButton icon={MessageSquare} variant="secondary" to="/me/slack/shared">Shared channels</LinkButton></div>
      )}
      {(data.viewAs?.length ?? 0) > 0 && (
        <SelectField label="See the workspace as" value={viewAs} emptyLabel="Campus One staff" options={(data.viewAs ?? []).map((o) => ({ value: o.userId, label: o.name }))} onChange={onViewAs} />
      )}
      {outside && <Banner kind="warning" title="Seen from outside"><p>This is all the other organisation can see: the channel shared with it.</p></Banner>}
      {data.actAs.length > 0 && !outside && (
        <SelectField label="Press buttons as" value={actAs} emptyLabel="Myself" options={data.actAs.map((m) => ({ value: m.userId, label: m.name }))} onChange={onActAs} />
      )}
      <div className="work-actions" role="group" aria-label="Channels">
        {!outside && <button type="button" className="chip" aria-pressed={showHome} onClick={() => { setShowHome(!showHome); if (!showHome) home.mutate(undefined) }}>
          <House className="btn__icon" aria-hidden="true" />
          App Home
        </button>}
        {data.channels.map((c) => (
          <button type="button" className="chip" key={c.name} aria-pressed={!showHome && c.name === data.channel} onClick={() => { setShowHome(false); onChannel(c.name) }}>
            <MessageSquare className="btn__icon" aria-hidden="true" />
            #{c.name} ({c.messages})
          </button>
        ))}
      </div>
      <p role="status">
        {press.isSuccess && (press.data.data.status === 200 ? 'Sent. The answer appears in the channel in a few seconds.' : 'The receiver refused it. Nothing was changed.')}
        {press.isError && 'The press was not sent.'}
        {shortcut.isError && 'The shortcut was not sent.'}
        {(submit.isError || close.isError) && 'The form was not sent.'}
        {home.isError && 'App Home was not opened.'}
      </p>
      {showHome && !outside && <AppHome view={data.home} />}
      {(!showHome || outside) && <Card>
        <h2 className="chart__title">{data.channel ? `#${data.channel}` : 'No channel'}</h2>
        {shared && <p className="muted">Shared with {shared}. Only published updates are posted here, and nothing written here is read by Campus One.</p>}
        {data.messages.length === 0 ? <p>Nothing has been posted here.</p> : (
          <section className="item-list"><ul>
            {threads(data.messages).map((t) => (
              <li className="item" key={t.message.messageId}>
                <Message readOnly={outside} message={t.message} busy={press.isPending || shortcut.isPending} onPress={onPress} onShortcut={onShortcut} />
                {t.replies.length > 0 && (
                  <ul className="slack-thread" aria-label="Replies">
                    {t.replies.map((r) => <li key={r.messageId}><Message readOnly={outside} message={r} busy={press.isPending || shortcut.isPending} onPress={onPress} onShortcut={onShortcut} /></li>)}
                  </ul>
                )}
              </li>
            ))}
          </ul></section>
        )}
        {!outside && data.channel && data.channel !== 'direct-messages' && <Composer channel={data.channel} actAs={actAs} />}
      </Card>}
      {modal && <SlackModal key={data.modal} view={modal} errors={errors} busy={submit.isPending} onSubmit={(v) => submit.mutate(v)} onClose={() => close.mutate(undefined)} />}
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

/** What a member types: a message, or a command when it starts with /campus. */
function Composer({ channel, actAs }: { channel: string; actAs: string }) {
  const [text, setText] = useState('')
  const send = useSlackChange((typed: string) => (/^\/campus(\s|$)/i.test(typed) ? runSlackCommand : saySlack)(channel, typed, actAs || null))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (text.trim()) send.mutate(text.trim(), { onSuccess: () => setText('') })
  }
  return (
    <form onSubmit={submit}>
      <Field label="Message or command" hint="Try /campus help" value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
      <div className="work-actions"><Button icon={Send} type="submit" disabled={send.isPending || !text.trim()}>Send</Button></div>
      <p role="status">{send.isSuccess && send.data.data.status !== 200 ? 'The receiver refused it. Nothing was changed.' : ''}{send.isError ? 'It was not sent.' : ''}</p>
    </form>
  )
}

function Lines({ lines }: { lines: ReturnType<typeof cardView>['lines'] }) {
  return (
    <>
      {lines.map((l, i) => (
        <p key={i}>
          {l.label && <strong>{l.label}: </strong>}{l.value}
          {l.links?.map((k) => <span key={k.to}> <Link to={k.to}>{k.label}</Link></span>)}
        </p>
      ))}
    </>
  )
}

/** App Home as the worker last published it. */
function AppHome({ view }: { view?: string | null }) {
  const home = view ? homeView(view) : null
  return (
    <Card>
      <h2 className="chart__title">{home?.header || 'App Home'}</h2>
      {!home && <p role="status">Opening. It appears in a few seconds.</p>}
      {home && <Lines lines={home.lines} />}
      {home?.notes.map((n) => <p className="muted" key={n}>{n}</p>)}
    </Card>
  )
}

function Message({ message, busy, readOnly, onPress, onShortcut }: {
  readOnly: boolean
  message: SlackMessage
  busy: boolean
  onPress: (messageId: string, actionId: string) => void
  onShortcut: (messageId: string, callbackId: string) => void
}) {
  const card = cardView(message.blocks)
  return (
    <>
      {message.author && <p className="muted">{message.author}</p>}
      <p className="item__title">{card.header || (card.lines.length === 0 ? message.text : '')}</p>
      <Lines lines={card.lines} />
      {message.preview && previewLines(message.preview).map((l) => <p className="muted" key={l}>Preview: {l}</p>)}
      {card.notes.map((n) => <p className="muted" key={n}>{n}</p>)}
      {(message.onlyYou || message.edited) && <p className="muted">{message.onlyYou ? 'Only visible to the person who asked.' : 'Updated since it was posted.'}</p>}
      {!readOnly && <div className="work-actions">
        {card.actions.map((a) => (
          <Button key={a.actionId} icon={a.actionId.endsWith('assign_to_me') ? UserPlus : Check} variant="secondary" disabled={busy} onClick={() => onPress(message.messageId, a.actionId)}>{a.label}</Button>
        ))}
        {card.links.map((l) => <Link className="btn btn--secondary" key={l.to} to={l.to}><ExternalLink className="btn__icon" aria-hidden="true" />{l.label}</Link>)}
      </div>}
      {!readOnly && <details>
        <summary>Shortcuts</summary>
        <div className="work-actions">
          {SHORTCUTS.map((s) => <Button key={s.id} icon={s.id === 'add_to_campus_one' ? MessageSquare : s.id === 'make_follow_up' ? Check : TriangleAlert} variant="secondary" disabled={busy} onClick={() => onShortcut(message.messageId, s.id)}>{s.label}</Button>)}
        </div>
      </details>}
    </>
  )
}
