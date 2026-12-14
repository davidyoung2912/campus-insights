/*
Campus Insights - Mycroft M6 check (db/fixtures/mycroft-m6-check.sql). docs/kpi-fixtures.md section 50.
Read only: it changes nothing. Run after the reset. Every Result should say PASS.
It confirms the four new simulator procedures and the two semantic functions exist, the six first rules are active
and that simulator items can name a dataset or the capture agent.
*/
SET NOCOUNT ON;
DECLARE @R TABLE(Id INT IDENTITY(1,1), [Check] NVARCHAR(200), Result NVARCHAR(10), Detail NVARCHAR(400));

INSERT @R([Check], Result, Detail)
SELECT N'1. the eight simulator procedures exist', CASE WHEN COUNT(*) = 8 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' of 8 found')
FROM sys.procedures p JOIN sys.schemas s ON s.schema_id = p.schema_id
WHERE s.name = N'mycroft' AND p.name IN (N'usp_Sim_StallApplications', N'usp_Sim_RecoverApplications', N'usp_Sim_CriticalWorkOrder', N'usp_Sim_RecoverWorkOrder',
                                          N'usp_Sim_SlipPace', N'usp_Sim_RecoverPace', N'usp_Sim_ExpenseOverrun', N'usp_Sim_RecoverExpense');

INSERT @R([Check], Result, Detail)
SELECT N'2. the pace and expense functions exist', CASE WHEN COUNT(*) = 2 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' of 2 found')
FROM sys.objects o JOIN sys.schemas s ON s.schema_id = o.schema_id WHERE s.name = N'sem' AND o.name IN (N'fnPaceRecent', N'fnExpenseMonthToDate');

INSERT @R([Check], Result, Detail)
SELECT N'3. the six first rules have an active version', CASE WHEN COUNT(DISTINCT r.RuleCode) = 6 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(DISTINCT r.RuleCode), N' of 6 active')
FROM mycroft.MonitorRule r JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey = r.MonitorRuleKey
WHERE r.RuleCode IN (N'LEAS-001', N'OPS-001', N'LEAS-004', N'FIN-001', N'DATA-001', N'DATA-003') AND v.StateCode = N'ACTIVE';

INSERT @R([Check], Result, Detail)
SELECT N'4. a simulator item can name a dataset or the capture agent', CASE WHEN COUNT(*) >= 1 THEN N'PASS' ELSE N'FAIL' END, N''
FROM sys.check_constraints c WHERE c.parent_object_id = OBJECT_ID(N'mycroft.SimRunItem') AND c.definition LIKE N'%DATASET%' AND c.definition LIKE N'%CAPTURE%';

INSERT @R([Check], Result, Detail)
SELECT N'5. before-image number columns exist', CASE WHEN COUNT(*) = 2 THEN N'PASS' ELSE N'FAIL' END, CONCAT(COUNT(*), N' of 2')
FROM sys.columns WHERE object_id = OBJECT_ID(N'mycroft.SimRunItem') AND name IN (N'BeforeNumberA', N'BeforeNumberB');

SELECT Id, [Check], Result, Detail FROM @R ORDER BY Id;
