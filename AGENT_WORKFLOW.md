# Agent-Assisted Development Workflow - RoadGame

This document defines how coding agents are used on RoadGame. `Agents.md` holds the binding rules; this document explains the operating procedure, the agent roster, and the cheapest way to run each task.

## 1. Why This Workflow Exists

RoadGame needs faster implementation without losing the discipline that produced Phases 1 to 3. The previous rule "the user writes every line" protected quality but capped throughput. The replacement keeps the parts that produced quality (approved design, strict constraints, structured review, bilingual records) and delegates typing to specialized agents.

Authority stays with the user. Agents execute inside an approved plan; they never decide what the game should do.

## 2. Role Split

- User: owns game design, feature scope, algorithm choice, data ownership decisions, final code review, Unity Editor work, play testing, and every Git commit.
- `roadgame-lead` (primary): keeps context current, runs the coaching steps, writes the plan request, delegates to the right subagent, collects reports, updates `note.md`, and stops the run when the plan is unclear. It is the project default agent, set in `.opencode/opencode.json`. It cannot edit code, cannot run Unity, and cannot launch subagents outside this roster.
- `roadgame-planner`: read-only. Converts an approved task into a file-level plan with data flow, risks, and a Unity test plan.
- `roadgame-implementer`: writes C# only under `Assets/2.Script/`, only inside the approved plan.
- `roadgame-reviewer`: read-only. Applies the structured checklist to the diff and reports findings without fixing them.
- `roadgame-researcher`: read-only. Answers version-sensitive Unity, URP, Input System, package, and C# questions from current official sources. Cannot edit files and cannot run shell commands.
- `roadgame-debugger`: diagnoses compile and runtime failures from console evidence, then applies one minimal fix inside `Assets/2.Script/`. Never runs a .NET build against the Unity-generated projects.
- `roadgame-docs-sync`: keeps English and Vietnamese documentation pairs equivalent. Never touches code or `note.md`.
- `roadgame-lookup`: read-only. Answers cheap codebase questions in one pass: a file path, a symbol definition, a call site, a prefab or inspector reference when the area is already known. It never edits files, never runs shell commands, and is not used for wide multi-directory sweeps.

Permissions are enforced in `.opencode/agents/*.md` frontmatter, not by good intentions. The lead may only edit `note.md`; the planner, reviewer, researcher, and `roadgame-lookup` cannot edit anything; the implementer and debugger cannot write outside `Assets/2.Script/` or touch `.meta` files; the docs agent cannot touch `Assets/` or `note.md`.

Model assignment follows the same specialization principle. `roadgame-researcher.md`, `roadgame-docs-sync.md`, and `roadgame-lookup.md` use `vilao/occ/claude-haiku-5-5`. The lead, planner, implementer, reviewer, and debugger use `vilao/chib/deepseek-v4.1-flash`. OpenCode V2 does not send per-agent `temperature` or `tools` fields; do not add them. Tool access is expressed only through `permissions`.

## 3. The Five Gates

Every task passes through these gates in order. Do not skip a gate because the task looks small.

Gate 1, Thinking. Run Steps 1 and 2 of `.agents/skills/code-thinking-coach/SKILL.md`. The user states the goal, inputs and outputs, persistent versus temporary state, edge cases, data structures, and the owner of each responsibility. The assistant critiques and asks questions. No plan is written yet.

Gate 2, Planning. Launch `roadgame-planner` with the agreed design, the file paths already suspected, and the scope limit. The planner returns the ordered plan, constraint check, risks, and Unity test scenarios.

Gate 3, Approval. The user reads the plan and approves, edits, or rejects it. Approval is explicit. An implementer run without an approved plan is a failed run.

Gate 4, Implementation and Review. Launch `roadgame-implementer` with the approved plan verbatim. When it stops, the user focuses Unity, compiles, and reports console errors. If the compile or the run fails, launch `roadgame-debugger` with the console text before considering another implementer pass. Then launch `roadgame-reviewer` on the resulting diff. Fix findings with a second, narrow implementer run that receives only the findings, not the whole plan again. Re-review only the changed parts.

Gate 5, Close. The user runs the Unity test scenarios and reports observations. Then update `LEARNING_LOG.md` and `LEARNING_LOG.vi.md`, sync the other documents through `roadgame-docs-sync`, record the run in `note.md`, and let the user commit with Conventional Commits.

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
Stop after editing. Do not run Git commands beyond diff and status.
Report files changed, deviations, and what I must do in the Unity Editor.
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
Error: <full console text with file and line>.
Steps: <what I did>.
Expected: <what should happen>. Observed: <what happened>.
Suspect files: <paths>. State the root cause before editing, then apply one minimal fix inside Assets/2.Script/ and tell me exactly what to verify in Unity.
```

Fix round:

```text
Use the roadgame-implementer subagent. Fix only these findings:
<findings copied verbatim>
Do not change anything else. If a fix needs a design decision, stop and ask.
```

## 5. Context and Token Optimization

- Anchor every run on `handover.md` plus the specific scripts. Do not re-explain the project in the prompt; subagents already receive the project instructions.
- Ask `roadgame-researcher` before guessing an API or a version. One short research run is cheaper than an implementer run built on a wrong API.
- Name the files you already know. A planner scanning the whole repository burns tokens without improving the plan.
- Copy the approved plan into the implementer prompt instead of asking it to re-derive one. Two planning passes produce two different plans.
- Never pass the full diff and the full files at once to the reviewer. Point at the diff; the reviewer reads surrounding code only where the diff is ambiguous.
- Run one implementer at a time per folder. Parallel implementers create conflicting edits and unreviewable diffs.
- Split by verifiable step. Three small runs with a compile check between them beat one large run whose failure has to be localized.
- Ask for an explicit stop point on large tasks: "stop before touching `RoadBuilder.cs`" keeps the diff reviewable.
- Keep `note.md` and the learning log appended, not rewritten. Rewriting grows context for no benefit.
- When a subagent returns a report, act on it before launching the next one. Batch-launching subagents hides the first failure behind the second.

## 6. Guardrails

- No agent commits or pushes. The user stages and commits.
- No agent runs `dotnet build`, `dotnet restore`, or MSBuild against the Unity-generated `.csproj` or `.sln` files. Compilation is verified only by the user focusing the Unity Editor.
- No agent edits scenes, prefabs, materials, assets, `ProjectSettings/`, or `Packages/`.
- No agent creates, edits, or deletes `.meta` files. Unity Editor generates them; the user refreshes the Editor after new scripts and stages the `.meta` together with the asset.
- No agent adds packages, assembly definitions, or third-party code.
- No agent changes a public signature, event name, or serialized field that another script or prefab uses without explicit approval in the plan.
- No agent writes gameplay code from a verbal spec that exists only in the chat. The plan is the contract.
- No agent invents game design, balance numbers, or new systems. Ambiguity stops the run.
- No agent edits `*.vi.md` files as part of a code task; documentation runs are separate.
- No agent leaves temporary `Debug.Log` calls or commented-out experiments behind.

## 7. Definition of Done

A task is done only when all of the following are true:

1. Code compiles in Unity with zero console errors and zero new warnings.
2. The Unity test scenarios from the plan pass, run by the user, with the observed results reported.
3. `roadgame-reviewer` returns pass or pass with fixes, and every Blocker is resolved.
4. Public signatures and prefab-wired fields are unchanged, or the change was approved in the plan.
5. Any new script has its `.meta` generated by Unity and ready to stage.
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
- The reviewer and the implementer disagree twice. The user adjudicates; agents do not negotiate.

## 9. Anti-Patterns

- Approving a plan you have not read, then fixing the code by hand afterwards. This defeats the review gate and hides the real defect.
- Reusing one implementer session for an unrelated second task. The context carries stale assumptions.
- Asking the reviewer to also fix. Separation is what makes the review honest.
- Asking the implementer to also debug a failure nobody diagnosed. The debugger states the root cause first; a fix without a cause is a guess.
- Using memories of an API instead of a researcher run when the Unity or package version matters.
- Letting the planner propose new systems. A planner that redesigns the game is out of scope.
- Delegating documentation and code in the same round. The docs agent then describes unverified behavior.
- Skipping the learning log because the task felt small. The log is the only durable defense against repeating a mistake.
