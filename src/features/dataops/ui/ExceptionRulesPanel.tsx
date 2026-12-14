import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { useExceptionRules, useRuleChange, useRuleRun } from '../hooks/useDataOps'
import { runSummary, thresholdText, triggerText } from '../logic/dataOpsModel'
import { Play, PowerOff, Power } from '../../../shared/ui/icons'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

/** The rules that raise exceptions: switch one off or on, run them, and see how many each has raised. A run raises each breach once per rule, property and month. */
export function ExceptionRulesPanel() {
  const rules = useExceptionRules()
  const change = useRuleChange()
  const run = useRuleRun()
  const [message, setMessage] = useState<string | null>(null)
  const fail = (e: unknown) => setMessage(isApiError(e) && e.message ? e.message : 'That did not work. Try again.')
  return (
    <section aria-labelledby="rules-heading" className="page__section">
      <h3 id="rules-heading">Exception rules</h3>
      <p className="muted">Each rule checks every property against a threshold. Thresholds are untuned starting values. They run every hour, and you can run them now. Running the rules never duplicates an exception: a rule raises one per property per month, and dismissing it acknowledges it for that month.</p>
      <Button icon={Play} disabled={run.isPending} onClick={() => { setMessage(null); run.mutate(undefined, { onSuccess: (r) => setMessage(runSummary(r.data)), onError: fail }) }}>{run.isPending ? 'Running' : 'Run rules now'}</Button>
      {message && <Banner kind="info" title={message} />}
      {rules.isError && <p role="alert">Rules could not be loaded.</p>}
      {rules.data && (
        <ManagedTable
          tableId="exception-rules"
          exportSpec={{ page: 'ops', widget: 'exception-rules' }}
          title="Exception rules"
          guideOnly
          columns={[
            { key: 'rule', label: 'Rule', dataType: 'TEXT' },
            { key: 'when', label: 'Raises when', dataType: 'TEXT' },
            { key: 'severity', label: 'Severity', dataType: 'TEXT' },
            { key: 'open', label: 'Open', dataType: 'NUMBER' },
            { key: 'raised', label: 'Raised', dataType: 'NUMBER' },
            { key: 'state', label: 'State', dataType: 'TEXT' },
          ]}
          rows={rules.data.data.items.map((r) => ({ id: r.ruleCode, rule: r.ruleName, sub: `${r.ruleCode}${r.metricCode ? ` · ${r.metricCode}` : ''}`, when: `${triggerText(r.ruleKindCode)} ${thresholdText(r.thresholdValue, r.thresholdUnit)}${r.datasetCode ? ` (${r.datasetCode})` : ''}`, severity: r.severityCode, open: r.openExceptions, raised: r.raisedExceptions, state: r.isEnabled ? 'On' : 'Off', enabled: r.isEnabled }))}
          rowKey={(r) => String(r.id)}
          renderCell={(c, r) => (c.key === 'rule' ? <>{String(r.rule)}<br /><span className="muted">{String(r.sub)}</span></> : c.key === 'state' ? (
            <>
              <Button icon={r.enabled ? PowerOff : Power} variant="secondary" disabled={change.isPending} onClick={() => { setMessage(null); change.mutate({ ruleCode: String(r.id), body: { isEnabled: !r.enabled } }, { onError: fail }) }}>
                {r.enabled ? `Turn off ${String(r.id)}` : `Turn on ${String(r.id)}`}
              </Button>
              <span className="muted">{r.enabled ? ' On' : ' Off'}</span>
            </>
          ) : undefined)}
        />
      )}
    </section>
  )
}
