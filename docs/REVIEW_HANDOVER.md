# TidyUp v1.2.1 — LLM Hand-off & Review Primer

> **Instructions for the Incoming LLM:** This document establishes the exact architectural status, invariants, test commands, and review governance rules for **TidyUp**. Read this document completely before reviewing or modifying the codebase.

---

## 1. Project Overview & Identity

- **Repository Path:** `D:\github\Tidy-up`
- **Current Branch:** `main` (clean working tree)
- **Current HEAD SHA:** `6831736`
- **Target Platform:** Windows 11 x64, .NET 8.0, WPF (Windows Presentation Foundation)
- **UI Framework:** Material Design in XAML / Fluent Windows 11 styling
- **Database:** SQLite with EF Core & Dapper, WAL mode enabled
- **Current Milestone:** **v1.2.1 Release Complete** (Phases 0–8 Remediation Program finished, all 44 architectural findings resolved).

---

## 2. Test & Verification Baseline

| Metric | Status | Verification Command |
|---|---|---|
| **Test Suite** | **777 passed, 0 failed, 0 skipped** | `dotnet test .\TidyUp\TidyUp.sln -c Release` |
| **Vulnerabilities** | **0 detected** | `dotnet list .\TidyUp\TidyUp.sln package --vulnerable` |
| **Framework-Dependent Package** | Verified (PID interactive launch + DB init) | `powershell -File .\scripts\Test-PackagedBinary.ps1 -PublishPath .\publish\win-x64-framework-dependent\TidyUp.exe` |
| **Self-Contained Package** | Verified (PID interactive launch + DB init) | `powershell -File .\scripts\Test-PackagedBinary.ps1 -PublishPath .\publish\win-x64-self-contained\TidyUp.exe` |

---

## 3. Core Architectural Invariants (DO NOT VIOLATE)

Any incoming review, modification, or design evaluation MUST preserve the following established invariants:

1. **Strict Serial Batch Execution (ADR-01):**
   - Concurrent batch executions are rejected atomically via `Interlocked.CompareExchange` inside `BatchProcessingCoordinator`.
   - `MaxConcurrentOperations` is strictly locked to `1`. Never introduce parallel file-system mutation workers.
2. **Atomic Application State Machine:**
   - `IApplicationStateManager` holds an exclusive batch lease (`TryAcquireBatchLease` / `ReleaseBatchLease`) during active runs.
   - Operations never prematurely revert the application status to `Idle` while files in a batch are still processing.
3. **Execution Authorization & Safeguards:**
   - Destructive mutations (permanent deletion, overwrite, archive removal) require an explicit `ExecutionAuthorizationContext` scoped to the specific Plan and Action ID.
   - Overwrite strategies stage displaced timestamped backups before touching destination files.
   - Post-extraction archive deletion routes through `ISafeFileSystem.DeleteFileSafelyAsync` (Recycle Bin default), never raw unrecoverable `File.Delete`.
4. **Frozen Preview Simulation:**
   - Preview simulation computes and freezes immutable destination paths and counter numbers (`PlannedCounter`, `TargetFileName`).
   - Selecting a partial batch (e.g. file #5 out of 10) preserves the exact frozen name approved in preview without counter drift.
5. **Truthful Rollback Contract:**
   - Rollback operations strictly report honest outcomes: `Restored`, `ManualRestoreRequired` (e.g., Recycle Bin items), `NotRecoverable` (permanent deletion), or `Failed`.
   - Never report "RolledBack" for unrecoverable actions.
6. **Scoped Recursive Ascent Boundaries:**
   - Parent directory cleanup (`RemoveEmptyFoldersAsync`) is strictly clamped to `stopBoundaryPath` (`MonitoredSourceRoot`), never ascending into root or parent drives.
7. **WCAG AA Compliance:**
   - Visual palettes must maintain a minimum 4.5:1 contrast ratio for text and 3:1 for graphical badges across both Light and Dark themes.

---

## 4. Key Repository Layout & Documentation

- `TidyUp/TidyUp.sln`: Main Visual Studio solution.
- `TidyUp/`: Core WPF application source code:
  - `Coordinators/`: Orchestration services (`BatchProcessingCoordinator`, `MonitoringCoordinator`, `WindowCloseCoordinator`).
  - `Engine/`: Core engines (`ActionExecutor`, `ExecutionPlanGenerator`, `RollbackEngine`, `SafeFileSystem`).
  - `ViewModels/`: MVVM presentation layer (`MainWindowViewModel`, `PreviewViewModel`, `HistoryViewModel`, etc.).
  - `Views/`: XAML user interfaces and stage wizards.
- `TidyUp.Tests/`: Comprehensive xUnit unit, integration, and UI workflow tests (777 tests).
- `docs/remediation/HANDOFF.md`: Full remediation audit trail detailing all tasks (TASK-REM-01 through TASK-REM-39).
- `docs/release-verification-1.2.1.md`: Official release verification and smoke test report.
- `docs/FEATURE_MATRIX.md`: Truthful breakdown of active vs. integration-pending features.

---

## 5. Governance Directives for the Reviewing LLM

When initiating the review in the new session, adhere to these rules:

1. **Direct Answer First:** Answer the user's specific prompt or review scope before performing actions.
2. **Task Lock Mandatory:** Define `TASK ID`, `OBJECTIVE`, `IN SCOPE`, `OUT OF SCOPE`, and `DONE WHEN` before any exploration.
3. **Review ≠ Implement:** Perform read-only inspection. Produce findings with exact file and line references (`file:///D:/github/Tidy-up/...`). Do NOT modify files or refactor code unless explicitly instructed by the user.
4. **Anti-Drift:** Confine review to the requested scope (e.g., security audit, UI polish, release sign-off).

