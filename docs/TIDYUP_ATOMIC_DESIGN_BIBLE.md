# TidyUp atomic design bible

**Status:** normative  
**Version:** 1.0  
**Applies to:** every WPF surface, including dialogs, tray menus, setup, empty/error states, and future features  
**Companion:** `GUI_REMEDIATION_PLAN_2026-11-04.md`

This document is a contract, not inspiration. **MUST**, **MUST NOT**, **SHOULD**, and **MAY** have their RFC-style meanings. A pull request that violates a MUST needs a written, time-bounded exception in its description and a design-system follow-up issue.

## 1. Design posture

TidyUp is a calm Windows file utility. It is not an analytics dashboard, a marketing page, or a showcase for a component library.

The interface exists to answer four questions:

1. What is TidyUp watching?
2. What will this rule do?
3. What changes are selected?
4. What did TidyUp change?

If an element does not help answer one of those questions or complete the current task, remove it.

## 2. The dependency law

The only permitted dependency direction is:

```text
theme palettes
    ↓
foundations
    ↓
atoms
    ↓
molecules
    ↓
organisms
    ↓
views/pages
```

### LAW-001 — downward dependencies only

- A lower layer MUST NOT reference a higher layer.
- Foundations MUST contain values only: colours, brushes, sizes, spacing, radii, durations, and type families.
- Atoms MUST NOT reference application controls, views, view models, repositories, or services.
- Molecules MAY compose atoms and framework controls. They MUST NOT know a screen-specific view model.
- Organisms MAY compose atoms and molecules. They MUST receive state and commands through dependency properties, items, templates, or ordinary inherited data context.
- Views compose organisms and bind them to view models. Business behavior remains in view models/services.

### LAW-002 — no parallel design systems

New work MUST use `Ds*` resources and the components in this document. Legacy `Win11*`, `MaterialDesign*`, and one-off screen styles are migration inputs, not acceptable APIs for new screen work.

Do not create `NewButtonStyle`, `ModernCard`, `BetterPageHeader`, or a second version of an existing component. Improve the canonical component or document why its responsibility differs.

### LAW-003 — no screen-specific behavior in shared components

A shared control MUST NOT import a view model type, resolve a service, navigate, save, delete, scan, or execute files. It exposes properties and commands; the consuming view supplies behavior.

## 3. File system and naming contract

```text
TidyUp/Styles/Colors.xaml                       light semantic palette
TidyUp/Styles/Colors.Dark.xaml                  dark semantic overlay
TidyUp/Styles/DesignSystem/Foundations.xaml     non-colour primitive tokens
TidyUp/Styles/DesignSystem/Atoms.xaml           indivisible styles
TidyUp/Controls/Molecules/                      reusable small compositions
TidyUp/Controls/Organisms/                      responsive task/layout compositions
TidyUp/Views/                                   pages and dialogs
```

- Semantic resource keys use `Ds` plus role: `DsTextPrimaryBrush`, `DsSpace16`, `DsButton.Primary`.
- Components use nouns: `SectionHeader`, `InlineMessage`, `AdaptiveMetricGrid`.
- A name MUST describe responsibility, not appearance. Use `SectionHeader`, not `PrettyHeader`; `Critical`, not `Red`.
- Version suffixes (`V2`, `New`, `Legacy`) are forbidden in canonical component names.

## 4. Foundation laws

### LAW-010 — no raw colour outside a theme palette

Hex, RGB, named system colours, and `Brushes.*` MUST appear only in `Colors.xaml` and `Colors.Dark.xaml`, except transparent test fixtures. Components consume semantic brushes.

Semantic roles:

| Role | Resource | Purpose |
|---|---|---|
| Canvas | `DsCanvasBrush` | App/page background |
| Surface | `DsSurfaceBrush` | Ordinary contained region |
| Subtle surface | `DsSurfaceSubtleBrush` | Row or low-emphasis grouping |
| Raised surface | `DsSurfaceRaisedBrush` | Menus/dialogs where elevation is meaningful |
| Border | `DsBorderBrush` | Ordinary separation |
| Strong border | `DsBorderStrongBrush` | Focused/interactive boundary |
| Primary text | `DsTextPrimaryBrush` | Main content |
| Secondary text | `DsTextSecondaryBrush` | Supporting content |
| Disabled text | `DsTextDisabledBrush` | Unavailable content only |
| Accent | `DsAccentBrush` | Current state and primary action |
| Success | `DsSuccessBrush` | Completed/safe outcome |
| Warning | `DsWarningBrush` | User attention required |
| Critical | `DsCriticalBrush` | Failure, destructive risk, destructive action |

Purple, teal, or category colours are not semantic states. Do not use them to make a screen “more visual”.

### LAW-011 — light/dark key parity

Every key in the light palette MUST exist in the dark overlay and vice versa. Adding a light-only token is a build-breaking defect.

### LAW-012 — the four-point spacing scale is closed

Allowed spacing values are `0, 4, 8, 12, 16, 24, 32` device-independent pixels. A new value requires a foundation change and a documented repeated need.

- Related label/control gap: 4 or 8.
- Items inside a molecule: 8 or 12.
- Sections inside an organism: 16 or 24.
- Page gutter: 24 expanded, 16 compact.
- Do not use margin to compensate for a broken parent layout.

### LAW-013 — radii are restrained

- 4: tags, rows, small contained elements.
- 6: standard surfaces and controls.
- 8: large dialog/special surface maximum.
- Full pills are reserved for a true tag or status. Metric icons and ordinary buttons MUST NOT be circular decoration.

### LAW-014 — fixed dimensions require a reason

Fixed width is permitted for icons, compact controls, and bounded dialogs. Text-bearing containers MUST use flexible width, wrapping, minimums, and maximums. A fixed card width used to simulate a responsive grid is forbidden.

## 5. Typography laws

### LAW-020 — one type scale

| Role | Size | Weight | Atom |
|---|---:|---|---|
| Page title | 24 | Semibold | `DsText.PageTitle` |
| Section title | 16 | Semibold | `DsText.SectionTitle` |
| Body | 14 | Regular | `DsText.Body` |
| Emphasized body | 14 | Semibold | `DsText.BodyStrong` |
| Label | 14 | Semibold | `DsText.Label` |
| Caption/metadata | 12 | Regular | `DsText.Caption` |
| Metric value | 24 | Semibold | `DsText.Metric` |

- Page XAML MUST NOT invent font sizes.
- Ten- and eleven-pixel helper copy is forbidden.
- Bold is not a substitute for hierarchy; prefer semibold.
- Body paragraphs MUST wrap and use a readable line height.
- Paths and technical identifiers MAY use `DsText.Code`; ordinary prose MUST NOT.

### LAW-021 — one H1

Every destination has exactly one Level 1 heading. Sections use Level 2. Visual size and automation heading level MUST agree.

### LAW-022 — secondary text remains readable

Do not lower opacity to create hierarchy. Use `DsTextSecondaryBrush`. Opacity stacking creates unpredictable contrast in Dark and High Contrast themes.

## 6. Control laws

### LAW-030 — target sizes

- Standard text button: minimum height 36.
- Dense toolbar/grid button: minimum height and width 32.
- Comfortable/high-risk action: minimum height 44 where layout permits.
- Icon-only buttons require an accessible name and tooltip.
- A 24–28 px clickable target is forbidden.

### LAW-031 — one action hierarchy

Each state has at most one primary filled button. Secondary actions are outlined or ghost. Destructive actions use the danger atom only when destruction is the action—not merely because the surrounding state contains an error.

Two buttons with the same verb and outcome in one view are a defect.

### LAW-032 — icons do not carry meaning alone

An unfamiliar/domain action needs visible text. Icons MAY accompany labels. Icon-only use is limited to conventional actions such as close, refresh, search, and overflow, and still requires an accessible name and tooltip.

### LAW-033 — disabled actions explain themselves

If a critical action is disabled, nearby text or a tooltip MUST state the unmet condition. Disabled controls MUST remain identifiable; near-invisible content is not acceptable.

### LAW-034 — enum values are never UI copy

Views MUST NOT display `Enum.ToString()`. Every enum exposed to a user has a presentation model with label and, when necessary, a concise description. Example: `RenameNew` becomes “Keep both files”.

## 7. Composition laws

### Atoms

Atoms are indivisible styles and values. Current canonical atoms live in `Styles/DesignSystem/Atoms.xaml`:

- text roles;
- primary, secondary, ghost, danger, and icon buttons;
- panel/subtle surfaces;
- neutral tags;
- empty-state icon badge;
- divider.

An atom has no app-specific copy, command, collection, or domain state.

### Molecules

Molecules combine a few atoms into one small semantic unit.

| Molecule | Responsibility | Forbidden responsibility |
|---|---|---|
| `PageHeader` | One page title, subtitle, action slot | Page layout, scrolling, navigation |
| `SectionHeader` | Level 2 title, optional description/action | Owning a card or section padding |
| `StatusCard` | One label/value/supporting fact | Acting as a dashboard within a dashboard |
| `EmptyStateControl` | Icon, short state, one primary recovery action | Generic instructional essay or multiple workflows |
| `StatusBadge` | Compact row status | Decorative action categorisation |

### LAW-040 — molecule scope

A molecule SHOULD fit in one conceptual sentence. If its API needs many unrelated properties, split it or promote a real task composition to an organism.

### Organisms

Organisms coordinate multiple molecules or a meaningful responsive region.

| Organism | Contract |
|---|---|
| `AdaptiveMetricGrid` | Equal-width metric molecules; reduces columns before the minimum item width is violated |
| `AdaptiveSplitPanel` | Weighted two-region layout; stacks regions below a content-width threshold |
| A rule stage | Form molecules for one bounded step; receives a draft and commands |
| A filter toolbar | Fields, result scope, Apply/Clear, and responsive wrapping |

### LAW-041 — organisms own layout, not business truth

An organism MAY choose stacking, columns, spacing, and detail placement. It MUST NOT calculate success rate, decide whether a delete is safe, infer watcher health, or execute commands without an injected command.

### LAW-042 — no card nesting

A surface MAY contain rows or sections. It MUST NOT contain decorative cards whose primary content is another card. Use spacing and dividers. A card/surface is justified only if it is independently selectable, actionable, movable, or semantically separate.

## 8. Responsive laws

### LAW-050 — content width, not screen width

Breakpoints are determined from the available content host after the navigation rail, not `SystemParameters.PrimaryScreenWidth`.

Canonical modes:

- **Narrow: 900–999** — one task pane at a time, stacked controls, icon rail allowed with accessible labels.
- **Compact: 1000–1199** — reduced gutters and stacked toolbars where needed.
- **Expanded: >= 1200** — multi-pane layouts when each pane retains its minimum readable width.

### LAW-051 — reflow before truncation

The response order is:

1. wrap or stack actions;
2. reduce columns;
3. collapse a secondary pane behind explicit navigation;
4. allow horizontal scrolling for genuine tabular data only;
5. truncate non-critical metadata with a tooltip/copy path.

Never shrink typography or controls to preserve a column count.

### LAW-052 — primary actions stay visible

Save, Apply, Finish, confirmation, and cancellation actions MUST remain visible without scrolling the content body. Use a stable footer when the body can scroll.

## 9. State laws

### LAW-060 — every data region has five states

Any asynchronously loaded or filterable region defines:

1. loading;
2. data;
3. genuine empty;
4. no filter results;
5. error/permission failure.

Do not use the same “No items” message for all five.

### LAW-061 — empty states are short

An empty state contains:

- one modest icon;
- a 2–5 word title;
- one sentence explaining the state;
- zero or one primary recovery action;
- an optional secondary diagnostic action only for errors.

It MUST NOT repeat actions already adjacent to it or fill most of the screen merely because data is absent.

### LAW-062 — labels match exact scope

“All” means all. “Selected” means selected. “Visible” means the current filtered result. Export, selection, delete, clear, approve, and apply labels MUST disclose their exact scope.

### LAW-063 — never manufacture reassuring data

No activity is an em dash or “No runs yet”, never `100%`. Unknown, unavailable, not configured, paused, inaccessible, unhealthy, and error are different states.

## 10. Colour and status laws

### LAW-070 — state colour is scarce

- Accent: current selection and primary action.
- Success: completed positive outcome.
- Warning: attention/risk that can proceed.
- Critical: failure or destructive action.
- Neutral: everything else.

Do not assign Move, Copy, Rename, Archive, and Command separate decorative hues.

### LAW-071 — colour never acts alone

Every coloured state has text, icon shape, or both. Selection has a non-colour affordance such as border, indicator, check, or weight.

### LAW-072 — contrast is rendered, not assumed

Token names and unit tests do not prove contrast. Release review measures rendered default, hover, focus, selected, disabled, warning, critical, and error states in Light, Dark, and High Contrast.

## 11. Content laws (“de-AI-slop”)

### LAW-080 — literal language

Use the shortest accurate task language. Ban marketing and architecture filler: “intelligent”, “powerful”, “operational”, “centralized”, “seamless”, “robust”, “durable”, “engine”, “throughput”, “two-phase”, and ADR references.

### LAW-081 — descriptions earn their space

A title that already explains a control does not need a sentence beneath it. Helper text exists only to prevent a likely error or clarify a non-obvious consequence.

### LAW-082 — verbs name the result

Prefer “Create rule”, “Scan now”, “Review changes”, “Save settings”, “Remove folder”, and “Export current results”. Avoid vague “Continue”, “Manage”, “Process”, or “Submit” when a precise result is known.

### LAW-083 — sentence case

Headings, buttons, tags, statuses, and table labels use sentence case. All caps are reserved for genuine codes, not `READY`, `IDLE`, or `APPLIED` decoration.

## 12. Accessibility laws

### LAW-090 — keyboard parity

Every pointer action is keyboard accessible. Focus order follows visual/task order. Focus returns to a logical initiator after a dialog or drill-in panel closes.

### LAW-091 — focus is visible

Every interactive atom has a visible focus state in Light, Dark, and High Contrast. Removing the focus visual is forbidden.

### LAW-092 — names and relationships

- Icon-only controls have `AutomationProperties.Name`.
- Form controls have a programmatic label.
- Headings use correct automation levels.
- Live progress, validation, save result, and execution result are announced.

### LAW-093 — shortcuts are scoped

Delete, Space, Enter, and letter shortcuts MUST NOT be window-global when focus can be inside text entry, a grid, or another workflow. Commands are scoped to the owning control or validate the focused context.

## 13. Motion and elevation laws

### LAW-100 — motion explains change

Motion MAY reveal a drawer, show progress, or preserve spatial context. Decorative entrance animation, bouncing, pulsing idle controls, and staggered card animation are forbidden. Respect Windows reduced-motion settings.

### LAW-101 — elevation is rare

Use elevation for menus, dialogs, and a surface temporarily above another. Static page sections use border/contrast, not shadows. More than two elevation levels in one window is a defect.

## 14. Current working reference implementation

The Overview vertical slice proves the dependency chain:

```text
Ds semantic palette + foundation tokens
    ↓
DsText.*, DsButton.*, DsSurface.* atoms
    ↓
PageHeader, SectionHeader, StatusCard, EmptyStateControl molecules
    ↓
AdaptiveMetricGrid + AdaptiveSplitPanel organisms
    ↓
DashboardView (Overview page)
```

### Usage example

```xml
<organisms:AdaptiveMetricGrid MinimumItemWidth="210"
                              HorizontalSpacing="8"
                              MaximumColumns="4">
    <controls:StatusCard Title="Active rules"
                         Value="{Binding ActiveRuleCount}"
                         Subtitle="{Binding RuleSummary}"
                         Icon="FilterOutline"/>
</organisms:AdaptiveMetricGrid>
```

```xml
<Border Style="{StaticResource DsSurface.Panel}">
    <Grid>
        <molecules:SectionHeader Title="Recent activity"
                                 Description="The latest actions completed by rules">
            <Button Content="View activity"
                    Style="{StaticResource DsButton.Ghost}"
                    Command="{Binding ViewActivityCommand}"/>
        </molecules:SectionHeader>
    </Grid>
</Border>
```

## 15. Component admission process

Before adding a component, answer in its pull request:

1. Which repeated semantic problem does it solve?
2. Why are atoms or an existing molecule insufficient?
3. Which layer owns it and why?
4. What are its empty, disabled, error, keyboard, Dark, and High Contrast states?
5. Can its API be demonstrated without importing a screen view model?

Reject the component if it is used once, named by appearance, hides screen-specific behavior, or merely wraps a `StackPanel` without establishing a durable contract.

## 16. Review gate

A UI pull request is not complete until all answers are yes:

- Does dependency flow downward only?
- Are all colours semantic resources and all spacing values on the scale?
- Does the screen have exactly one primary action for the current state?
- Are visible labels literal, sentence case, and free of raw enums/implementation language?
- Does the layout reflow at 900 x 600 without shrinking text or targets?
- Are loading, empty, no-results, error, and data states distinct?
- Are keyboard focus, accessible names, and heading levels correct?
- Does Dark mode preserve hierarchy and rendered contrast?
- Does the component reuse canonical atoms/molecules instead of creating a near-duplicate?
- Have screenshot, build, test, and WPF binding-error checks passed?

If any answer is no, the change is not ready.
