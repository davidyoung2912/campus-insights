import type { ComponentType } from 'react'
import { Card } from './Card'
import { PageHeader } from './PageHeader'

/** A tab landing page whose content arrives in a later phase. It says what is coming and where, so the tab is never an empty promise. */
export function ComingSoon({ title, subtext, icon, phase, children }: { title: string; subtext: string; icon: ComponentType<{ 'aria-hidden'?: boolean | 'true' | 'false'; className?: string }>; phase: string; children?: React.ReactNode }) {
  return (
    <>
      <PageHeader title={title} subtext={subtext} icon={icon} />
      <div className="page">
        <Card info>
          <h2>Coming in {phase}</h2>
          <p>This area is part of the plan and is not built yet. The frame around it (navigation, view filters, help) already works.</p>
          {children}
        </Card>
      </div>
    </>
  )
}
