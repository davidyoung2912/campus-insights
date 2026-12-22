import { ResidentNotices } from '../../../shared/coordination/ui/ResidentNotices'
import { Megaphone } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

export default function ResidentNoticesScreen() {
  return (
    <>
      <PageHeader title="Resident notices" subtext="Written from required parts, approved by a second person" icon={Megaphone} back />
      <div className="page"><ResidentNotices base="/resident-notices" /></div>
    </>
  )
}
