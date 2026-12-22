import { OwnerShared } from './OwnerShared'
import { PiggyBank } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'

/**
 * Ownership reporting: capital contributed and distributions to date, in one composite call. A vehicle appears only for people granted that vehicle, and the page takes no scope filters, so it
 * does not wait for the context bar. The basis (latest snapshot, never added across currencies, realised distributions only) is printed in the briefing widget.
 */
export default function InvestorScreen() {
  const result = useDashboard('investor', {}, true)
  return (
    <>
      <PageHeader title="Ownership" subtext="Capital and distributions" icon={PiggyBank} />
      <div className="page">
        <OwnerShared />
        <DashboardBody exportPage="investor" result={result} label="ownership reporting" />
      </div>
    </>
  )
}
