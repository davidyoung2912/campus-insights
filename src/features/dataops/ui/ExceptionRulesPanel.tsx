import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { useExceptionRules, useRuleChange, useRuleRun } from '../hooks/useDataOps'
import { runSummary, thresholdText, triggerText } from '../logic/dataOpsModel'
import { Play, PowerOff, Power } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'

/** The rules that raise exceptions: switch one off or on, run them, and see how many each has raised. A run raises each breach once per rule, property and month. */
export function ExceptionRulesPanel() {
  const rules = useExceptionRules()
  const change = useRuleChange()
  const run = useRuleRun()
  const [message, setMessage] = useState<string | null>(null)
  const fail = (e: unknown) => setMessage(isApiError(e) && e.message ? e.message : 'That did not work. Try again.')
  return (
    <section aria-labelledby="rules-heading" className="page__section">
      <h2 id="rules-heading">Exception rules</h2>
      <p className="muted">Each rule checks every property against a threshold. Thresholds are untuned starting values. They run every hour, and you can run them now. Running the rules never duplicates an exception: a rule raises one per property per month, and dismissing it acknowledges it for that month.</p>
      <Button icon={Play} disabled={run.isPending} onClick={() => { setMessage(null); run.mutate(undefined, { onSuccess: (r) => setMessage(runSummary(r.data)), onError: fail }) }}>{run.isPending ? 'Running' : 'Run rules now'}</Button>
      {message && <Banner kind="info" title={message} />}
      {rules.isError && <p role="alert">Rules could not be loaded.</p>}
      {rules.data && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Exception rules</caption>
            <thead><tr><th scope="col">Rule</th><th scope="col">Raises when</th><th scope="col">Severity</th><th scope="col" className="num">Open</th><th scope="col" className="num">Raised</th><th scope="col">State</th></tr></thead>
            <tbody>
              {rules.data.data.items.map((r) => (
                <tr key={r.ruleCode}>
                  <th scope="row">{r.ruleName}<br /><span className="muted">{r.ruleCode}{r.metricCode ? ` · ${r.metricCode}` : ''}</span></th>
                  <td>{triggerText(r.ruleKindCode)} {thresholdText(r.thresholdValue, r.thresholdUnit)}{r.datasetCode ? ` (${r.datasetCode})` : ''}</td>
                  <td>{r.severityCode}</td>
                  <td className="num">{r.openExceptions}</td>
                  <td className="num">{r.raisedExceptions}</td>
                  <td>
                    <Button icon={r.isEnabled ? PowerOff : Power} variant="secondary" disabled={change.isPending} onClick={() => { setMessage(null); change.mutate({ ruleCode: r.ruleCode, body: { isEnabled: !r.isEnabled } }, { onError: fail }) }}>
                      {r.isEnabled ? `Turn off ${r.ruleCode}` : `Turn on ${r.ruleCode}`}
                    </Button>
                    <span className="muted">{r.isEnabled ? ' On' : ' Off'}</span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      )}
    </section>
  )
}
