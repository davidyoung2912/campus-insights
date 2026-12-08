import { RelatedPages } from '../../../shared/property/RelatedPages'
import { Scale, ShieldCheck } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'

/**
 * The legal obligation register: dates, owners and statuses only (no document content, no legal advice), in one composite call. A vehicle appears only for people granted that vehicle, and the
 * page takes no scope filters, so it does not wait for the context bar. An obligation counts only with its evidence; the basis is printed in the briefing widget.
 */
export default function LegalScreen() {
  const result = useDashboard('legal', {}, true)
  return (
    <>
      <PageHeader title="Legal" subtext="Obligations and evidence" icon={Scale} />
      <div className="page">
        <DashboardBody exportPage="legal" result={result} label="the legal obligation register" />
        <RelatedPages pages={[{ to: '/reviews/risk', label: 'Risk and insurance', icon: ShieldCheck, permission: 'RISK.READ' }]} />
      </div>
    </>
  )
}
