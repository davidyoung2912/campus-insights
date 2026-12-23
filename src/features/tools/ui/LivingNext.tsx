import { useQuery } from '@tanstack/react-query'
import { getLivingMe } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowRight } from '../../../shared/ui/icons'
import { livingToolLink } from '../logic/livingLinks'
import { CopyResult } from './CopyResult'
import { useToolHost, type NextStepsProps } from './toolHost'

/** A Campus Living resident's next steps: a link to the page where the thing is done, when their phase has it, and Copy. */
export function LivingNext(props: NextStepsProps) {
  const { owner } = useToolHost()
  // The frame has already loaded this; the key is its own.
  const me = useQuery({ queryKey: queryKeys.living(owner), queryFn: ({ signal }) => getLivingMe(signal) })
  const link = livingToolLink(props.tool.code, me.data?.data.tabs ?? [])
  return (
    <>
      {link && <div><LinkButton to={link.route} icon={ArrowRight} variant="secondary" className="btn--small">Go to {link.label}</LinkButton></div>}
      <CopyResult {...props} />
    </>
  )
}
