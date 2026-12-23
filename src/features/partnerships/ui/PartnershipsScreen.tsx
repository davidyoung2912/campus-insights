import { contextSummary } from '../../../shared/context/contextModel'
import { Handshake } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { PartnerWork } from './PartnerWork'
import { ConnectPackages } from './ConnectPackages'
import { ConnectObligationsStaff } from './ConnectObligationsStaff'
import { ConnectRelayStaff } from './ConnectRelayStaff'
import { ConnectAuditStaff } from './ConnectAuditStaff'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { deliveryGauges, obligationDial } from '../logic/pictures'
import { tableRows } from '../../../domain/pictures'

/**
 * University partnerships: obligation completion and what is overdue, in one composite call. An agreement appears only for people granted that agreement; the basis (an obligation needs its
 * evidence to count) is printed in the briefing widget.
 */
export default function PartnershipsScreen() {
  const { filters, selection } = useWorkspace()
  const result = useDashboard('partnerships')
  const base = 'Obligations and evidence'
  const onAsk = useAskAboutMark('Partners')
  return (
    <>
      <PageHeader title="Partners" subtext={selection && filters ? `${base} · ${contextSummary(selection, filters)}` : base} icon={Handshake} />
      <div className="page">
        <Picture id="partner-obligations" data={obligationDial(tableRows(result.query.data?.data, 'open-obligations'))} onAsk={onAsk} />
        <Picture id="partner-delivery" data={deliveryGauges(tableRows(result.query.data?.data, 'partnership-agreements'))} onAsk={onAsk} />
        <DashboardBody exportPage="partnerships" result={result} label="the partnerships workspace" />
        <ScenarioSwitcher area="partnerships" />
        <PartnerWork />
        <ConnectPackages />
        <ConnectObligationsStaff />
        <ConnectRelayStaff />
        <ConnectAuditStaff />
      </div>
    </>
  )
}
