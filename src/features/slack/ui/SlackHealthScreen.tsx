import { useState } from 'react'
import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { queryKeys } from '../../../shared/api/queryKeys'
import { addSlackTurnChannel, getSlackHealth, replaySlackMessage, setSlackBinding, setSlackInstalled, setSlackPolicy, setSlackSwitch } from '../../../shared/api/slackEndpoints'
import type { SlackBinding, SlackHealth, SlackPolicy } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { MessageSquare, Power, PowerOff, RotateCcw, Send, Settings } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { isApiError } from '../../../shared/api/errors'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useSlackChange } from '../hooks/useSlackChange'
import { SEVERITY_CHOICES, words } from '../../../shared/slack/card'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { queueBars } from '../logic/pictures'

/** Health, channel bindings and event policies of the simulated integration, for a platform administrator. */
export default function SlackHealthScreen() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'health'), queryFn: ({ signal }) => getSlackHealth(signal), refetchInterval: 4000 })
  return (
    <>
      <PageHeader title="Slack channels and health" subtext="Simulated: nothing is sent to Slack" back icon={Settings} />
      <div className="page">
        {query.isPending && <PageLoading label="Loading Slack health" />}
        {query.isError && (
          <Banner kind="danger" title="Could not load Slack health" action={<Button icon={RotateCcw} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
            <p>Something went wrong. Try again.</p>
          </Banner>
        )}
        {query.data && <Health data={query.data.data} />}
      </div>
    </>
  )
}

function Health({ data }: { data: SlackHealth }) {
  const toggle = useSlackChange((off: boolean) => setSlackSwitch(off))
  const install = useSlackChange((installed: boolean) => setSlackInstalled(installed))
  const replay = useSlackChange((outboxId: string) => replaySlackMessage(outboxId))
  const installed = data.installation?.status === 'INSTALLED'
  const q = data.queue
  const onAsk = useAskAboutMark('Slack posting queue')
  return (
    <>
      {!data.simulated && <Banner kind="warning" title="Slack is off"><p>{data.notice}</p></Banner>}
      <Card>
        <h2 className="chart__title">{data.installation?.workspaceName ?? 'Not installed'}</h2>
        <p>{installed ? 'Installed' : 'Access revoked'}. {data.switchedOff ? 'Posting is switched off.' : 'Posting is on.'}</p>
        <p className="muted">{q.pending} waiting, {q.sent} sent, {q.failed} failed, {q.unconfirmed} with no answer.{q.oldestPendingSeconds != null && ` Oldest wait ${q.oldestPendingSeconds} s.`}{q.lastError && ` Last error: ${q.lastError}.`}</p>
        <Picture id="slack-queue" data={queueBars(q)} onAsk={onAsk} />
        <div className="work-actions">
          <Button icon={data.switchedOff ? Power : PowerOff} variant="secondary" disabled={toggle.isPending} onClick={() => toggle.mutate(!data.switchedOff)}>{data.switchedOff ? 'Switch posting on' : 'Switch posting off'}</Button>
          {data.installation && <Button icon={installed ? PowerOff : Power} variant="secondary" disabled={install.isPending} onClick={() => install.mutate(!installed)}>{installed ? 'Revoke access' : 'Reinstall'}</Button>}
        </div>
        {(toggle.isError || install.isError) && <Banner kind="danger" title="Not changed"><p>The change did not happen. Try again.</p></Banner>}
      </Card>
      {data.problems.length > 0 && (
        <Card>
          <h2 className="chart__title">Problems</h2>
          <section className="item-list">
            <ul>
              {data.problems.map((p) => (
                <li className="item" key={p.outboxId}>
                  <p className="item__title">#{p.channel}: {p.reference}</p>
                  <p className="item__meta"><span>{words(p.status)}</span><span>{p.error}</span><span>{p.attempts} tries</span></p>
                  <div className="work-actions"><Button icon={Send} variant="secondary" disabled={replay.isPending} aria-label={`Send ${p.reference} again`} onClick={() => replay.mutate(p.outboxId)}>Send again</Button></div>
                </li>
              ))}
            </ul>
          </section>
        </Card>
      )}
      <Card>
        <h2 className="chart__title">What is posted</h2>
        <section className="item-list"><ul>{data.policies.map((p) => <PolicyRow key={p.eventCode} policy={p} />)}</ul></section>
      </Card>
      {data.turnProperties && <TurnChannel properties={data.turnProperties} />}
      <Card>
        <h2 className="chart__title">Channels</h2>
        <p className="muted">Only these channels can receive anything.</p>
        <section className="item-list"><ul>{data.bindings.map((b) => <BindingRow key={b.bindingId} binding={b} />)}</ul></section>
      </Card>
    </>
  )
}

function TurnChannel({ properties }: { properties: NonNullable<SlackHealth['turnProperties']> }) {
  const [property, setProperty] = useState('')
  const [ends, setEnds] = useState('')
  const add = useSlackChange(() => addSlackTurnChannel(property, ends))
  return (
    <Card>
      <h2 className="chart__title">Turn season channel</h2>
      <p className="muted">Takes one property's turn events and is archived after the end date.</p>
      <SelectField label="Property" value={property} emptyLabel="Choose a property" options={properties.map((p) => ({ value: p.propertyId, label: p.name }))} onChange={setProperty} />
      <Field label="Ends on" type="date" value={ends} onChange={(e) => setEnds(e.target.value)} />
      <div className="work-actions"><Button icon={MessageSquare} variant="secondary" disabled={add.isPending || !property || !ends} onClick={() => add.mutate(undefined)}>Open channel</Button></div>
      {add.isError && <p role="alert">{isApiError(add.error) ? add.error.message : 'The channel was not opened.'}</p>}
    </Card>
  )
}

function PolicyRow({ policy }: { policy: SlackPolicy }) {
  const save = useSlackChange((next: { enabled: boolean; min: string | null }) => setSlackPolicy(policy.eventCode, next.enabled, next.min))
  return (
    <li className="item">
      <div className="item-row">
        <span>{policy.label}{!policy.enabled && ' (off)'}</span>
        <Button icon={policy.enabled ? PowerOff : Power} variant="secondary" disabled={save.isPending} aria-label={`${policy.enabled ? 'Stop posting' : 'Post'}: ${policy.label}`}
          onClick={() => save.mutate({ enabled: !policy.enabled, min: policy.minSeverity ?? null })}>{policy.enabled ? 'Stop' : 'Post'}</Button>
      </div>
      <SelectField label={`Severity for ${policy.label}`} value={policy.minSeverity ?? ''} emptyLabel="Any severity" options={SEVERITY_CHOICES}
        onChange={(v) => save.mutate({ enabled: policy.enabled, min: v || null })} />
      {save.isError && <p role="alert">Not saved.</p>}
    </li>
  )
}

function BindingRow({ binding }: { binding: SlackBinding }) {
  const save = useSlackChange((next: { status: string; min: string | null; actions: boolean }) => setSlackBinding(binding.bindingId, next.status, next.min, next.actions))
  const on = binding.status === 'ACTIVE'
  const shared = binding.purpose === 'CONNECT'
  return (
    <li className="item">
      {shared && <><p className="item__title">#{binding.channel}</p><p className="muted">Shared with another organisation. <Link to="/me/slack/shared">Change it under Shared channels.</Link></p></>}
      {!shared && <><div className="item-row">
        <span>#{binding.channel}</span>
        <Button icon={on ? PowerOff : Power} variant="secondary" disabled={save.isPending} aria-label={`${on ? 'Turn off' : 'Turn on'} #${binding.channel}`}
          onClick={() => save.mutate({ status: on ? 'OFF' : 'ACTIVE', min: binding.minSeverity ?? null, actions: binding.allowActions })}>{on ? 'Turn off' : 'Turn on'}</Button>
        <Button icon={binding.allowActions ? PowerOff : Power} variant="secondary" disabled={save.isPending} aria-label={`${binding.allowActions ? 'Stop' : 'Allow'} actions in #${binding.channel}`}
          onClick={() => save.mutate({ status: binding.status, min: binding.minSeverity ?? null, actions: !binding.allowActions })}>{binding.allowActions ? 'Stop actions' : 'Allow actions'}</Button>
      </div>
      <p className="item__meta"><span>{words(binding.purpose)}{binding.scope ? ` ${binding.scope}` : ''}</span><span>{on ? 'On' : 'Off'}</span><span>{binding.pending} waiting</span><span>{binding.failed} failed</span></p>
      <SelectField label={`Severity for #${binding.channel}`} value={binding.minSeverity ?? ''} emptyLabel="Any severity" options={SEVERITY_CHOICES}
        onChange={(v) => save.mutate({ status: binding.status, min: v || null, actions: binding.allowActions })} /></>}
      {save.isError && <p role="alert">Not saved.</p>}
    </li>
  )
}
