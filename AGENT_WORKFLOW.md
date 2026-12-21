# Agent-Assisted Development Workflow - RoadGame

This document defines how coding agents are used on RoadGame. `Agents.md` holds the binding rules; this document explains the operating procedure, the agent roster, and the cheapest way to run each task.

## 1. Why This Workflow Exists

RoadGame needs faster implementation without losing the discipline that produced Phases 1 to 3. The previous rule "the user writes every line" protected quality but capped throughput. The replacement keeps the parts that produced quality (approved design, strict constraints, structured review, bilingual records) and delegates typing to specialized agents.

Authority stays with the user. Agents execute inside an approved plan; they never decide what the game should do.

## 2. Role Split

- User: owns game design, feature scope, algorithm choice, data ownership decisions, final code review, Unity Editor work, play testing, and every Git commit.
- `roadgame-lead` (primary): keeps context current, runs the coaching steps, writes the plan request, delegates to the right subagent, collects reports, triggers the compile check, reads the Unity console, updates `note.md`, and stops the run when the plan is unclear. It is the project default agent, set in `.opencode/opencode.json`. It cannot edit code and cannot launch subagents outside this roster. It may use Unity MCP only to read Editor state, import scripts under `Assets/2.Script/` to compile, and read or clear the console; it never edits Unity assets and never drives Play mode. In an autonomous run it also approves the plan and owns the intermediate review stops; see 3.1 and 3.2.
- `roadgame-planner`: read-only. Converts an approved task into a file-level plan with data flow, risks, and a Unity test plan. Has no Unity MCP access.
- `roadgame-implementer`: writes C# only under `Assets/2.Script/`, only inside the approved plan. May use Unity MCP only to import its changed scripts for compilation and to read Editor state and the console.
- `roadgame-reviewer`: read-only. Applies the structured checklist to the diff and reports findings without fixing them. May read Editor state and the console through Unity MCP to verify compile claims; cannot import or change anything.
- `roadgame-researcher`: read-only. Answers version-sensitive Unity, URP, Input System, package, and C# questions from current official sources. Cannot edit files, run shell commands, or call Unity MCP.
- `roadgame-debugger`: diagnoses compile and runtime failures from console evidence, then applies one minimal fix inside `Assets/2.Script/`. May use Unity MCP to read Editor state and the console, trigger compilation of scripts under `Assets/2.Script/`, and verify the fix. Never runs a .NET build against the Unity-generated projects.
- `roadgame-docs-sync`: keeps English and Vietnamese documentation pairs equivalent. Never touches code, `note.md`, or Unity MCP.
- `roadgame-lookup`: read-only. Answers cheap codebase questions in one pass: a file path, a symbol definition, a call site, a prefab or inspector reference when the area is already known. It never edits files, never runs shell commands, never calls Unity MCP, and is not used for wide multi-directory sweeps.

Permissions are enforced in `.opencode/agents/*.md` frontmatter, not by good intentions. The lead may only edit `note.md`; the planner, reviewer, researcher, and `roadgame-lookup` cannot edit anything; the implementer and debugger cannot write outside `Assets/2.Script/` or touch `.meta` files; the docs agent cannot touch `Assets/` or `note.md`. Every agent denies `unity_*` first, then the lead, implementer, and debugger allow only `unity_Unity_ManageEditor` (`Action: GetState`), `unity_Unity_ManageAsset` (`Action: Import` on paths under `Assets/2.Script/` only), `unity_Unity_ReadConsole`, and `unity_Unity_GetConsoleLogs`; the reviewer allows only `unity_Unity_ManageEditor` with `Action: GetState` and the two console readers. No agent uses Unity MCP to create, modify, rename, move, or delete assets, scenes, prefabs, or `.meta`, and no agent calls Play, Pause, Stop, tag, or layer actions through it.

Model assignment follows the same specialization principle. `roadgame-researcher.md`, `roadgame-docs-sync.md`, and `roadgame-lookup.md` use `vilao/occ/claude-haiku-5-5`. The lead, planner, implementer, reviewer, and debugger use `vilao/chib/deepseek-v4.1-flash`. OpenCode V2 does not send per-agent `temperature` or `tools` fields; do not add them. Tool access is expressed only through `permissions`.

## 3. The Five Gates

Every task passes through these gates in order. Do not skip a gate because the task looks small. Section 3.1 replaces Gate 3 and the intermediate review stops inside an autonomous run; Section 3.2 explains how that run fans out into parallel slices.

Gate 1, Thinking. Run Steps 1 and 2 of `.agents/skills/code-thinking-coach/SKILL.md`. The user states the goal, inputs and outputs, persistent versus temporary state, edge cases, data structures, and the owner of each responsibility. The assistant critiques and asks questions. No plan is written yet.

Gate 2, Planning. Launch `roadgame-planner` with the agreed design, the file paths already suspected, and the scope limit. The planner returns the ordered plan, constraint check, risks, and Unity test scenarios.

Gate 3, Approval. The user reads the plan and approves, edits, or rejects it. Approval is explicit. An implementer run without an approved plan is a failed run.

Gate 4, Implementation and Review. Launch `roadgame-implementer` with the approved plan verbatim. When it stops, trigger a compile through Unity MCP: clear the console with `unity_Unity_ReadConsole`, import every changed `.cs` path with `unity_Unity_ManageAsset` and `Action: Import`, poll `unity_Unity_ManageEditor` with `Action: GetState` until `IsCompiling` and `IsUpdating` are both false, then read errors and warnings with `unity_Unity_ReadConsole`. If compile errors appear, launch `roadgame-debugger` with the console text before considering another implementer pass; the debugger verifies its fix with the same compile check. If warnings are new, report them. If the Unity MCP bridge is unavailable or the Editor is closed, stop and ask the user to focus Unity and report the console text. Then launch `roadgame-reviewer` on the resulting diff. Fix findings with a second, narrow implementer run that receives only the findings, not the whole plan again. Re-review only the changed parts. Inside an autonomous run Gate 4 fans out into swarm slices; see 3.2.

Gate 5, Close. The user runs the Unity test scenarios and reports observations. Then update `LEARNING_LOG.md` and `LEARNING_LOG.vi.md`, sync the other documents through `roadgame-docs-sync`, record the run in `note.md`, and let the user commit with Conventional Commits.

### 3.1 Autonomous Run Mode

Trigger: the user's request contains `auto`, `tự động`, or `không cần tôi review`. Without a trigger, the five gates run unchanged, including Gate 3 approval by the user.

The trigger replaces Gate 3 approval and the intermediate review stops. It does not replace design authority, the Unity play test checkpoint, or the guardrails in Section 6.

Method:

1. Read `handover.md` and only the files the task touches.
2. Launch `roadgame-planner` with the user's request, the suspected files, and the scope limit.
3. If the plan reports a decision that belongs to the user, stop and ask once, with every question batched into a single message.
4. Approve the plan yourself: check it against `Agents.md` Section 2, the scope lock, and the review checklist. Record the approval in `note.md` with the `AUTO` marker before any code exists.
5. Launch `roadgame-implementer` with the approved plan verbatim.
6. Launch `roadgame-reviewer` on the diff. Send the findings to one narrow implementer run, then re-review only the changed parts. Two review rounds maximum.
7. Trigger the compile check through Unity MCP and read console errors and warnings. If compilation fails, launch `roadgame-debugger` with the console text, re-review the fixed part, and repeat until the console is clean, without asking for approval.
8. Stop exactly once for the Unity play test checkpoint: ask the user to run the plan's play test scenarios and report the observations and any runtime console output. If the Unity MCP bridge was unavailable so compile could not be triggered, ask for the console text at this same stop.
9. On a runtime failure, launch `roadgame-debugger` with the console text, then re-review the fixed part and resume without asking for approval.
10. Close: documentation sync, learning log entries, and the `note.md` run record with the `AUTO` marker.
11. Report the plan that was approved, the files changed, the review verdict, the compile result from the Unity console, what Unity play tests verified, what is still unverified, and what the user must do next.

Hard stops inside an autonomous run: design decision, balance number, new system or package, scene or prefab wiring, public signature change outside the plan, diff outside the plan's file list, second failure on the same error, and a third review round. Autonomy never grants a commit or a push.

### 3.2 Swarm Execution Inside an Autonomous Run

Swarm applies only inside an approved autonomous run. Outside it, the sequential gates stay unchanged.

1. Slice the plan by file. Each slice names the files it owns and the ordered steps it executes.
2. Detect overlap before launching anything. A slice that shares a file with another slice moves to a later sequential round.
3. Fan out writers. One `roadgame-implementer` per slice in the same round, each receiving its slice verbatim plus the shared constraint list. Never include another slice's files in the scope.
4. Fan out reviewers. One `roadgame-reviewer` per slice in the same round, each scoped to its slice's diff and the plan excerpt it implements. A reviewer never reviews or fixes another slice.
5. Merge. `roadgame-lead` builds one diff map, lists every finding by slice, and routes the findings to one integration implementer run that owns only the files the findings name.
6. Integration review. One reviewer pass on the merged result, scoped to the changed parts and to any shared public surface the slices touched.
7. Compile check and play test. One Unity MCP compile pass and one play test stop for the whole swarm, never one per slice.

Swarm rules:

- No two slices own the same file in the same round. Overlap means sequential.
- Never run the planner and a writer in the same round.
- A slice that hits a hard stop stops the whole round. Do not let the other slices keep writing into an unapproved design.
- There is no fixed parallelism cap. The lead sizes the swarm by the plan's slices, and split only where the plan already proved the slices independent.
- One `note.md` entry per swarm round: slices, files per slice, verdicts, and what was merged.

## 4. Prompt Recipes

Planner:

```text
Use the roadgame-planner subagent.
Goal: <one sentence>.
Approved design: <bullet list of the decisions from Gate 1>.
Scope: only Assets/2.Script/<file>.cs unless you can prove another file must change.
Constraint reminders: <the two or three rules that actually apply>.
Return the file-level plan only. Do not write C#.
```

Implementer:

```text
Use the roadgame-implementer subagent with this approved plan:
<plan text copied verbatim>
Run the Unity MCP compile check on the changed scripts after editing.
Stop after editing and verifying compile. Do not run Git commands beyond diff and status.
Report files changed, deviations, compile status from the console, and what I must still do in the Unity Editor.
```

Reviewer:

```text
Use the roadgame-reviewer subagent on the current working diff.
Approved plan: <plan summary>.
Also check scope: anything outside the plan is a finding.
```

Docs:

```text
Use the roadgame-docs-sync subagent.
Update the English and Vietnamese pairs for <documents>.
Sections changed: <list>. Do not touch other files.
```

Researcher:

```text
Use the roadgame-researcher subagent.
Question: <the exact Unity, URP, Input System, package, or C# fact you need>.
Local context: Unity 6000.6 URP, the scripts involved are <paths>.
Return the answer, the version caveats, the source URLs, and what is still unverified. Do not write gameplay code.
```

Lookup:

```text
Use the roadgame-lookup subagent.
Question: <the path, symbol, call site, or prefab and inspector reference you need>.
Scope: <the folders or files to search>.
Return locations with file and line. Do not explain the design and do not edit anything.
```

Debugger:

```text
Use the roadgame-debugger subagent.
Error: <full console text with file and line, or say to read it through Unity MCP>.
Steps: <what I did>.
Expected: <what should happen>. Observed: <what happened>.
Suspect files: <paths>. State the root cause before editing, then apply one minimal fix inside Assets/2.Script/, verify it with the Unity MCP compile check, and tell me exactly what to verify in Unity Play mode.
```

Compile check through Unity MCP:

```text
Run the RoadGame compile check through Unity MCP:
1. Call unity_Unity_ReadConsole with Action Clear.
2. Call unity_Unity_ManageAsset with Action Import for each changed path under Assets/2.Script/.
3. Poll unity_Unity_ManageEditor with Action GetState until IsCompiling and IsUpdating are both false.
4. Call unity_Unity_ReadConsole with Action Get, Types Error and Warning, Format Detailed, IncludeStacktrace true.
Report the exact errors and warnings, or report that the bridge is unreachable instead of assuming compile success.
```

Fix round:

```text
Use the roadgame-implementer subagent. Fix only these findings:
<findings copied verbatim>
Do not change anything else. If a fix needs a design decision, stop and ask.
```

Autonomous run:

```text
Use autonomous run mode for this task.
Task: <one sentence>.
Scope: <the folders or files you already suspect>.
Trigger: auto.
Trigger the compile check through Unity MCP yourself and route compile failures to the debugger.
Stop only at the Unity play test checkpoint, at a decision that belongs to me, or at the second failure on the same error.
Record the approved plan, every step, and the review verdict in note.md with the AUTO marker.
```

Swarm slice, implementer:

```text
Use the roadgame-implementer subagent with this slice of the approved plan.
Slice: <slice text verbatim>.
Files you own: <paths>. Do not edit any other file.
Shared constraints: <the three or four rules that apply to every slice>.
Stop after editing and report files changed, deviations, and unverified scenarios.
```

Swarm slice, reviewer:

```text
Use the roadgame-reviewer subagent on this slice.
Slice: <slice summary>.
Files in scope: <paths>. Do not review files outside the slice.
Report findings by severity, then the verdict for this slice only.
```

## 5. Context and Token Optimization

- Anchor every run on `handover.md` plus the specific scripts. Do not re-explain the project in the prompt; subagents already receive the project instructions.
- Ask `roadgame-researcher` before guessing an API or a version. One short research run is cheaper than an implementer run built on a wrong API.
- Name the files you already know. A planner scanning the whole repository burns tokens without improving the plan.
- Copy the approved plan into the implementer prompt instead of asking it to re-derive one. Two planning passes produce two different plans.
- Never pass the full diff and the full files at once to the reviewer. Point at the diff; the reviewer reads surrounding code only where the diff is ambiguous.
- Run one implementer at a time per folder. Parallel implementers create conflicting edits and unreviewable diffs, so parallel writing happens only inside a swarm round where every slice owns disjoint files.
- Split by verifiable step. Three small runs with a Unity MCP compile check between them beat one large run whose failure has to be localized.
- Trigger the compile check through Unity MCP after each batch of script edits and read the console before launching the reviewer. A clean console is the cheapest gate.
- Ask for an explicit stop point on large tasks: "stop before touching `RoadBuilder.cs`" keeps the diff reviewable.
- Keep `note.md` and the learning log appended, not rewritten. Rewriting grows context for no benefit.
- When a subagent returns a report, act on it before launching the next one. Batch-launching subagents hides the first failure behind the second.

## 6. Guardrails

- No agent commits or pushes. The user stages and commits.
- Autonomy is granted by the user, never assumed. Only the trigger phrase in the current request starts an autonomous run, and only for that one task.
- No agent runs `dotnet build`, `dotnet restore`, or MSBuild against the Unity-generated `.csproj` or `.sln` files. Compilation is verified only by the Unity Editor, triggered through Unity MCP: `unity_Unity_ManageAsset` with `Action: Import` on changed scripts under `Assets/2.Script/`, then `unity_Unity_ManageEditor` with `Action: GetState` until the Editor is idle, then `unity_Unity_ReadConsole` for errors and warnings. If the bridge is unavailable, compilation is verified by the user focusing the Unity Editor.
- No agent uses Unity MCP to create, modify, rename, move, or delete assets, scenes, prefabs, `.meta`, `ProjectSettings/`, or `Packages/`. No agent calls Play, Pause, Stop, tag, layer, or menu actions through Unity MCP; the user drives Play mode play tests.
- No agent edits scenes, prefabs, materials, assets, `ProjectSettings/`, or `Packages/`.
- No agent creates, edits, or deletes `.meta` files. Unity Editor generates them when an agent imports a new script through the MCP compile check or when the user refreshes the Editor; the user stages the `.meta` together with the asset.
- No agent adds packages, assembly definitions, or third-party code.
- No agent changes a public signature, event name, or serialized field that another script or prefab uses without explicit approval in the plan.
- No agent writes gameplay code from a verbal spec that exists only in the chat. The plan is the contract.
- No agent invents game design, balance numbers, or new systems. Ambiguity stops the run.
- No agent edits `*.vi.md` files as part of a code task; documentation runs are separate.
- No agent leaves temporary `Debug.Log` calls or commented-out experiments behind.

## 7. Definition of Done

A task is done only when all of the following are true:

1. Code compiles in Unity with zero console errors and zero new warnings, verified through the Unity MCP compile check and console read, or reported by the user when the bridge was unavailable.
2. The Unity test scenarios from the plan pass, run by the user, with the observed results reported.
3. `roadgame-reviewer` returns pass or pass with fixes, and every Blocker is resolved.
4. Public signatures and prefab-wired fields are unchanged, or the change was approved in the plan.
5. Any new script has its `.meta` generated by Unity through the MCP import or a user refresh and ready to stage.
6. Documentation pairs are updated when behavior, architecture, or workflow changed.
7. Any version-sensitive Unity, URP, Input System, or package API used by the change was confirmed through `roadgame-researcher` or the Unity console, not from memory.
8. `LEARNING_LOG.md` and `LEARNING_LOG.vi.md` have an entry for a completed feature.
9. `note.md` records the Gate 1 questions and answers, the approved plan summary, the agent runs, and the review verdict.
10. Any failure handled by `roadgame-debugger` has a stated root cause, one minimal fix, and no leftover diagnostic code.

## 8. When to Stop Delegating

- Two implementer attempts fail on the same error. Go back to Gate 1 and re-examine the design instead of prompting harder.
- Two debugger attempts fail on the same error. Stop the fix loop; the cause is a design decision, not a line of code.
- The request depends on an API nobody verified. Run `roadgame-researcher` first; do not let the implementer infer the signature.
- The change requires a design decision, a balance number, or a new system. The user decides; the agent waits.
- The change requires scene wiring, prefab edits, or inspector references. The user does it in the Unity Editor and reports back.
- The diff grows beyond the approved file list. Stop, revert the extra edits with the user, and re-plan.
- The Unity MCP bridge is unreachable, the Editor is closed, or compilation does not settle. Fall back to asking the user for the console text; never assume compile success.
- The reviewer and the implementer disagree twice. The user adjudicates; agents do not negotiate.
- An autonomous run that reaches a third review round on the same finding has a design problem. Stop and return to the user instead of prompting again.
- A swarm slice that needs a file owned by another slice is a slicing error. Re-slice and rerun; never let two writers negotiate the same file.

## 9. Anti-Patterns

- Approving a plan you have not read, then fixing the code by hand afterwards. This defeats the review gate and hides the real defect.
- Reusing one implementer session for an unrelated second task. The context carries stale assumptions.
- Asking the reviewer to also fix. Separation is what makes the review honest.
- Asking the implementer to also debug a failure nobody diagnosed. The debugger states the root cause first; a fix without a cause is a guess.
- Using memories of an API instead of a researcher run when the Unity or package version matters.
- Using Unity MCP to edit assets, scenes, prefabs, `.meta`, tags, or layers, or to drive Play mode. Its RoadGame use is limited to reading Editor state, importing scripts under `Assets/2.Script/` for compilation, and reading or clearing the console.
- Claiming a clean compile without reading the Unity console after the compile check finished.
- Letting the planner propose new systems. A planner that redesigns the game is out of scope.
- Delegating documentation and code in the same round. The docs agent then describes unverified behavior.
- Skipping the learning log because the task felt small. The log is the only durable defense against repeating a mistake.
- Treating the autonomous trigger as permission to skip the reviewer, the Unity checkpoint, or the `note.md` record. The trigger removes approvals, not verification.
- Fanning out writers over overlapping files to save time, then debugging a diff nobody can attribute.
