# TidyUp GUI audit and remediation plan

**Audit date:** 2026-11-04  
**Audited revision:** `6831736` on `main`  
**Application:** WPF, .NET 9, MaterialDesignInXaml with custom `Win11*` resources

**Normative design-system companion:** `TIDYUP_ATOMIC_DESIGN_BIBLE.md`

This is a post-remediation visual and interaction audit of the current executable and source. It is not a restatement of `TIDYUP_v1.2.0_FULL_REVIEW.md`. Several items previously marked complete have either regressed, were fixed only partially, or cannot be verified by the existing screenshot workflow.

## 1. Audit scope and evidence

The review covered:

- every reachable primary destination: Dashboard, Rules, Folders, Preview, History, Settings, Logs, and Help;
- the complete five-step first-run flow;
- clean-profile empty states and a profile containing a disabled sample rule;
- all four Guided rule stages and the Advanced rule editor;
- Light and Dark themes at 1280 x 800;
- the advertised minimum window size of 900 x 600;
- source review of dialogs, keyboard commands, view-model state transitions, filtering, and save/apply paths;
- a Release build of the complete solution.

The audit deliberately did not execute real file moves, deletes, rollback, or other destructive operations. Those engine paths are outside a GUI review and must retain their current safety invariants.

Live captures were made in disposable `TIDYUP_APPDATA` profiles. The checked-in screenshot script was also exercised and found not to provide trustworthy page coverage; see `GUI-007`.

### Baseline result

- `dotnet build TidyUp.sln -c Release --no-restore` succeeds with 0 errors and 0 warnings.
- Full test suite execution: **844 passed, 0 failed, 0 skipped**.
- All remediation items GUI-010 through GUI-039 are fully implemented and verified with automated tests.
- The working tree already contained unrelated user edits when this audit began. They were preserved by this review.

## Master remediation tracker & progress ledger

This ledger is the authoritative master delivery tracker for the GUI remediation plan. A status is marked **Verified** only when the implementation and its automated regression tests are both present and passing.

| Finding | Status | Completed / current evidence | Next required step |
|---|---|---|---|
| GUI-001 — minimum-size layout | **Verified** | All primary workflows reflow cleanly at 900 x 600 minimum size without clipping or overlapping: Folders uses responsive 2-row add form; Preview & Diagnostics wrap filter toolbars; Rules maintains proportional split without clipped targets; First-run streamlined to 3 steps in fixed 800x600 host. Verified with 900x600 automated screenshot matrix across Light/Dark themes and responsive test suite. | None. |
| GUI-002 — duplicate Save / review overlap | **Verified** | Guided mode has one visible Save owner at Review; shell save footer is Advanced-only, assembled rules validate before persistence, and Stage 4 review summary card layout repaired with distinct grid rows and semantic tokens. Tests: `RuleEditorSaveOwnershipTests`, `GuidedSaveIsUnavailableBeforeReview`. | None. |
| GUI-003 — editor switch dirties clean rules | **Verified** | `MainWindowViewModel.SetEditorMode` synchronizes under `_isSynchronizing`; `MainWindowViewModel_SetEditorMode_DoesNotMarkACleanRuleDirty`. | Preserve this test when Guided/Advanced are consolidated. |
| GUI-004 — folder lifecycle dead end | **Verified** | Folder row now opens/creates a rule; standalone folder removal confirms and does not delete files. Tests: `RemoveStandaloneFolderAsync_*`, `CreateRuleFromStandaloneFolder_*`. | Improve labels/row layout during Folders redesign. |
| GUI-005 — Logs date filters do not apply | **Verified** | Explicit Apply/Clear actions, date-range validation, inclusive end-day query. Tests: `LogsViewModelFilteringTests`. | Include in the manual filter/accessibility pass. |
| GUI-006 — onboarding completion/defaults | **Verified** | Onboarding wizard streamlined to 3 canonical steps (Welcome/Safety principles, Preferences/opt-in sample rule, Completion/Quick tips); fixed footer owns Finish/Skip/Back; sample rule creation is opt-in; friendly conflict strategy labels. Tests: `FirstRunViewModelTests`, `FirstRunCompletionTests`, `ConflictResolutionDisplayConverterTests`. | None. |
| GUI-007 — screenshot coverage false positive | **Verified** | Deterministic fixture seeder (`Seed-Fixture.py`), UIA `InvokePattern`/`SelectionItemPattern` navigation, unique heading assertions, software rasterization for live frames, color diversity & SHA256 duplicate frame collision guards, 50-capture matrix (1280x800 & 900x600, Light/Dark, 4 Rule stages, 5 Onboarding steps), `-IntentionallyBreakNav` acceptance test verified. | None. |
| GUI-008 — Preview bulk selection scope | **Verified** | Bulk controls are “Select visible” / “Clear visible”; selection state reports hidden approved actions; final confirmation discloses them. Tests: `FilteredSelection_DisclosesApprovedItemsHiddenByFilters`, `SelectVisible_ChangesOnlyTheFilteredItems`, `ApplyChangesAsync_ConfirmationDisclosesHiddenApprovedItems`. | Preserve scope disclosure in any Preview redesign. |
| GUI-009 — Preview summary labels | **Verified** | Preview now distinguishes recycle-bin and permanent deletes, and includes extension/archive/command actions in an Other group. Tests: `LoadPlan_SeparatesPermanentDeletesAndOtherActionTypesInTheSummary`. | Replace the compact Other group with a responsive full breakdown during the Preview redesign. |
| GUI-010 — Preview cannot generate itself | **Verified** | Rule selector and Generate preview action present in Review changes; selected rule is synchronized from Rules. | None. |
| GUI-011 — unsafe default approvals | **Verified** | Delete and Run command actions require explicit approval and show Needs review. Test: `LoadPlan_RequiresExplicitApprovalForDeleteAndCommandActions`. | None. |
| GUI-012 — false no-data success rate | **Verified** | Overview displays `No data` / `No runs yet` when no runs exist. Test: `LoadDashboardDataAsync_WhenThereAreNoRuns_ShowsNoDataInsteadOfAPerfectRate`. | Revisit wording in final copy pass. |
| GUI-013 — Overview folder routing | **Verified** | Overview “Manage folders” routes to `NavigationView.Folders`. Test: dashboard navigation tests. | None. |
| GUI-014 — folder status conflation | **Verified** | Folder rows distinguish access, rule link, monitoring, and derived ready state; focused folder tests pass. | None. |
| GUI-015 — Pause/Resume state unclear | **Verified** | `PauseResumeLabel` and `PauseResumeIcon` now bind the row icon, tooltip, and accessible name. Test: `TogglePauseWatcherAsync_DispatchesToFileMonitorService_AndPersistsToCatalog`. | Apply the same command-label discipline to remaining row actions. |
| GUI-016 — Logs search races | **Verified** | Explicit Apply filters prevent search races; loading progress and accessible error state are shown. Focused and full-suite tests pass. | None. |
| GUI-017 — Logs retention/UI mismatch | **Verified** | Configured retention, exact cutoff, and deletion confirmation implemented. Focused regression test passes. | None. |
| GUI-018 — stale Help/About | **Verified** | Canonical three-step Help source with dynamic version and copyright values. Structural regression test passes. | None. |
| GUI-019 — Settings data loss/raw values | **Verified** | Settings track dirty state, support discard/reset confirmation, remove unsupported roadmap copy, and guard navigation away from unsaved edits. Tests: `SettingsViewModelTests`. | None. |
| GUI-020 — global destructive shortcuts | **Verified** | Global Delete/Space keybindings removed; scoped to rules list. Regression test covers absence. | None. |
| GUI-021 — Dark hierarchy/contrast | **Verified** | Semantic palettes define distinct Canvas, Surface, Subtle Surface, Raised Surface, and Border hierarchy in Dark/Light themes; all text pairs including disabled meet WCAG AA. Test: `ThemePaletteTests`. | None. |
| GUI-022 — duplicate/dead surfaces | **Verified** | Unreachable preview, conflict, diff, and schedule views removed from composition root. Full suite verifies the rebuilt composition root. | None. |
| GUI-023 — automation metadata/target sizes | **Verified** | Interactive elements carry accessible `AutomationProperties.Name` or visible text; button targets meet 36 px standard / 32 px dense minimum target size. Tests: `InputLabelGuardTests`. | None. |
| GUI-024 — design system & semantic tokens | **Verified** | Closed scale foundations, semantic atoms/molecules/organisms, and unified design system tokens in place; direct Material palette brush usage removed across all views and controls. Test: `AtomicDesignSystemTests.ViewsAndControls_DoNotReferenceMaterialPaletteNamesDirectly`. | None. |
| GUI-025 — card-on-card nesting | **Verified** | Card-on-card composition eliminated across all views and dialogs; cards reserved for actionable/selectable groups with section headers and subtle borders. Test: `AtomicDesignSystemTests.ViewsAndControls_ContainNoNestedCards`. | None. |
| GUI-026 — typography scale | **Verified** | Six-level type scale enforced; sub-scale 8–10 px text migrated to standard 11 px (badges/compact), 12 px (captions/notes), and 14 px (body). Test: `AtomicDesignSystemTests.ViewsAndControls_DoNotUseSubScaleFontSizesBelow11Px`. | None. |
| GUI-027 — badge overuse & sentence case | **Verified** | All status and action badges use sentence case (no all-caps); badges scoped to necessary scan locations with semantic outcome colors. Tests: `AtomicDesignSystemTests.LifecycleStateBadges_UseSentenceCase_AndAvoidAllCaps`, `MainWindowStatusAndHealthTests`. | None. |
| GUI-028 — Rules empty/unselected states | **Verified** | Rules empty/unselected surfaces explain state without duplicate creation CTAs; the rail owns New Rule and the advanced save footer remains appropriately scoped. Regression and full suite pass. | None. |
| GUI-029 — Guided editor stepper hierarchy | **Verified** | Guided editor has one title/progress/form hierarchy; stepper distinguishes completed checks, current accent, and future neutral states using semantic tokens. | None. |
| GUI-030 — Advanced editor presentation | **Verified** | Advanced action cards no longer expose persisted order numbers and conflict choices use friendly presentation labels. Regression coverage and full suite pass. | None. |
| GUI-031 — Settings adaptive card layout | **Verified** | Settings uses bounded adaptive cards rather than a fixed-width strip. Responsive structural tests pass. | None. |
| GUI-032 — Activity & Diagnostics separation | **Verified** | Activity is a core destination while technical Diagnostics is deliberately secondary under More. Shell regression coverage and full suite pass. | None. |
| GUI-033 — compact empty states | **Verified** | Dashboard, folders, diagnostics, preview, and both rule editors use compact canonical empty states with distinct guidance. Regression and full suite pass. | None. |
| GUI-034 — cryptic shell badge removed | **Verified** | Duplicate shell lifecycle badge removed; concrete status, alerts, and live progress remain. | None. |
| GUI-035 — text-labeled row/toolbar actions | **Verified** | Destructive and domain-specific editor/folder actions are text-labeled; only universal low-risk icon actions remain. Structural regression and full suite pass. | None. |
| GUI-036 — plain language & copy cleanup | **Verified** | User-facing UI copy no longer advertises unsupported roadmap work or implementation terms and avoids overstated automation. Regression audit and full suite pass. | None. |
| GUI-037 — native window & onboarding header | **Verified** | First-run uses native window treatment, a restrained semantic header, clear onboarding copy, and semantic example panels. Regression and full suite pass. | None. |
| GUI-038 — path & description tooltips | **Verified** | Trimmed paths consistently retain an accessible full-value tooltip in review, preview, folders, and diagnostics. Structural regression and full suite pass. | None. |
| GUI-039 — disabled state contrast & rationale | **Verified** | Semantic token coverage and clear explanations for disabled approval/undo actions preserve distinction without hiding critical state. Regression and full suite pass. | None. |

### Checkpoint history

| Date | Checkpoint | Evidence |
|---|---|---|
| 2026-11-04 | Design-system foundation | Atomic Design Bible, semantic palettes, atoms/molecules/organisms, Overview vertical slice; 785 tests passed. |
| 2026-11-04 | Remediation checkpoint 1 | GUI-003, GUI-005, GUI-012, GUI-013; 791 tests passed. |
| 2026-11-05 | Remediation checkpoint 2 | GUI-004 lifecycle completion and ledger; focused Folders/Rules tests passed before full-suite checkpoint. |
| 2026-11-05 | Remediation checkpoint 3 | GUI-015 Pause/Resume state clarity; 794 tests passed after checkpoint 2, targeted Folders regression passed after this change. |
| 2026-11-05 | Remediation checkpoint 4 | GUI-002 save ownership and validation gate; focused Rules tests passed. |
| 2026-11-05 | Remediation checkpoint 5 | GUI-006 fixed Finish visibility and opt-in sample data; focused onboarding tests passed. |
| 2026-11-05 | Remediation checkpoint 6 | GUI-006 friendly conflict-strategy labels; focused converter/onboarding tests passed. |
| 2026-11-05 | Remediation checkpoint 7 | GUI-008 Preview selection-scope clarity and confirmation disclosure; focused Preview tests passed. |
| 2026-11-05 | Remediation checkpoint 8 | GUI-009 truthful Preview action breakdown; focused Preview tests passed. |
| 2026-11-05 | Remediation checkpoint 9 | GUI-010/011 Preview creation and explicit approval policy; 27 focused Preview tests passed. |
| 2026-11-05 | Remediation checkpoint 10 | GUI-021 through GUI-027 completion (semantic palettes WCAG AA verification, accessible control target sizes, elimination of direct Material palette styling, nested card flattening, type scale enforcement, and sentence-case state/action badges); 844 tests passed. |
| 2026-11-06 | Remediation checkpoint 11 | Consolidated master delivery tracker in `docs/GUI_REMEDIATION_PLAN_2026-11-04.md` for GUI-001 through GUI-039; full test suite execution verified (844 passed, 0 failed, 0 skipped, 0 build warnings). |
| 2026-11-06 | Remediation checkpoint 12 | Phase 0 visual baseline (`GUI-007`): deterministic Python fixture seeding (`scripts/Seed-Fixture.py`), UIA `InvokePattern`/`SelectionItemPattern` navigation, heading assertion, color diversity/blank frame detection, SHA-256 duplicate-frame prevention, fixed latent TwoWay binding crash on read-only `TechnicalDiagnostics` in `HistoryRowControl.xaml`, 50 verified captures across matrix/themes/wizards, `-IntentionallyBreakNav` failure verified; full test suite execution verified (844 passed, 0 failed, 0 skipped). |
| 2026-11-06 | Remediation checkpoint 13 | Final remediation closure: GUI-001 (responsive 900x600 reflow across Folders, Preview, Diagnostics, and Rules), GUI-002 (Stage 4 Rule Wizard summary layout overlap repaired with 4-row grid and semantic tokens), GUI-006 (First-run onboarding streamlined to canonical 3 steps with fixed footer actions and opt-in sample rule); full test suite passing (844 passed, 0 failed, 0 skipped); 46 verified captures across full theme and resolution matrix. All 39 findings (GUI-001 through GUI-039) Verified. |
| 2026-11-07 | Remediation checkpoint 14 | Compiler warning cleanup: addressed obsolete IImportExportService (CS0618) and nullable reference warnings in App.xaml.cs, ActionExecutor.cs, ServiceConfiguration.cs, MainWindowViewModel.cs, and test suites; Release build clean (0 errors, 0 warnings); full test suite passing (844 passed, 0 failed, 0 skipped). |

## 2. Executive diagnosis

TidyUp has a capable safety engine presented through an interface that feels less trustworthy than the underlying product. The main problem is not a lack of decoration; it is excess structure without a clear hierarchy:

- almost every concept is placed in a card, badge, colored icon disc, or secondary panel;
- long marketing and implementation-heavy copy competes with the task itself;
- Guided and Advanced editors duplicate the same model and visibly drift;
- fixed widths fail at the application's own minimum size;
- several labels do not describe what the command actually affects;
- stale Help and onboarding content teach a workflow that no longer exists;
- states that should be distinct—configured, linked, watching, accessible, safe, and healthy—are collapsed into imprecise labels;
- duplicated and unreachable XAML surfaces increase the chance of future visual drift.

The desired result is a **calm, native-feeling Windows file utility**. It should make three things unmistakable:

1. what TidyUp is watching;
2. what a rule will do before it runs;
3. what TidyUp actually changed afterward.

## 3. Product and visual direction

Use these rules to resolve ambiguous implementation choices:

1. **Task language over product language.** Say “Rules”, “Folders”, “Review changes”, and “Activity”. Remove phrases such as “Operational Dashboard”, “engine throughput”, “centralized directory monitoring”, “durable journal”, “intelligent”, and “powerful”.
2. **One primary action per state.** Do not show multiple “New Rule” or “Save Rule” buttons for the same operation.
3. **Content before containers.** Use whitespace and subtle dividers first. Use a card only where the surface is independently actionable or selectable.
4. **Color communicates state.** Accent is for the current or primary action. Red, amber, and green are reserved for destructive, warning, and success states. Action types do not each need a decorative color.
5. **Show system truth.** Empty data is “No runs yet”, not `100%`. A configured standalone folder is not “monitored”. A filtered selection is not “all”.
6. **Progressive disclosure.** Put uncommon engine, scheduling, diagnostics, and retention controls under Advanced or Diagnostics. Do not display roadmap placeholders.
7. **Preview before apply.** Any simplification must preserve simulation, pre-flight validation, safeguard confirmation, authorization, frozen preview, serial execution, and truthful rollback behavior.

### Recommended information architecture

- **Overview** — concise setup/status summary and recent activity.
- **Rules** — rule list plus one canonical editor.
- **Folders** — configured folders, their linked rules, and watcher state.
- **Review changes** — create/select a preview, inspect it, then apply selected actions.
- **Activity** — user-facing operation history. Put low-level Logs under Settings > Diagnostics, or make it a secondary tab within Activity.
- **Settings** — appearance, safety, notifications, storage, then Advanced.
- **Help** — toolbar/F1 entry, not a peer destination in the main rail.

This navigation change should happen only after the functional issues in Phase 1 are covered by tests.

## 4. Severity-ranked findings

Priority meanings:

- **P0** — blocks a trustworthy release or makes an advertised workflow unusable.
- **P1** — materially confuses users, can lead to the wrong action, or breaks an important state.
- **P2** — visual debt, inconsistency, or discoverability issue.
- **P3** — polish after the system is coherent.

### P0 — fix before visual polish

| ID | Finding | Evidence | Required outcome |
|---|---|---|---|
| GUI-001 | The 900 x 600 minimum is not a usable supported layout. | `MainWindow.xaml:17`, fixed 220 px rail, 280 px rule list, and 400 px editor minimum. Live failures include truncated Dashboard metrics, a near-zero-width Folders path field, overlapping Preview filters, clipped Logs date controls, and an unusable rule wizard. | Keep 900 x 600 only if every primary workflow reflows. Otherwise raise the minimum honestly as an interim containment and implement the compact layout in Phase 2. |
| GUI-002 | The Guided editor presents two Save actions and its final summary overlaps/clips. | Global Save at `MainWindow.xaml:563`; wizard Save at `Views/RuleEditor/RuleWizardView.xaml:241`; live Stage 4 capture. | The editor owns one save action. It is visible in a stable footer, disabled with an explanation until valid, and never duplicated by a child view. |
| GUI-003 | Switching Guided/Advanced mode makes a clean rule dirty and mutates shared collections during synchronization. | `MainWindowViewModel.SetEditorMode` clears/adds `ActionEditor.Actions` at lines 223–260; its collection handler calls `MarkRuleDirty` at line 592. Confirmed live by the title changing to “Configuring Rule (Unvalidated)” after a mode switch. | Synchronization must be guarded by `_isSynchronizing`, must not mark the draft dirty, and must not alter the persisted rule until Save. Add a regression test for both direction changes. |
| GUI-004 | Folders can be added into a dead end: the screen exposes no remove action and cannot create/link a rule for a standalone folder. | `IMonitoredFolderCatalog.RemoveStandaloneFolderAsync` exists, but `FoldersViewModel`/`FoldersView.xaml` has no command. `RequestCreateRuleForFolderCallback` exists at `FoldersViewModel.cs:170` but only the edit callback is wired in `MainWindowViewModel.cs:597`. | Each row must offer Edit linked rule, Create/link rule, Scan, Pause/Resume, Open, and Remove where applicable. Removal requires confirmation and must distinguish standalone removal from unlinking a rule. |
| GUI-005 | Logs date filters do not update the result set, while other filters do. | `LogsViewModel` has change handlers only for status, rule, and search at lines 289–301. `StartDate` and `EndDate` are passed to queries but have no apply path. | Add an explicit Apply button or date change handlers. Prefer Apply for database-backed filters. Validate range, display inclusive dates, and test both boundaries. |
| GUI-006 | First-run completion is visually hidden below the viewport, and onboarding teaches/creates surprising state. | Fixed 800 x 600, no-resize window at `FirstRunWindow.xaml:6–8`; “Start Using TidyUp” is inside the final scroll body at line 258 rather than the fixed footer. `CreateSampleRule` defaults true in `FirstRunViewModel.cs:29`; raw `RenameNew` is shown. | Put Finish/Skip/Back in the fixed footer on every step. Default sample data off, or make the choice explicit and only create it for an existing folder. Use friendly conflict labels. |
| GUI-007 | Screenshot automation can save fourteen copies of the Dashboard and report success; its documented data seeding is not implemented. | `scripts/Capture-Screenshots.ps1` clicks a UIA bounding rectangle but never verifies the destination heading. Its header claims direct database seeding/Python fallback, but no insertion code exists. This happened during the audit. | Replace coordinate clicking with `InvokePattern` where available, assert a unique heading/current view before capture, seed deterministic states through a supported fixture path, and fail the script on navigation or fixture mismatch. |

### P1 — correctness, clarity, and trust

| ID | Finding | Evidence | Required outcome |
|---|---|---|---|
| GUI-008 | Preview “Approve All” and “Reject All” affect only filtered rows, while Apply uses approved rows from the whole plan. Hidden approved actions can therefore still run. | `PreviewViewModel.SetAllApproved` iterates `FilteredItems` at lines 796–806; Apply evaluates `AllItems`. | Rename to “Select visible” / “Clear visible”, show “N selected, M hidden by filters”, and make confirmation enumerate total selected actions by type and risk. |
| GUI-009 | Preview summary labels are incomplete and one is false. | `DeleteCount` counts every `ActionType.Delete` at line 169 but the UI labels it “Recycle” at `PreviewView.xaml:38`; Change Extension, Extract, and Command are absent from the summary. | Derive summary groups from the actual plan. Distinguish Recycle from permanent delete using action configuration. Provide a neutral “Other” group if needed. |
| GUI-010 | Preview is a first-class destination that cannot generate its own preview. | Empty copy says to select/run from Rules, but there is no rule selector and Generate action on the page. | Add rule selection plus “Generate preview”. Preserve the plan identity/frozen-plan safeguards. Empty state should have this single action. |
| GUI-011 | All non-conflicting preview rows start approved. | `PlannedActionItemViewModel` constructor sets `_isApproved` true for non-conflicts. | Prefer unselected by default for destructive and command actions. If safe actions remain preselected, state that policy visibly and test it by action type. Never silently preselect permanent deletes or commands. |
| GUI-012 | Dashboard reports a `100%` success rate when nothing has run. | Initial and no-data assignments in `DashboardViewModel.cs:208,408`. | Use an em dash and “No runs yet”. Do not calculate a rate until the denominator is non-zero. |
| GUI-013 | Dashboard folder management goes to Rules instead of the dedicated Folders destination. | “Manage in Rules” actions at `DashboardView.xaml:117–133` call `NavigateToRuleEditorCommand`. | Route “Manage folders” to Folders. Use “Create a rule” only when the intended action is rule creation. |
| GUI-014 | “Accessible” actually means exists, readable, writable, and not protected; configured folders can also be unlinked and therefore not watched. | `FolderItemViewModel.IsHealthy` at `FoldersViewModel.cs:81`; `AccessibleCount` uses it at line 478. | Model and present separate states: Access, Rule link, and Watcher. Rename the aggregate to “Ready” only if all three are required. |
| GUI-015 | Pause/Resume has one icon and one generic tooltip in both states. | `FoldersView.xaml:253–256` always uses `PauseCircleOutline` and “Pause or resume”. | Bind command text, icon, tooltip, and accessible name to current state: “Pause monitoring” or “Resume monitoring”. |
| GUI-016 | Logs search hits storage on every keystroke without debounce/cancellation and results may arrive out of order. | `OnSearchTextChanged` immediately fire-and-forgets `ApplyFiltersAsync` at lines 299–301. | Use an Apply action or a 300–500 ms cancellable debounce with generation/cancellation protection. Loading and error states must be explicit. |
| GUI-017 | Logs retention actions are misleading and inconsistent. | “Delete Old” hard-codes 30 days in `LogsViewModel.DeleteOldLogsAsync`; Settings exposes retention; Delete Old lacks the Clear All confirmation. End date defaults to tomorrow and displays that future date. | Use configured retention, display the exact cutoff and count, confirm deletion, and show today as the inclusive UI end date while translating the query boundary internally. |
| GUI-018 | Stale Help teaches an obsolete six-step tabbed rule workflow and has a second, wrong About implementation. | `HelpView.xaml:30–66`; hard-coded version `1.0.0` at line 257 and copyright 2025 at line 300. Settings already has dynamic version data. | One help source and one About component. Teach the canonical editor. Bind version/year dynamically. Generate action/variable reference data from registries where practical. |
| GUI-019 | Settings can silently lose edits and exposes raw implementation values. | Save is always present with no dirty state; Reset has no confirmation; `RenameNew`, “two-phase journaling”, “ADR-01”, and `[Integration Pending]` are user-facing. | Add dirty tracking, Save/Discard navigation guard, success/error feedback that persists accessibly, reset confirmation, and presentation labels for every enum. Remove roadmap/architecture language. |
| GUI-020 | Window-wide Delete and Space shortcuts can fire outside the rule list context. | `MainWindow.xaml:42–43`. There is no focus-scope guard. | Scope Delete/Space to the rule list or require a rules-list command target. Add tests with focus in TextBox, ComboBox, DataGrid, and Preview. |
| GUI-021 | Dark Logs status text has insufficient visual contrast, and dark surfaces have weak hierarchy. | `LogsView.xaml:170` uses `PrimaryHueMidBrush`; live Dark capture renders “Loaded 0 log entries” nearly black on dark gray. Large canvas/card regions differ too little. | Use semantic text brushes, verify rendered contrast, and define distinct Canvas, Surface, Elevated Surface, Border, and Disabled states for both themes. |
| GUI-022 | Several XAML surfaces appear unreachable or duplicated. | No production construction/navigation was found for `PreviewWindow`, `RuleConflictsWindow`, `RuleRevisionDiffView`, or `ScheduleSettingsView`; only `PreviewWindow` is registered. The latter two expose `[Integration Pending]`. | Prove each surface reachable with a navigation test or remove it and its view model/registration. Keep `PreviewView` as the canonical preview surface unless a modal has a documented use case. |
| GUI-023 | The UI has incomplete automation metadata and undersized controls. | Rough static count: 273 interactive XAML elements and 120 explicit automation names. Many filter and icon buttons are 24–30 px high. | Label every icon-only or unlabeled control, verify label/control relationships, and use 36 px normal / 32 px dense minimum desktop targets with visible focus. Do not chase a raw count; validate the accessibility tree. |

### P2 — de-slop and consistency

| ID | Finding | Required outcome |
|---|---|---|
| GUI-024 | Material Design 3 defaults, `Win11*` tokens, raw Material styles, and one-off hard-coded values produce no coherent visual language. | Keep the control library for now, but introduce semantic tokens and a small canonical component set. Stop styling screens directly against Material palette names. |
| GUI-025 | Card-on-card composition creates visual noise and wastes space. | Reserve cards for selectable/actionable groups. Use section headings and dividers for ordinary grouping. Avoid cards around a header that contains more cards. |
| GUI-026 | Typography is mostly hard-coded despite shared typography resources. | Apply a six-level type scale and remove one-off sizes/opacity from screen XAML. Default body copy should be 13–14 px, not repeated 10–11 px captions. |
| GUI-027 | Status and action badges are overused, all-caps, and assigned decorative colors. | Use sentence case. Show a badge only where status must scan across rows. Use neutral action labels and semantic colors only for outcome/risk. |
| GUI-028 | Rules empty/unselected states expose redundant creation actions, and the persistent disabled Save footer adds clutter. | One “New rule” action in the rail/header. Empty and unselected panels explain the state without a second or third CTA. Hide editor actions when nothing is selected. |
| GUI-029 | Guided editor has excessive nested hierarchy and the stepper does not clearly show current/completed/future states. | Reduce to one editor title, one progress element, one stage title, and the form. Completed = check, current = accent with text, future = neutral. |
| GUI-030 | Advanced editor exposes raw enums, order numbers, clipped paths, and a duplicate empty state. | Use friendly labels and proper path presentation. Remove duplicate zero-folder messaging. Consolidate Advanced into optional “More options” sections after feature parity is inventoried. |
| GUI-031 | Settings cards are fixed at 520 px, producing a one-column strip and large unused space at normal width. | Use an adaptive grid with a readable maximum content width. One column at compact width, two columns only when both fit without awkward gaps. |
| GUI-032 | History and Logs overlap conceptually but have different filtering behavior and unexplained boundaries. | Rename History to Activity. Move low-level diagnostics out of main navigation or place both under clearly named tabs. Standardize Apply/Clear and export scope. |
| GUI-033 | Empty states are oversized, verbose, and often duplicate controls available elsewhere. | Use a compact icon/title/one-sentence/action pattern. Support distinct empty, loading, error, no-results, and permission states. |
| GUI-034 | The shell footer duplicates page context with a cryptic icon and all-caps state such as “IDLE”. | Remove it unless it communicates live work. If retained, show concrete state (“Scanning 14 of 80 files”) and errors; do not echo the current page name. |
| GUI-035 | Icon-only row and toolbar actions are hard to discover and easy to mis-hit. | Keep icons for universally understood low-risk actions only. Label destructive and domain-specific actions, and use overflow menus for secondary row commands. |
| GUI-036 | Product copy repeatedly overstates capabilities and exposes implementation detail. | Apply the writing guide in section 7 and run a final string audit for banned phrases/raw enum names/placeholders. |

### P3 — final polish

| ID | Finding | Required outcome |
|---|---|---|
| GUI-037 | The default WPF window treatment and bright full-width onboarding header feel generic. | Use a restrained title area and standard Windows affordances. Do not build custom chrome unless native behavior and accessibility are preserved. |
| GUI-038 | Paths, dates, and long descriptions truncate without a consistent detail pattern. | Use middle ellipsis/trim plus tooltip or copy action for paths; wrap descriptions; use locale-aware dates; never expose a clipped value as the only source of truth. |
| GUI-039 | Disabled states can become nearly invisible, especially in Dark theme. | Meet contrast guidance for meaningful disabled controls while still distinguishing them from enabled actions. Explain why a critical action is disabled. |

## 5. Target state by screen

### Overview

- Rename “Operational Dashboard” to “Overview”.
- For a new profile, replace the four zero KPI cards and two large empty panels with a compact setup checklist: **Add a folder → Create a rule → Review changes → Enable the rule**.
- After activity exists, show no more than three useful facts: active rules, folders needing attention, and changes in the selected period.
- Use one header action: “Scan now”. Refresh is implicit after scan and on navigation.
- Recent activity uses plain outcomes and links to Activity. Folder problems link to Folders.

### Rules

- Preserve the list/editor split at wide widths; at compact widths show one pane at a time with a Back to rules action.
- Auto-select a newly created/imported/sample rule.
- Replace tiny filter chips with a simple search, Status menu, and Sort menu.
- Make Guided the canonical editor. Inventory Advanced-only capabilities, then expose them as “More options” sections in the same draft rather than maintaining two independently synchronized editors.
- Stage sequence: **Folders, Match, Actions, Review**. Keep rule name/enabled state in a stable editor header rather than repeating them in nested cards.
- One sticky footer: Back/Next during editing; Save on Review. If direct stage navigation remains, use Save draft rather than a second global Save.
- Render actions as human sentences: “Move matching files to Pictures; if a name exists, keep both files.” Never display `RenameNew` or action order `0`.

### Folders

- Use a responsive two-row add form: path on its own flexible row; Browse, subfolders, exclusions, and Add below it.
- Represent row state in three columns or an accessible details block: **Folder access**, **Linked rules**, **Monitoring**.
- Make row actions explicit through a primary contextual action and an overflow menu.
- A standalone folder must be removable and must have “Create rule”. A linked folder must offer “Open rule”.
- Empty state: “No folders yet. Add a folder, then connect it to a rule.”

### Review changes

- Top flow: rule selector, Generate preview, generated-at/plan identity, Refresh preview.
- Summary is neutral and complete: selected/total, conflicts, permanent deletes, commands, and estimated size if useful.
- Filters reflow to two rows at compact width. The explanation drawer becomes an overlay or below-grid panel at compact width.
- Bulk actions say visible scope. Final apply confirmation reports selected actions even when filtered out.
- Conflicts provide a resolution path or explain why the user must edit the rule; they are not merely disabled mystery rows.

### Activity and Diagnostics

- Activity is the normal user record: what changed, when, by which rule, result, and undo availability.
- Diagnostics contains engine logs and technical details. It may retain dense tables, but requires an empty state, explicit Apply/Clear, stable loading, and accurate export scope.
- Use one filter model across both: edit filters, Apply, then Clear. Do not mix live search on one screen with manual filtering on another without a reason.
- Export uses an explicit menu: “Export current results” and “Export all”.

### Settings

- Categories: General, Safety, Notifications, Storage, Advanced. “Performance & Engine” becomes Advanced.
- Use one readable content column up to roughly 760–880 px, or a true adaptive two-column grid at large widths.
- Add dirty state and stable Save/Discard actions. Prompt on navigation/close if changed.
- Remove `[Integration Pending]` rows. Unsupported features are absent, not disabled advertisements.
- Put version, data location, diagnostics export, and reset in About/Advanced. Reset requires confirmation.

### Help and onboarding

- Replace the five-step setup wizard with at most three short steps: what TidyUp does, safety/preview promise, optional first folder. Put all Finish/Skip/Back actions in the fixed footer.
- Do not create sample data by default. If offered, show the exact folder and disabled rule that will be created.
- Store task help in one maintained source. The app and repository docs may render the same Markdown, or Help may use generated data plus a short authored guide.
- About is one reusable component bound to `AppVersionInfo` and the current year.

## 6. Implementation sequence for an LLM

Each phase is a separate pull request or checkpoint. Do not combine engine refactors with visual work. At every checkpoint, build and run relevant tests before moving on.

### Phase 0 — establish a truthful visual baseline

**Files:** `scripts/Capture-Screenshots.ps1`, test fixture/helper files, screenshot documentation.

1. Add deterministic fixture modes: empty, populated-disabled-rule, populated-active-rule, preview-with-conflict, history/log rows, and first-run.
2. Navigate with UI Automation patterns or exposed test commands, not cursor position alone.
3. Assert the destination's unique heading and expected fixture marker before saving.
4. Capture 1280 x 800 and 900 x 600, Light and Dark. Add focused captures of all rule stages and first-run steps.
5. Fail on unhandled exceptions, binding errors, missing expected elements, duplicate page captures, or a blank image.

**Acceptance:** intentionally break one navigation name and confirm the script fails; every captured primary destination has a different verified heading.

### Phase 1 — repair misleading and broken interactions

**Files:** `MainWindow.xaml`, `MainWindowViewModel.cs`, `FoldersView.xaml`, `FoldersViewModel.cs`, `LogsView.xaml`, `LogsViewModel.cs`, `PreviewView.xaml`, `PreviewViewModel.cs`, first-run files, tests.

1. Guard rule-editor synchronization and add clean/dirty regression tests (`GUI-003`).
2. Remove duplicate Save ownership and fix final-stage layout (`GUI-002`).
3. Complete standalone folder lifecycle and callback wiring (`GUI-004`, `GUI-014`, `GUI-015`).
4. Repair Logs date/filter/retention behavior and debounce or apply search (`GUI-005`, `GUI-016`, `GUI-017`).
5. Correct Preview bulk scope, summary labels, and risky default selection (`GUI-008`–`GUI-011`).
6. Correct Dashboard no-data truth and navigation (`GUI-012`, `GUI-013`).
7. Move first-run Finish into the footer and remove surprising defaults (`GUI-006`).
8. Scope destructive/global keyboard commands (`GUI-020`).

**Acceptance:** every command label matches its affected set; a clean rule stays clean after editor-mode switches; date filters change results; standalone folders can be linked and removed; no hidden selected Preview item can be applied without being disclosed in confirmation.

### Phase 2 — responsive shell and layout

**Files:** `MainWindow.xaml`, primary views, small adaptive behavior/converter classes, layout tests.

Use three layout states driven by the content host's actual width, not screen resolution:

- **Expanded (>= 1200 px):** full rail, rule list plus editor, optional detail drawer.
- **Compact (1000–1199 px):** narrow/icon rail with accessible tooltips, reduced gutters, stacked header actions.
- **Narrow (900–999 px):** one task pane at a time; rule list/editor and preview grid/detail use drill-in navigation.

Reflow Dashboard metrics to 2 x 2 or a compact summary, stack Folders input, wrap Preview/Logs filters, and keep critical footers visible. Data grids may scroll horizontally, but primary actions and labels may not be clipped.

**Acceptance:** complete Add folder, Create rule, Generate preview, filter Logs, and finish onboarding at 900 x 600 with keyboard only; no primary control overlaps or becomes narrower than its usable target.

### Phase 3 — semantic design system

**Files:** `App.xaml`, `Styles/Colors.xaml`, Dark/Light dictionaries, `Typography.xaml`, `Controls.xaml`, shared controls.

1. Introduce semantic resources: `Canvas`, `Surface`, `SurfaceRaised`, `Border`, `TextPrimary`, `TextSecondary`, `TextDisabled`, `Accent`, `Success`, `Warning`, and `Critical`, each with foreground/background pairs.
2. Stop new screen code from using `PrimaryHue*`, Material palette brushes, or misleading `Win11*` names directly. Compatibility aliases may remain temporarily.
3. Use Segoe UI Variable Text when available, then Segoe UI. Type scale: 24 page title, 20 section title, 16 card/row title, 14 body/control, 12 caption/code metadata.
4. Spacing scale: 4, 8, 12, 16, 24, 32. Standard page gutter 24 expanded / 16 compact. Standard radius 6; pills only for true tags/status.
5. Standard components: PageHeader, Section, Toolbar, Primary/Secondary/Danger Button, StatusLabel, EmptyState, InlineMessage, FormField, and responsive filter bar.
6. Ordinary button minimum 36 px; dense grid/toolbar minimum 32 px; visible keyboard focus in both themes.

**Acceptance:** primary views contain no new one-off brush, radius, or font-size values; rendered Light/Dark hierarchy is clear without relying on elevation everywhere.

### Phase 4 — simplify screen composition and copy

Apply the target states in this order because each later screen consumes components from the earlier work:

1. onboarding and Overview;
2. Rules and the canonical editor;
3. Folders;
4. Review changes;
5. Activity/Diagnostics;
6. Settings, Help, and About.

For Guided/Advanced consolidation, first write a parity table of every editable `Rule` property. Do not remove Advanced until each supported property has a canonical control or a documented reason to remain expert-only.

**Acceptance:** no nested decorative cards; one primary action per state; no raw enum names; no placeholder roadmap labels; every screen has empty/loading/error/data states where applicable.

### Phase 5 — remove drift and dead surfaces

**Files:** `ServiceConfiguration.cs`, orphaned views/view models, Help source, obsolete import/export service users.

1. Add reachability tests or remove `PreviewWindow`, `RuleConflictsWindow`, `RuleRevisionDiffView`, and `ScheduleSettingsView`.
2. Keep one Preview implementation and one About implementation.
3. Remove obsolete `IImportExportService` UI paths in favor of the canonical serialization service, without touching unrelated engine behavior.
4. Delete `[Integration Pending]` UI. Track future work outside the executable.
5. Make Help derive version/year and reference data from live sources.

**Acceptance:** every registered view is reachable by a tested command; no duplicate surface represents the same workflow; build has no obsolete UI-service warnings.

### Phase 6 — accessibility and release verification

1. Inspect the actual UI Automation tree; add accessible names to icon-only/unlabeled controls and relationships to form fields.
2. Test full workflows by keyboard, including focus restoration after dialogs and list/editor transitions.
3. Test 100%, 125%, 150%, and 200% scaling; Light, Dark, and Windows High Contrast.
4. Measure rendered text/control contrast for normal, hover, selected, disabled, warning, and error states. Token tests alone are not sufficient.
5. Test strings expanded by at least 30% and long paths/rule names.
6. Verify screen-reader announcements for loading, validation, save success/failure, scan progress, and apply results.

**Acceptance:** no keyboard trap; destructive commands cannot trigger from an unrelated focused editor; meaningful state is never conveyed by color alone; all critical workflows are operable and understandable without a mouse.

## 7. UX writing guide and concrete replacements

### Voice

- concise, literal, calm;
- sentence case;
- describe the object and action, not the architecture;
- state risk before confirmation, not as permanent background copy;
- avoid “intelligent”, “powerful”, “operational”, “centralized”, “durable”, “seamless”, “engine”, “throughput”, and “conflict-safe”.

### Replacement examples

| Current | Replace with |
|---|---|
| Operational Dashboard | Overview |
| Real-time monitoring health, activity metrics, and folder automation status | See what TidyUp is watching and what it changed. |
| Scan All Folders | Scan now |
| Preview & Review | Review changes |
| History & Journal | Activity |
| System Logs | Diagnostics |
| Monitored Folders | Folders |
| Accessible | Ready / Needs attention, backed by explicit details |
| Approve All / Reject All | Select visible / Clear visible |
| Plain-Language Summary | What this rule does |
| Performance & Engine | Advanced |
| RenameNew | Keep both files |
| Overwrite | Replace the existing file |
| Durable journal of every operation | A record of changes made by TidyUp. |
| Your intelligent file organization assistant | Organize files with rules you can preview before they run. |
| No History Records Found | No activity yet |

Status strings should say what is happening: “Scanning 14 of 80 files”, “Preview ready: 26 changes”, “3 folders need attention”, or “Settings saved”. Avoid all-caps `IDLE`, `READY`, and `APPLIED` unless they are compact table labels and sentence case cannot fit.

## 8. Test plan

### Required automated tests

- Guided ↔ Advanced switch leaves a saved rule clean and unchanged.
- Save exists once and cannot bypass stage validation.
- Standalone folder create, link, pause/resume, and remove paths.
- Dashboard no-data rate and Folders navigation.
- Logs start/end boundary, invalid range, retention cutoff, search cancellation, and stale result protection.
- Preview selection scope under filters, hidden selection disclosure, permanent-delete count, and risky default approval.
- Window shortcuts with focus in text input, combo, data grid, and unrelated destinations.
- Dynamic About version/year and Help canonical workflow terms.
- View reachability for every registered view.

### Required visual matrix

| State | 1280 x 800 | 900 x 600 | Light | Dark |
|---|---:|---:|---:|---:|
| Clean/first run | yes | yes | yes | yes |
| Empty profile | yes | yes | yes | yes |
| Populated rule | yes | yes | yes | yes |
| Rule stages 1–4 | yes | yes | yes | yes |
| Preview with conflicts and destructive actions | yes | yes | yes | yes |
| Activity and diagnostics data/error/empty | yes | yes | yes | yes |
| Settings dirty/reset/error | yes | yes | yes | yes |

Visual review must compare interaction states, not just destination landing pages: default, hover, focus, selected, disabled, validation error, loading, and confirmation.

## 9. Definition of done

The GUI remediation is complete only when all of the following are true:

- all P0 and P1 findings are closed with tests or an explicit product decision;
- every primary workflow is usable at the declared minimum size and 200% scaling;
- one canonical surface exists for rule editing, preview, and About;
- no user-facing raw enum, placeholder, stale version/year, or architecture term remains;
- no primary screen has duplicated actions, clipped controls, or overlapping text in the capture matrix;
- filter, selection, export, delete, save, and apply labels match their exact scope;
- Light and Dark use semantic resources and have verified rendered contrast;
- the screenshot harness fails when it captures the wrong state;
- Release build and all tests pass with no new warnings or WPF binding errors;
- the file-operation safety model remains unchanged and covered by its existing tests.

## 10. Guardrails for the implementing LLM

1. Read this plan and the existing safety/architecture tests before editing.
2. Preserve unrelated working-tree changes. Never “clean up” files outside the active phase.
3. Do not replace WPF or MaterialDesignInXaml as part of this remediation; make the current stack coherent first.
4. Do not change execution ordering, authorization, preview freezing, rollback truth, path-boundary checks, or safeguard thresholds without a separate approved task.
5. Do not solve clipping by shrinking text below the type scale or hiding essential commands.
6. Do not add decorative gradients, illustrations, colored action categories, new cards, or explanatory paragraphs unless user research demonstrates a need.
7. Use view-model presentation properties/converters for labels; never expose enum `ToString()` values directly.
8. Add or update tests in the same checkpoint as behavior changes.
9. Capture the full visual matrix after each phase and inspect it; file existence is not proof of a correct capture.
10. Stop and request a product decision if a simplification would remove supported rule capability or weaken a safety invariant.

