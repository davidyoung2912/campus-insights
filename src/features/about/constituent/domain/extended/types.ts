export type { Availability, ConstituentOverview, Item } from '../content'
export type { Band, ProductPageData } from '../pages'

/** The overview without the people: they are read from the app's own personas. */
export type ConstituentOverviewWords = Omit<import('../content').ConstituentOverview, 'people'>
