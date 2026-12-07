/** Framework-free rules for the Finance workspace. Every figure comes from the server; nothing here calculates. */

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** The property drill-down route takes a public id only, so nothing else can be placed in the address. */
export const isPropertyId = (s: string | undefined): s is string => !!s && GUID.test(s)

export const FINANCE_ROUTE = '/finance'

export const financePropertyRoute = (propertyId: string): string => `${FINANCE_ROUTE}/properties/${propertyId}`

/** The finance dashboard's query: the context bar's selection plus, on the drill-down, the property in the address. A property in the address wins over the bar. */
export function financeOverride(propertyId: string | undefined): Record<string, string> {
  return propertyId ? { propertyId } : {}
}
