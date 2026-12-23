import { LinkButton } from '../../../shared/ui/Button'
import { ArrowRight } from '../../../shared/ui/icons'
import { TEAM_TOOL_LINKS } from '../logic/teamLinks'
import { CopyResult } from './CopyResult'
import type { NextStepsProps } from './toolHost'

/** A roommate's or team member's next steps: a link to the page where the thing is done, and Copy. */
export function TeamNext(props: NextStepsProps) {
  const link = TEAM_TOOL_LINKS[props.tool.code]
  return (
    <>
      {link && <div><LinkButton to={link.route} icon={ArrowRight} variant="secondary" className="btn--small">Go to {link.label}</LinkButton></div>}
      <CopyResult {...props} />
    </>
  )
}
