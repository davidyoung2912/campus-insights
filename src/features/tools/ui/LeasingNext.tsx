import { LinkButton } from '../../../shared/ui/Button'
import { ArrowRight } from '../../../shared/ui/icons'
import { LEASING_TOOL_LINKS } from '../logic/leasingLinks'
import { CopyResult } from './CopyResult'
import type { NextStepsProps } from './toolHost'

/** A visitor's or prospect's next steps: a link to the page where the thing is done, and Copy. */
export function LeasingNext(props: NextStepsProps) {
  const link = LEASING_TOOL_LINKS[props.tool.code]
  return (
    <>
      {link && <div><LinkButton to={link.route} icon={ArrowRight} variant="secondary" className="btn--small">Go to {link.label}</LinkButton></div>}
      <CopyResult {...props} />
    </>
  )
}
