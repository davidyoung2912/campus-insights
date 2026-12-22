import insights from '../../assets/campus-insights-signin.webp'
import insightsSmall from '../../assets/campus-insights-small.webp'
import living from '../../assets/campus-living-512.webp'
import family from '../../assets/logos/campus-family-logo.webp'
import familySmall from '../../assets/logos/campus-family-small.webp'
import crew from '../../assets/logos/campus-crew-logo.webp'
import crewSmall from '../../assets/logos/campus-crew-small.webp'
import leasing from '../../assets/logos/campus-leasing-logo.webp'
import leasingSmall from '../../assets/logos/campus-leasing-small.webp'
import connect from '../../assets/logos/campus-connect-logo.webp'
import connectSmall from '../../assets/logos/campus-connect-small.webp'
import capital from '../../assets/logos/campus-capital-logo.webp'
import capitalSmall from '../../assets/logos/campus-capital-small.webp'
import projects from '../../assets/logos/campus-projects-logo.webp'
import projectsSmall from '../../assets/logos/campus-projects-small.webp'
import talent from '../../assets/logos/campus-talent-logo.webp'
import talentSmall from '../../assets/logos/campus-talent-small.webp'
import marketplace from '../../assets/logos/campus-marketplace-logo.webp'
import marketplaceSmall from '../../assets/logos/campus-marketplace-small.webp'
import safety from '../../assets/logos/campus-safety-logo.webp'
import safetySmall from '../../assets/logos/campus-safety-small.webp'
import livingSmall from '../../assets/campus-living-small.webp'
import type { ProductId } from './product'

/**
/** The one place the product marks are chosen: the 512 px mark for pages, the 192 px one for corner slots (marks live in `src/assets/logos`, install icons in `public`). */
export const PRODUCT_LOGOS: Readonly<Record<ProductId, { logo: string; small: string }>> = {
  insights: { logo: insights, small: insightsSmall },
  living: { logo: living, small: livingSmall },
  family: { logo: family, small: familySmall },
  crew: { logo: crew, small: crewSmall },
  leasing: { logo: leasing, small: leasingSmall },
  connect: { logo: connect, small: connectSmall },
  capital: { logo: capital, small: capitalSmall },
  projects: { logo: projects, small: projectsSmall },
  talent: { logo: talent, small: talentSmall },
  marketplace: { logo: marketplace, small: marketplaceSmall },
  safety: { logo: safety, small: safetySmall },
}
