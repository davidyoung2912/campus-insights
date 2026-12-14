/**
 * The screen tables a report can be made from (table experience close-out): each has a server export entry (`ScreenTableCatalog`) that reads through the service behind its screen, under the
 * person's own scope. Access and notice tables are never listed. KPI by property and partner commitments are not listed: they need a measure or an agreement chosen first.
 */
export interface ScreenTableChoice { id: string; label: string; dashboard: string; widget: string; needs: readonly string[] }

export const SCREEN_TABLES: readonly ScreenTableChoice[] = [
  { id: 'forecast-versions', label: 'Forecast versions', dashboard: 'forecast', widget: 'versions', needs: ['REPORTS.EXPORT', 'PORTFOLIO.READ'] },
  { id: 'forecast-accuracy', label: 'Forecast accuracy', dashboard: 'forecast', widget: 'accuracy', needs: ['REPORTS.EXPORT', 'PORTFOLIO.READ'] },
  { id: 'development-comparison', label: 'Underwriting against actual', dashboard: 'development', widget: 'comparison', needs: ['REPORTS.EXPORT', 'FINANCE.READ', 'OPERATIONS.READ'] },
  { id: 'exception-rules', label: 'Exception rules', dashboard: 'ops', widget: 'exception-rules', needs: ['REPORTS.EXPORT', 'ADMIN.DATA'] },
]
