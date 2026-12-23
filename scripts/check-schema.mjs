// Static checks of db/01-schema.sql, db/00-drop-all.sql and db/seed/01-synthetic-seed.sql: `npm run db:check`. No SQL Server is needed.
// This is the stand-in for "does the script hang together"; the real proof is you running the scripts (db/README.md).
//   - every primary key and foreign key column is BIGINT; a foreign key has the same type as the column it references;
//   - tables are created after the tables their foreign keys point to; every foreign key column and referenced column exists;
//   - PublicId (unique, UNIQUEIDENTIFIER, default NEWID()) exists on exactly the tables listed in PUBLIC_ID and nowhere else;
//   - a column named *Key or *Id is BIGINT; a GUID column is named *PublicId (or CorrelationId);
//   - constraint and index names are unique per schema, every table has a primary key;
//   - db/00-drop-all.sql is the file `npm run db:gen` would write;
//   - every INSERT in the seed names an existing table and existing columns, does not set an identity column, and supplies every NOT NULL column
//     that has no default.
import { readdirSync, readFileSync } from 'node:fs'
import { parseIndexNames, parseSchema, read, splitTop, stripComments } from './db-sql.mjs'
import { buildDropAll } from './gen-drop-all.mjs'

const errors = []
const fail = (message) => errors.push(message)

/** The only tables with a PublicId: the entities the API names in a route, a filter or a response id. Everything else (facts, bridges, most dimensions,
 *  reference and audit tables) is reached through one of these or by code, and gets no GUID column or index. Adding a table here is a decision (ADR-002, ADR-011). */
const PUBLIC_ID = new Set([
  'dw.DimRegion', 'dw.DimMarket', 'dw.DimUniversity', 'dw.DimCampus', 'dw.DimProperty', 'dw.DimAcademicYear', 'dw.DimAcademicTerm', 'dw.DimOrganization',
  'dw.DimOwnershipVehicle', 'dw.DimProject', 'dw.FactPartnershipAgreement', 'dw.FactWorkOrder',
  'app.Role', 'app.AppUser', 'app.Exception', 'app.ActionItem', 'app.ActionComment', 'app.SavedView', 'app.ReportDefinition', 'app.ExportJob', 'app.AppNotification', 'app.ForecastVersion', 'app.ForecastScenario', 'ops.ServiceNotice', 'dw.MappingEntry', 'app.UserScopeGrant', 'app.AccessDelegation', 'app.PartnerPack', 'app.ProjectStageGate', 'app.PartnerIssue', 'dw.PropertyAnnualTarget', 'app.Annotation', 'app.ReportRecipient', 'app.MeetingPack',
  'app.ActionChecklistItem', 'app.RateChange', 'app.ConcessionProgram', 'dw.DimResidentAccount', 'app.WriteOffRequest', 'app.TurnBoardItem', 'dw.DimEquipment', 'app.PreventiveTask',
  'app.ActionHandoff', 'app.ActionRequest', 'app.PageSnapshot', 'app.ReviewRecord', 'app.ReviewRecordLine', 'app.FieldCheck', 'app.ViewCollection', 'app.ViewCollectionItem', 'app.AnalysisSet', 'app.Analysis', 'app.Follow', 'app.DeskCallback', 'app.DeskQuestion', 'app.DeskHandoff', 'app.StaffShift', 'app.StaffDuty', 'app.StaffDutyStep', 'app.CommonAreaInspection', 'app.StaffAnnouncement', 'app.ConcernRoute', 'app.ServiceDirectoryEntry', 'app.AmenityClosure', 'app.ManagerPulse', 'app.YouSaidUpdate', 'app.ResidentTouchpoint', 'app.ResidentRequestNote', 'app.ResidentRecoveryCase', 'app.ResidentPackageIssue', 'app.AmenityWaitlist', 'app.ResidentBroadcast', 'app.HouseholdShare', 'app.HouseholdTask', 'app.CommunityEvent', 'app.PropertyAnnouncement', 'app.BoardPost', 'app.Club', 'app.HouseholdBill', 'app.ResidentRequest', 'app.ResidentPackage', 'app.GuestPass', 'app.Amenity', 'app.AmenityBooking', 'app.MoveInSlot',
  'app.Decision', 'app.MeetingTopic', 'app.DecisionRequest', 'app.Publication', 'comm.SlackExternalShare',
  'app.Organization', 'app.Relationship', 'app.Invitation', 'app.ConsentGrant', 'app.FamilyDocument', 'app.FamilyTask', 'app.FamilyShareTask', 'app.FamilyPickup', 'app.FamilyCharge', 'app.FamilyPropertyNotice', 'app.Incident', 'app.IncidentTask', 'app.ResidentNotice', 'app.VendorWorker', 'app.ConnectAgreement', 'app.ConnectPackage', 'app.ConnectEvidence', 'app.ConnectRecord', 'app.ConnectLink', 'app.ConnectEmergencyNotice', 'app.ConnectComment', 'app.CrewJob', 'app.CrewJobLine', 'app.CrewBatch', 'app.LeasingLead', 'app.LeasingQuestion', 'app.LeasingTourBooking', 'app.LeasingHandoff', 'app.LeasingDocument', 'app.LeasingParty', 'app.LeasingPartyDocument', 'app.LeasingShare', 'app.LeasingCallback', 'app.LeasingInteraction', 'app.LeasingTourException', 'app.LeasingRecoveryPlan', 'app.LeasingRecoveryMilestone', 'app.LeasingBrief', 'app.LeasingContentVersion', 'app.LeasingCampaign', 'app.LeasingLandingPage', 'app.LeasingExperiment', 'app.LeasingFeedback', 'app.LeasingMarketingPack', 'mycroft.EventInbox', 'mycroft.EventQuarantine', 'mycroft.Finding', 'mycroft.SimRun', 'comm.Event', 'app.Absence', 'app.DutyHandoff', 'comm.SlackInstallation', 'comm.SlackChannelBinding', 'comm.NotificationPolicy', 'comm.SlackOutbox', 'comm.Thread', 'comm.Message', 'app.CaseFile', 'app.Blocker', 'app.FigureQuestion', 'app.Room', 'app.RoomThread', 'app.Announcement', 'app.AnnouncementQuestion', 'app.DayEntry', 'app.Checklist', 'app.HeadsUp', 'app.KnockOnAlert', 'app.Cycle', 'app.CycleStep', 'app.Commentary',
  'app.HandoverPack', 'app.KnowledgeNote', 'app.CaseTemplateSaved', 'app.RollOut', 'app.AcceptedPlan', 'ops.Automation', 'app.AutomationDraft',
])

const schemaSql = read('db/01-schema.sql')
const tables = parseSchema(schemaSql)
const byName = new Map(tables.map((t) => [t.full, t]))
if (tables.length === 0) fail('no tables parsed from db/01-schema.sql')
const SEEDS = readdirSync(new URL('../db/seed', import.meta.url)).filter((f) => f.endsWith('.sql')).sort((a, b) => a.localeCompare(b, 'en', { numeric: true })).map((f) => `db/seed/${f}`)
for (const file of ['db/01-schema.sql', 'db/02-verify.sql', ...SEEDS]) {
  read(file).split('\n').forEach((line, i) => {
    if (/^\s*GO\b/i.test(line) && !/^\s*GO\s*$/i.test(line)) fail(`${file}:${i + 1}: GO must be alone on its line (sqlcmd batch separator)`)
  })
}

const position = new Map(tables.map((t, i) => [t.full, i]))
const constraintNames = new Map()
const noteName = (schema, name, where) => {
  const key = `${schema}.${name}`
  if (constraintNames.has(key)) fail(`${where}: constraint or index name ${name} is already used in schema ${schema} (${constraintNames.get(key)})`)
  else constraintNames.set(key, where)
}

for (const t of tables) {
  if (t.pk.length === 0) fail(`${t.full}: no primary key`)
  for (const c of t.pk) {
    const col = t.columns.get(c)
    if (!col) fail(`${t.full}: primary key column ${c} is not declared`)
    else if (col.type !== 'BIGINT') fail(`${t.full}.${c}: primary key is ${col.type}, must be BIGINT`)
  }
  for (const fk of t.fks) {
    noteName(t.schema, fk.name, `${t.full} foreign key`)
    const ref = byName.get(fk.refTable)
    if (!ref) { fail(`${t.full}: ${fk.name} references unknown table ${fk.refTable}`); continue }
    if ((position.get(fk.refTable) ?? 0) > (position.get(t.full) ?? 0)) fail(`${t.full}: ${fk.name} references ${fk.refTable}, which is created later in the file`)
    fk.columns.forEach((c, i) => {
      const col = t.columns.get(c)
      const refCol = ref.columns.get(fk.refColumns[i])
      if (!col) return fail(`${t.full}: foreign key column ${c} is not declared`)
      if (!refCol) return fail(`${t.full}: ${fk.name} references missing column ${fk.refTable}.${fk.refColumns[i]}`)
      if (col.type !== 'BIGINT') fail(`${t.full}.${c}: foreign key is ${col.type}, must be BIGINT`)
      if (col.type !== refCol.type) fail(`${t.full}.${c}: ${col.type} does not match ${fk.refTable}.${fk.refColumns[i]} (${refCol.type})`)
    })
  }
  for (const u of t.uniques) {
    noteName(t.schema, u.name, `${t.full} unique`)
    for (const c of u.columns) if (!t.columns.has(c)) fail(`${t.full}: unique ${u.name} names undeclared column ${c}`)
  }
  for (const name of t.checks) noteName(t.schema, name, `${t.full} constraint`)
  for (const [name, col] of t.columns) {
    if (name === 'PublicId') continue
    // A GUID column is allowed only where it holds a public reference or a correlation id; any other *Key or *Id column is a BIGINT key.
    if (col.type === 'UNIQUEIDENTIFIER' && !/PublicId$|^CorrelationId$/.test(name)) fail(`${t.full}.${name}: a GUID column must be named *PublicId or CorrelationId`)
    else if (col.type !== 'UNIQUEIDENTIFIER' && /(Key|Id)$/.test(name) && col.type !== 'BIGINT') fail(`${t.full}.${name}: a *Key or *Id column must be BIGINT (is ${col.type})`)
  }
  const pub = t.columns.get('PublicId')
  if (PUBLIC_ID.has(t.full) && !pub) fail(`${t.full}: listed in PUBLIC_ID but has no PublicId`)
  if (!PUBLIC_ID.has(t.full) && pub) fail(`${t.full}: has a PublicId but is not in PUBLIC_ID (remove the column, or list the table with a reason)`)
  if (pub) {
    if (pub.type !== 'UNIQUEIDENTIFIER') fail(`${t.full}.PublicId is ${pub.type}`)
    if (!t.uniques.some((u) => u.columns.length === 1 && u.columns[0] === 'PublicId')) fail(`${t.full}: PublicId has no unique constraint`)
    if (!pub.hasDefault) fail(`${t.full}: PublicId has no default`)
  }
}
for (const t of PUBLIC_ID) if (!byName.has(t)) fail(`PUBLIC_ID lists ${t}, which does not exist`)
if (/NEWSEQUENTIALID/i.test(stripComments(schemaSql))) fail('PublicId defaults must be NEWID(), not NEWSEQUENTIALID() (clients see the value)')
for (const i of parseIndexNames(schemaSql)) {
  if (!byName.has(i.table)) fail(`index ${i.name} is on unknown table ${i.table}`)
  noteName(i.table.split('.')[0], i.name, `index on ${i.table}`)
}

// Every code a CHECK allows must fit its column: SQL Server only says so when a row is inserted.
for (const block of stripComments(schemaSql).split(/CREATE TABLE /).slice(1)) {
  const table = block.slice(0, block.indexOf('('))
  const body = block.split(/\nGO\b|\nIF /)[0]
  const widths = new Map([...body.matchAll(/(\w+) N?VARCHAR\((\d+)\)/g)].map((m) => [m[1], Number(m[2])]))
  for (const [, column, list] of body.matchAll(/\b(\w+) IN\(((?:\s*N?'[^']*'\s*,?)+)\)/g)) {
    for (const [, value] of list.matchAll(/'([^']*)'/g)) {
      if (widths.has(column) && value.length > widths.get(column)) fail(`${table}.${column}: '${value}' is ${value.length} characters, the column holds ${widths.get(column)}`)
    }
  }
}

// The drop script must be the generated one.
let dropOnDisk = ''
try { dropOnDisk = readFileSync(new URL('../db/00-drop-all.sql', import.meta.url), 'utf8') } catch { fail('db/00-drop-all.sql is missing: run npm run db:gen') }
if (dropOnDisk && dropOnDisk !== buildDropAll()) fail('db/00-drop-all.sql is out of date: run npm run db:gen')

// The reset manifest, the seed folder and run-all.sql list the same steps in the same order.
try {
  const manifest = JSON.parse(readFileSync(new URL('../db/reset-manifest.json', import.meta.url), 'utf8'))
  const files = manifest.steps.map((s) => s.file)
  for (const s of manifest.steps) {
    try { readFileSync(new URL(`../db/${s.file}`, import.meta.url)) } catch { fail(`db/reset-manifest.json: ${s.file} does not exist`) }
  }
  const seedsInManifest = files.filter((f) => f.startsWith('seed/'))
  const seedsOnDisk = SEEDS.map((f) => f.replace('db/', ''))
  if (JSON.stringify(seedsInManifest) !== JSON.stringify(seedsOnDisk)) fail(`db/reset-manifest.json seeds (${seedsInManifest.length}) differ from the files in db/seed (${seedsOnDisk.length}), or are out of order`)
  const runAll = read('db/run-all.sql').split('\n').filter((l) => l.startsWith(':r ')).map((l) => l.replace(':r $(DbFolder)/', ''))
  if (JSON.stringify(runAll) !== JSON.stringify(files)) fail('db/run-all.sql lists different steps (or a different order) from db/reset-manifest.json')
  const kinds = manifest.steps.map((s) => s.kind)
  const order = ['drop', 'schema', 'seed', 'verify', 'capture', 'roles']
  if (kinds.some((k, i) => i > 0 && order.indexOf(k) < order.indexOf(kinds[i - 1]))) fail('db/reset-manifest.json: steps must run drop, schema, seed, verify, capture, roles in that order')
  const ps = read('db/reset-db.ps1')
  if (!ps.includes('reset-manifest.json')) fail('db/reset-db.ps1 does not read db/reset-manifest.json')
} catch (e) {
  fail(`db/reset-manifest.json: ${e.message}`)
}

// Columns added later with ALTER TABLE .. ADD are not in the CREATE TABLE; the seeds may fill them.
for (const m of stripComments(read('db/01-schema.sql')).matchAll(/ALTER TABLE\s+(\w+\.\w+)\s+ADD\s+(?!CONSTRAINT\b)([^;\n]*)/gi)) {
  for (const part of splitTop(m[2])) {
    const col = /^\s*(\w+)\s+(\w+(?:\s*\([^)]*\))?)([\s\S]*)$/.exec(part)
    if (col && col[1].toUpperCase() !== 'CONSTRAINT') byName.get(m[1])?.columns.set(col[1], { type: col[2].toUpperCase().replace(/\s+/g, ''), nullable: !/NOT NULL/i.test(col[3]), hasDefault: /\bDEFAULT\b/i.test(col[3]), identity: false, inlinePk: false })
  }
}

// A view or an inline function needs what it reads to exist when it is created, unlike a procedure. A fresh database fails otherwise.
const bare = stripComments(schemaSql).replace(/--[^\n]*/g, '')
const createdAt = new Map()
for (const m of bare.matchAll(/CREATE\s+(?:TABLE|(?:OR\s+ALTER\s+)?(?:VIEW|FUNCTION))\s+(\w+\.\w+)/gi)) if (!createdAt.has(m[1].toLowerCase())) createdAt.set(m[1].toLowerCase(), m.index)
let batchStart = 0
for (const batch of bare.split(/^\s*GO\s*$/m)) {
  const start = bare.indexOf(batch, batchStart)
  batchStart = start + batch.length
  const made = /CREATE\s+OR\s+ALTER\s+(?:VIEW|FUNCTION)\s+(\w+\.\w+)/i.exec(batch)
  if (!made) continue
  const aliases = new Map()
  for (const m of batch.matchAll(/\b(?:FROM|JOIN|APPLY)\s+(\w+\.\w+)(\s*\([^)]*\))?(?:\s+(?:AS\s+)?(\w+))?/gi)) {
    const name = m[1].toLowerCase()
    if (name.startsWith('sys.')) continue
    const at = createdAt.get(name)
    if (at === undefined || at > start + made.index) fail(`${made[1]}: reads ${m[1]}, which is not created before it`)
    if (m[3]) aliases.set(m[3], [...(aliases.get(m[3]) ?? []), byName.get(m[1])])
  }
  // Every alias.Column of a table must exist. An alias used for more than one thing is left to SQL Server.
  for (const [alias, found] of aliases) {
    const table = found.length === 1 ? found[0] : undefined
    if (!table || new RegExp(`\\)\\s*(?:AS\\s+)?${alias}\\b`).test(batch)) continue
    for (const c of batch.matchAll(new RegExp(`(?<![\\w.])${alias}\\.(\\w+)`, 'g'))) if (!table.columns.has(c[1])) fail(`${made[1]}: ${table.full} has no column ${c[1]}`)
  }
}

// Seed inserts.
const seed = SEEDS.map((f) => stripComments(read(f))).join('\n')
const inserts = [...seed.matchAll(/INSERT\s+INTO\s+(#?\w+(?:\.\w+)?)\s*\(([^)]*)\)/gi)]
let checked = 0
for (const m of inserts) {
  const target = m[1]
  if (target.startsWith('#')) continue
  const t = byName.get(target)
  if (!t) { fail(`seed: INSERT INTO ${target}: no such table in db/01-schema.sql`); continue }
  checked++
  const cols = splitTop(m[2])
  for (const c of cols) {
    const col = t.columns.get(c)
    if (!col) fail(`seed: ${target} has no column ${c}`)
    else if (col.identity) fail(`seed: INSERT INTO ${target} sets identity column ${c}`)
  }
  for (const [name, col] of t.columns) {
    if (!col.nullable && !col.identity && !col.hasDefault && !cols.includes(name)) fail(`seed: INSERT INTO ${target} leaves out NOT NULL column ${name}, which has no default`)
  }
}

if (errors.length) {
  console.error(`db:check failed (${errors.length}):\n${errors.join('\n')}`)
  process.exit(1)
}
console.log(`db:check passed: ${tables.length} tables, ${checked} seed insert statements checked, drop script current.`)
