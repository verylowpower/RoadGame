# Git Version Control Pipeline - RoadGame

This document defines the Git workflow, repository rules, and automated checks for RoadGame (Unity 3D URP 6000.6.8f1 on GitHub: `https://github.com/verylowpower/RoadGame.git`).

## 1. Branching Strategy

RoadGame keeps a simple two-layer model during development:

- `main`: Holds clean repository setup, configuration, and English documentation (`*.md`). Active gameplay implementation is kept on feature branches until the full game or a major milestone is ready to be integrated.
- `feature/*`: Active development branches created for gameplay phases or features (for example, `feature/road-function`).
- `fix/*`: Short-lived bugfix branches branched from the target integration branch when resolving isolated defects.
- `docs/*`: Optional documentation-only branches if updating `main` docs independently.
- Release tags: Use semantic version tags (`v0.1.0`, `v0.2.0`, `v1.0.0`) on `main` when marking playable builds or milestones.

## 2. Documentation and Local File Rules

- Bilingual documentation sync: Maintain both English (`*.md`) and Vietnamese (`*.vi.md`) versions for project documents (`README`, `plan`, `handover`, `Agents`, `GDD`, `GIT_WORKFLOW`, `LEARNING_LOG`). Whenever editing documentation, update both language versions together.
- Commit English docs only: Stage and commit only the English `*.md` files. Keep all `*.vi.md` files local and ignored via `.gitignore`.
- Local scratchpad (`note.md`): Keep `note.md` completely local as an untracked file. Never stage or commit `note.md`, and never add `note.md` to `.gitignore`.
- Unity `.meta` files: Every file and subfolder inside `Assets/` must always be committed together with its `.meta` file. Never commit an asset without its `.meta`, and never leave an orphan `.meta` after deleting or moving an asset.

## 3. Commit Message Convention

Use Conventional Commits in the format `<type>(<scope>): <summary>`:

- `feat`: New gameplay feature or phase milestone (for example, `feat(traffic): add BFS shortest path in PathFinder`).
- `fix`: Bug fix (for example, `fix(road): prevent duplicate tiles when dragging fast`).
- `refactor`: Code cleanup without changing behavior.
- `docs`: Documentation updates (for example, `docs(workflow): add Git version control pipeline guide`).
- `chore`: Pipeline, `.gitignore`, `.gitattributes`, or CI changes (for example, `chore(git): configure UnityYAMLMerge and repo guard`).
- `scene` or `art`: Scene, prefab, or material updates (for example, `scene(prototype): wire TrafficManager references`).

Keep commit summaries concise, imperative, and focused on a single logical change.

## 4. Daily Unity and Git Workflow

1. Check workspace health before starting or switching tasks:
   - Run `git status` and `unity vcs status` to review changed files and `.meta` pairing.
2. Pulling and switching branches safely:
   - Close Unity Editor before running `git pull` or `git checkout` on branches that modify scenes, prefabs, or packages, or use `unity vcs sync` / `unity vcs switch <branch>` (which guard against an open Editor and account for Git LFS).
3. Inspecting Unity YAML changes:
   - For `.unity` scenes or `.prefab` files, use `unity vcs diff <path>` or `unity vcs summarize --since main` to read changes by GameObject and component name rather than raw fileIDs.
4. Staging and committing:
   - Stage intended changes selectively (`git add <paths>`) instead of blind `git add -A` when local `note.md` is present.
   - Verify `git status` shows no `note.md` and no `*.vi.md` staged.
   - Run `git commit -m "<type>(<scope>): <summary>"`. The local `pre-commit` hook runs automatically.
5. Resolving scene or prefab conflicts:
   - List conflicts with `unity vcs conflicts`.
   - Inspect what each branch changed with `unity vcs explain <path>`.
   - Merge automatically with `unity vcs resolve <path>` (backed by `UnityYAMLMerge`), or choose a side explicitly with `--ours` or `--theirs`.

## 5. Automated Pipeline Layers

The pipeline protects the repository at three levels:

1. Local Unity VCS configuration:
   - `ProjectSettings/EditorSettings.asset` enforces Force Text (`m_SerializationMode: 2`).
   - `.gitattributes` routes Unity YAML files through `unityyamlmerge`, binary assets through Git LFS (`filter=lfs`), and pipeline scripts (`.sh`, `.yml`, `.yaml`) with LF line endings.
   - `.gitignore` excludes generated Unity/IDE folders (`Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.csproj`, `.sln`, `.slnx`) and all `*.vi.md` files.
   - Local Git config registers `UnityYAMLMerge.exe` as the `unityyamlmerge` merge driver.
2. Local Git hooks (`.git/hooks/pre-commit`, `post-checkout`, `post-merge`):
   - Unity CLI managed hooks check `.meta` integrity and Unity repository rules at commit time and guard LFS/Editor state on checkout/merge.
   - `.github/scripts/pre-commit-guard.sh` blocks staging of `note.md` or `*.vi.md` and verifies `.meta` pairing (including parent folder `.meta` files) on every staged `Assets/` change.
3. GitHub Actions CI (`.github/workflows/repo-guard.yml`):
   - Runs automatically on every `push` and `pull_request` on `ubuntu-latest` without requiring a Unity license.
   - Executes `.github/scripts/ci-repo-check.sh` to verify zero forbidden tracked files (`note.md`, `*.vi.md`, generated Unity/IDE files), full `Assets/` `.meta` integrity, Force Text and `.gitattributes` hygiene, and zero unresolved merge conflict markers.

## 6. Setup on a Fresh Clone or New Machine

After cloning the repository on Windows with Git, Git LFS, and Unity CLI installed, run:

```powershell
powershell -ExecutionPolicy Bypass -File .github/scripts/setup-local-git.ps1
```

This script initializes Git LFS, runs `unity vcs doctor --fix`, configures `UnityYAMLMerge` via `unity vcs merge-setup`, installs Unity VCS hooks, and attaches the RoadGame pre-commit guard to `.git/hooks/pre-commit`.
