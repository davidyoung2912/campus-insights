import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { queryKeys } from '../../../shared/api/queryKeys'
import { completeSlackLink, consentSlack, getSlackLink, removeSlackLink, startSlackLink } from '../../../shared/api/slackEndpoints'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, Link2, X } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useSlackChange } from '../hooks/useSlackChange'

/** Connecting your own account (SLK-010). The consent step stands in for Slack's own screen. */
export function SlackAccount() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'link'), queryFn: ({ signal }) => getSlackLink(signal) })
  const [asking, setAsking] = useState<{ state: string; workspaceName: string } | null>(null)
  const start = useSlackChange(async () => setAsking((await startSlackLink()).data))
  const allow = useSlackChange(async (state: string) => {
    const { code } = (await consentSlack(state)).data
    await completeSlackLink(state, code)
    setAsking(null)
  })
  const remove = useSlackChange(() => removeSlackLink())
  const link = query.data?.data
  if (!link) return query.isError ? <p className="muted">Your Slack account cannot be shown.</p> : null
  return (
    <Card>
      <h2 className="chart__title">Your Slack account</h2>
      {asking ? (
        <>
          <p><strong>Simulated consent.</strong> Allow Campus One to know that your account in {asking.workspaceName} is you? Your messages are not read.</p>
          <div className="work-actions">
            <Button icon={Check} variant="primary" disabled={allow.isPending} onClick={() => allow.mutate(asking.state)}>Allow</Button>
            <Button icon={X} variant="secondary" onClick={() => setAsking(null)}>Cancel</Button>
          </div>
        </>
      ) : (
        <>
          <p>{link.linked ? `Connected to ${link.workspaceName}. Buttons you press act as you.` : 'Not connected. Connect to act on cards from Slack.'}</p>
          <div className="work-actions">
            {link.linked
              ? <Button icon={X} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(undefined)}>Disconnect</Button>
              : <Button icon={Link2} variant="primary" disabled={start.isPending} onClick={() => start.mutate(undefined)}>Connect Slack</Button>}
          </div>
        </>
      )}
      {(start.isError || allow.isError || remove.isError) && <p role="alert">That did not work. Start again.</p>}
    </Card>
  )
}
