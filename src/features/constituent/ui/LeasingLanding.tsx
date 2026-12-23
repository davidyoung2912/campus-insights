import { useEffect } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { amenityTilesPicture } from '../domain/leasingSupporterPictures'
import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { getLeasingLandingPage } from '../../../shared/api/leasingPublicEndpoints'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, CalendarPlus, MessageCircleQuestion, Search } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { StandaloneTools } from '../../../shared/tools/ToolsButtons'
import { landingPropertyRoute } from '../domain/leasingMarketing'

/** A published campaign landing page (LSG16), open to anyone. Fixed blocks over the published listing words; the links carry the campaign code so an interest form keeps it. */
export default function LeasingLanding() {
  const { code = '' } = useParams()
  const product = PRODUCTS.leasing
  // Each visit is one view of one title while a title is being tried, so it is not asked for again in the background.
  const q = useQuery({ queryKey: ['leasing-landing', code], queryFn: ({ signal }) => getLeasingLandingPage(code, signal), retry: false, staleTime: Infinity, refetchOnWindowFocus: false })
  const d = q.data?.data
  useEffect(() => { document.title = `${d?.propertyName ?? 'Campaign'} · ${product.name}`; window.scrollTo(0, 0) }, [d?.propertyName, product.name])
  return (
    <main className="page" id="main" tabIndex={-1}>
      <Logo product="leasing" />
      <StandaloneTools />
      {q.isPending && <Skeleton height="12rem" />}
      {q.isError && <Banner kind="warning" title="This page is not available"><p>The campaign may have ended. You can still look at the properties.</p></Banner>}
      {d && (
        <>
          <h1>{d.heroTitle}</h1>
          <p>{d.propertyName}</p>
          {d.blocks.map((b) => (
            <Card key={b.code} labelledBy={`ln-${b.code}`}>
              <h2 id={`ln-${b.code}`}>{b.label}</h2>
              {b.code === 'HIGHLIGHTS' && <><p><strong>{d.headline}</strong></p><p>{d.summary}</p></>}
              {b.code === 'AMENITIES' && d.amenities.length > 0 && <Picture id="leasing-amenities" data={amenityTilesPicture(d.amenities)} points={[]} />}
              {b.code === 'AMENITIES' && <ul>{d.amenities.map((a) => <li key={a.code}>{a.label}</li>)}</ul>}
              {b.code === 'WALK' && <p>{d.walkNote ?? 'Ask a person about getting to campus.'}</p>}
              {b.code === 'TOUR' && <LinkButton icon={CalendarPlus} to={`/leasing/tour?property=${encodeURIComponent(d.propertyId)}`}>Book a staffed tour</LinkButton>}
              {b.code === 'ASK' && <LinkButton icon={MessageCircleQuestion} variant="secondary" to="/leasing/ask">Ask a question</LinkButton>}
            </Card>
          ))}
          <p><LinkButton icon={ArrowRight} to={landingPropertyRoute(d.propertyId, d.campaignCode, d.variant)}>See rooms and leave your interest</LinkButton></p>
          <p className="muted">A demonstration over fictional data.</p>
        </>
      )}
      <p><LinkButton icon={Search} variant="secondary" to={product.homePath}>All properties</LinkButton></p>
    </main>
  )
}
