/*
Campus Insights - Mycroft findings check (Phase M3, db/fixtures/mycroft-findings-check.sql). docs/mycroft-plan.md M3 and docs/kpi-fixtures.md section 47.
READ ONLY: it changes nothing. Run it in the CampusInsights database after making a breaching change in SSMS (see "Run this (M3)" in the plan) and waiting a minute:
  sqlcmd -S <server> -d <database> -E -C -b -I -i db/fixtures/mycroft-findings-check.sql
Result 1: the two monitors are ACTIVE and when each last finished. Result 2: findings per monitor and state. Result 3: who each open finding reached and whether the bell item exists.
Result 4: the last five evaluation runs. After the change you expect one OPENED finding per breaching entity, one bell item per person in its audience, and RECOVERED after you reverse it.
*/
SET NOCOUNT ON;
SELECT r.RuleCode,r.StateCode AS RuleState,v.StateCode AS VersionState,
       (SELECT MAX(e.CompletedAtUtc) FROM mycroft.EvaluationRun e WHERE e.MonitorRuleVersionKey=v.MonitorRuleVersionKey) AS LastCompletedUtc,
       (SELECT TOP(1) e.IsBaselineRun FROM mycroft.EvaluationRun e WHERE e.MonitorRuleVersionKey=v.MonitorRuleVersionKey AND e.CompletedAtUtc IS NOT NULL ORDER BY e.CompletedAtUtc) AS FirstRunWasBaseline
FROM mycroft.MonitorRule r JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey=r.MonitorRuleKey AND v.VersionNumber=r.CurrentVersionNumber
WHERE r.RuleCode IN(N'LEAS-001',N'OPS-001');

SELECT r.RuleCode,f.StateCode,f.SeverityCode,COUNT(*) AS Findings
FROM mycroft.Finding f JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey=f.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey=v.MonitorRuleKey
GROUP BY r.RuleCode,f.StateCode,f.SeverityCode ORDER BY r.RuleCode,f.StateCode;

SELECT r.RuleCode,f.PublicId AS FindingId,f.StateCode,f.EntityCode,u.EmailAddress AS Person,a.AudienceClassCode,
       CASE WHEN n.AppNotificationKey IS NULL THEN N'NO BELL ITEM' ELSE N'bell item' END AS Bell
FROM mycroft.Finding f JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey=f.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey=v.MonitorRuleKey
LEFT JOIN mycroft.FindingAudience a ON a.FindingKey=f.FindingKey
LEFT JOIN app.AppUser u ON u.AppUserKey=a.AppUserKey
LEFT JOIN mycroft.NotificationDelivery d ON d.FindingKey=f.FindingKey AND d.AppUserKey=a.AppUserKey
LEFT JOIN app.AppNotification n ON n.AppNotificationKey=d.AppNotificationKey
WHERE f.StateCode NOT IN(N'RECOVERED',N'BASELINED',N'RESOLVED')
ORDER BY r.RuleCode,f.EntityCode,u.EmailAddress;

SELECT TOP(5) e.EvaluationRunKey,r.RuleCode,e.IsBaselineRun,e.OutcomeCode,e.StartedAtUtc,e.CompletedAtUtc
FROM mycroft.EvaluationRun e JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey=e.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey=v.MonitorRuleKey
ORDER BY e.EvaluationRunKey DESC;
