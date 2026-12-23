import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { queryKeys } from '../../../shared/api/queryKeys'
import { listReviews } from '../../../shared/api/reviewEndpoints'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, ClipboardCheck } from '../../../shared/ui/icons'
import { Field } from '../../../shared/ui/Field'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { reviewGroups } from '../logic/reviewAreas'
import { reviewIcon } from '../logic/reviewIcons'
import { reviewTiles } from '../logic/pictures'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'

/** The reviews this person can open. */
export default function ReviewsScreen() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.analytics(owner, 'reviews'), queryFn: ({ signal }) => listReviews(signal) })
  const [find, setFind] = useState('')
  const onAsk = useAskAboutMark('Reviews')
  const groups = reviewGroups(query.data?.data ?? [], find)
  return (
    <>
      <PageHeader title="Reviews" subtext="Look into an area and act on it" icon={ClipboardCheck} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the reviews" />}
        {query.isError && <Banner kind="warning" title="This could not be loaded"><p>{saveProblem(query.error)}</p></Banner>}
        {query.isSuccess && query.data.data.length === 0 && <Card><p>No review is open to your role.</p></Card>}
        {query.isSuccess && query.data.data.length > 0 && <Field label="Find a review" type="search" value={find} onChange={(e) => setFind(e.target.value)} />}
        {query.isSuccess && query.data.data.length > 0 && groups.length === 0 && <Card><p>No review matches those words.</p></Card>}
        <Picture id="review-tiles" data={reviewTiles(groups)} onAsk={onAsk} headline />
        {groups.map((group) => (
          <section key={group.title} className="page" aria-label={group.title}>
            <h2>{group.title}</h2>
            {group.reviews.map((r) => {
              const Icon = reviewIcon(r.reviewCode)
              return (
                <Card key={r.reviewCode}>
                  <div className="item-row">
                    <div><h3><Icon aria-hidden="true" className="btn__icon" /> {r.title}</h3><p className="muted">{r.subtitle}</p></div>
                    <LinkButton icon={ArrowRight} variant="secondary" to={`/reviews/${r.reviewCode}`}>Open</LinkButton>
                  </div>
                </Card>
              )
            })}
          </section>
        ))}
      </div>
    </>
  )
}
