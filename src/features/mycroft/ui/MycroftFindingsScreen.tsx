import { useState } from 'react'
import { Link } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { TriangleAlert } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { findingTerrain } from '../logic/pictures'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { canAdministerData } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useMycroftActivitySummary, useMycroftFindings, useMycroftRules } from '../hooks/useMycroft'
import { FINDING_SCOPES, SEVERITIES, findingSentence, findingStateView, outcomeText, ruleStateText, severityView } from '../logic/mycroftModel'

const Badge = ({ view }: { view: { label: string; tone: string } }) => <span className={`badge badge--${view.tone}`}>{view.label}</span>

/** Every finding Mycroft holds, whatever its scope, and the monitors that raise them. For the data administrator: a person sees only the findings addressed to them. */
export default function MycroftFindingsScreen() {
  const { user } = useWorkspace()
  const allowed = canAdministerData(user?.permissions ?? [])
  const [scope, setScope] = useState('open')
  const [severity, setSeverity] = useState('')
  const findings = useMycroftFindings(scope, severity)
  const rules = useMycroftRules()
  const summary = useMycroftActivitySummary()
  const onAsk = useAskAboutMark('Mycroft findings')
  if (!allowed) {
    return (
      <>
        <PageHeader title="Mycroft findings" subtext="Findings and monitors" icon={TriangleAlert} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>Mycroft is for data administrators. Your role does not include it.</p></Card></div>
      </>
    )
  }
  const items = findings.data?.data.items ?? []
  return (
    <>
      <PageHeader title="Mycroft findings" subtext="What Mycroft has found, and the monitors that look" icon={TriangleAlert} back />
      <div className="page">
        {summary.data && <Picture id="mycroft-finding-terrain" data={findingTerrain(summary.data.data.findings)} onAsk={onAsk} />}
        <section aria-labelledby="findings-heading" className="page__section">
          <h3 id="findings-heading">Findings</h3>
          <p className="muted">You are seeing every finding as the data administrator. A person sees only the ones addressed to them, inside their own scope. Conditions already present when Mycroft was switched on are kept as &ldquo;There at go-live&rdquo; and nobody is told about them.</p>
          <SelectField label="Show" value={scope} options={FINDING_SCOPES.map((s) => ({ value: s.value, label: s.label }))} onChange={setScope} />
          <SelectField label="Severity" value={severity} options={SEVERITIES.map((s) => ({ value: s.value, label: s.label }))} emptyLabel="Every severity" onChange={setSeverity} />
          {findings.isError && <Banner kind="danger" title="Findings could not be loaded">Try again shortly.</Banner>}
          {findings.data && <p role="status">{findingSentence(items)}</p>}
          {findings.data && items.length === 0 && (
            <Card><MycroftArt pose="searching-together" size={160} /><p>Nothing here. Make a change that breaks a rule, such as a critical work order that stays open, and a finding appears within a minute.</p></Card>
          )}
          {items.length > 0 && (
            <ManagedTable
              tableId="mycroft-findings"
              title="Findings"
              guideOnly
              columns={[
                { key: 'severity', label: 'Severity', dataType: 'TEXT' },
                { key: 'title', label: 'Finding', dataType: 'TEXT' },
                { key: 'rule', label: 'Monitor', dataType: 'TEXT' },
                { key: 'property', label: 'Property', dataType: 'TEXT' },
                { key: 'state', label: 'State', dataType: 'TEXT' },
                { key: 'opened', label: 'Opened', dataType: 'DATE' },
                { key: 'reached', label: 'People reached', dataType: 'NUMBER' },
                { key: 'acknowledged', label: 'Acknowledged', dataType: 'NUMBER' },
              ]}
              rows={items.map((f) => ({
                id: f.finding.id,
                code: f.finding.state,
                severityCode: f.finding.severity,
                severity: severityView(f.finding.severity).label,
                title: f.finding.title,
                rule: f.finding.ruleCode,
                property: f.finding.propertyCode ?? '',
                state: findingStateView(f.finding.state).label,
                opened: f.finding.openedAtUtc,
                reached: f.audienceCount,
                acknowledged: f.acknowledgedCount,
              }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => {
                if (c.key === 'severity') return <Badge view={severityView(String(r.severityCode))} />
                if (c.key === 'state') return <Badge view={findingStateView(String(r.code))} />
                if (c.key === 'title') return <Link to={'/mycroft/findings/' + String(r.id)}>{String(r.title)}</Link>
                return undefined
              }}
            />
          )}
        </section>
        <section aria-labelledby="rules-heading" className="page__section">
          <h3 id="rules-heading">Monitors</h3>
          <p className="muted">Every monitor in the registry. A monitor with an evaluator built is evaluating; the rest are on the plan and say when. Thresholds are starting values and are not tuned.</p>
          {rules.isError && <p role="alert">The monitors could not be loaded.</p>}
          {rules.data && (
            <ManagedTable
              tableId="mycroft-rules"
              title="Monitors"
              guideOnly
              columns={[
                { key: 'ruleCode', label: 'Code', dataType: 'TEXT' },
                { key: 'name', label: 'Monitor', dataType: 'TEXT' },
                { key: 'status', label: 'Status', dataType: 'TEXT' },
                { key: 'open', label: 'Open findings', dataType: 'NUMBER' },
                { key: 'total', label: 'All findings', dataType: 'NUMBER' },
                { key: 'last', label: 'Last evaluated', dataType: 'DATE' },
                { key: 'outcome', label: 'Last result', dataType: 'TEXT' },
                { key: 'limit', label: 'Limits', dataType: 'TEXT' },
              ]}
              rows={rules.data.data.items.map((r) => ({
                id: r.ruleCode,
                code: ruleStateText(r).tone,
                ruleCode: r.ruleCode,
                name: r.ruleName,
                status: ruleStateText(r).text,
                open: r.findingsOpen,
                total: r.findingsTotal,
                last: r.lastEvaluatedAtUtc ?? '',
                outcome: r.evaluating || r.lastOutcome ? outcomeText(r.lastOutcome) : '',
                limit: r.limitation ?? '',
              }))}
              rowKey={(r) => String(r.id)}
              renderCell={(c, r) => {
                if (c.key === 'status') return <Badge view={{ label: String(r.status), tone: String(r.code) }} />
                if (c.key === 'ruleCode') return <Link to={'/mycroft/rules/' + String(r.ruleCode)}>{String(r.ruleCode)}</Link>
                return undefined
              }}
            />
          )}
        </section>
      </div>
    </>
  )
}
