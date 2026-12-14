# Mycroft demonstration script (Demo 2, Mycroft M6)

All data is synthetic. Sign in as the data administrator for the Simulator, and as the roles named for each scenario to see who is told. Start from a fresh reset so the seed has produced no notification (the baseline). Open **Mycroft, Simulator**. Each card says what will change, who should hear and what you should see, then offers Run and Recover.

| # | Scenario | Run | Watch | Recover |
|---|----------|-----|-------|---------|
| 1 | Stalled applications (LEAS-001) | Pick a property, 3 applications | Leasing and property managers get a bell item; the finding page opens from it | Recover; two clear scans later the finding is Recovered |
| 2 | Critical work order (OPS-001) | Pick a property | Facilities, property and regional managers hear | Recover completes the work order |
| 3 | Leasing pace slips (LEAS-004) | Pick a property that offers it | A HIGH finding with the gap in beds against last year's pace, held over three weekly readings | Recover restores the snapshots |
| 4 | Expense overrun (FIN-001) | Pick a property | A HIGH finding, 12% over budget; the evidence says if the month is open | Recover posts a reversal line |
| 5 | Stale feed (DATA-001) | No property; Run | A finding for the data administrator about FINANCIAL_ACTUALS; any live finding built on it becomes Qualified and nobody is told again | Recover reloads the dataset; Qualified findings return to Active at the next scan |
| 6 | Capture stall (DATA-003) | No property; Run | The overview shows the agent paused and changes waiting; a LOW finding follows | Recover resumes the agent |

## Two walk-throughs worth showing

1. **Trust gate.** Run 4, wait for the finding, then run 5. The budget finding is Qualified (its reason names the stale dataset). Recover 5 and watch it return to Active, then Recover 4 and watch it recover after two clear readings.
2. **Baseline.** On the Mycroft overview, type REBASELINE and press Re-baseline. Existing conditions are stored as the starting point and nobody is told; findings already live carry on.

Moving the demonstration date never re-baselines by itself. Everything the Simulator writes is audited and reversible with Recover.
