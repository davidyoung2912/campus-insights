import { APP_SECTIONS, PRODUCT_IDS, PRODUCTS, type ProductId } from '../../../shared/product/product'

export interface AppGroup<T> { id: string; title: string; items: readonly T[] }

/** Any list of apps, split into the choose-your-app page's sections and put in its order. A group with nothing in it is left out. */
export function bySection<T>(items: readonly T[], idOf: (item: T) => ProductId): readonly AppGroup<T>[] {
  return APP_SECTIONS.map(({ id, title, apps }) => ({ id, title, items: apps.flatMap((app) => items.filter((i) => idOf(i) === app)) })).filter((g) => g.items.length > 0)
}

/** The app a table row or label names by its full name. */
export const appByName = (name: string): ProductId => PRODUCT_IDS.find((id) => PRODUCTS[id].name === name)!

/** A section's address part, matching what the sub-page bar puts in ?view=. */
export const sectionSlug = (title: string): string => title.toLowerCase().replace(/[^a-z]+/g, '-').replace(/^-|-$/g, '')
