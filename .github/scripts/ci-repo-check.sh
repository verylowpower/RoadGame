#!/bin/sh
set -eu

repo_root=$(git rev-parse --show-toplevel)
cd "$repo_root"

tmp_dir=$(mktemp -d)
trap 'rm -rf "$tmp_dir"' EXIT INT TERM

all_tracked="$tmp_dir/all_tracked.txt"
assets_tracked="$tmp_dir/assets_tracked.txt"
checked_dirs="$tmp_dir/checked_dirs.txt"

git ls-files > "$all_tracked"
git ls-files -- Assets/ > "$assets_tracked"
: > "$checked_dirs"

errors=0

has_hidden_segment() {
    case "$1" in
        .*|*/.*|*~|*~/*) return 0 ;;
        *) return 1 ;;
    esac
}

assets_has_exact() {
    grep -Fxq -- "$1" "$assets_tracked"
}

assets_has_dir_child() {
    target_prefix="$1/"
    awk -v p="$target_prefix" 'index($0, p) == 1 { found = 1; exit } END { exit !found }' "$assets_tracked"
}

# Check 1: Forbidden tracked files.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    case "$path" in
        note.md|*/note.md)
            printf 'ERROR: Forbidden local file is tracked: "%s"\n' "$path" >&2
            errors=$((errors + 1))
            ;;
        *.vi.md)
            printf 'ERROR: Vietnamese local doc (*.vi.md) is tracked: "%s"\n' "$path" >&2
            errors=$((errors + 1))
            ;;
        [Ll]ibrary/*|[Tt]emp/*|[Oo]bj/*|[Ll]ogs/*|[Uu]ser[Ss]ettings/*|.utmp/*)
            printf 'ERROR: Unity generated directory file is tracked: "%s"\n' "$path" >&2
            errors=$((errors + 1))
            ;;
        *.csproj|*.sln|*.slnx)
            printf 'ERROR: Generated IDE project/solution file is tracked: "%s"\n' "$path" >&2
            errors=$((errors + 1))
            ;;
    esac
done < "$all_tracked"

# Check 2: Unity .meta integrity across all tracked Assets/ files.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    if has_hidden_segment "$path"; then
        continue
    fi

    case "$path" in
        *.meta)
            target=${path%.meta}
            if ! assets_has_exact "$target" && ! assets_has_dir_child "$target"; then
                printf 'ERROR: Orphan .meta tracked without asset or folder: "%s"\n' "$path" >&2
                errors=$((errors + 1))
            fi
            ;;
        *)
            if ! assets_has_exact "${path}.meta"; then
                printf 'ERROR: Tracked asset missing .meta: "%s.meta"\n' "$path" >&2
                errors=$((errors + 1))
            fi

            parent=${path%/*}
            while [ "$parent" != "Assets" ] && [ -n "$parent" ]; do
                if ! grep -Fxq -- "$parent" "$checked_dirs"; then
                    printf '%s\n' "$parent" >> "$checked_dirs"
                    if ! assets_has_exact "${parent}.meta"; then
                        printf 'ERROR: Tracked folder missing .meta: "%s.meta"\n' "$parent" >&2
                        errors=$((errors + 1))
                    fi
                fi
                case "$parent" in
                    */*) parent=${parent%/*} ;;
                    *) break ;;
                esac
            done
            ;;
    esac
done < "$assets_tracked"

# Check 3: Unity repository config hygiene.
for req_file in .gitignore .gitattributes ProjectSettings/EditorSettings.asset; do
    if [ ! -f "$req_file" ]; then
        printf 'ERROR: Required Unity VCS config file missing: "%s"\n' "$req_file" >&2
        errors=$((errors + 1))
    fi
done

if [ -f "ProjectSettings/EditorSettings.asset" ]; then
    if ! grep -Eq 'm_SerializationMode:[[:space:]]*2' ProjectSettings/EditorSettings.asset; then
        printf 'ERROR: ProjectSettings/EditorSettings.asset does not enforce Force Text (m_SerializationMode: 2).\n' >&2
        errors=$((errors + 1))
    fi
fi

if [ -f ".gitattributes" ]; then
    if ! grep -Fq 'merge=unityyamlmerge' .gitattributes; then
        printf 'ERROR: .gitattributes is missing UnityYAMLMerge configuration (merge=unityyamlmerge).\n' >&2
        errors=$((errors + 1))
    fi
    if ! grep -Fq 'filter=lfs' .gitattributes; then
        printf 'ERROR: .gitattributes is missing Git LFS configuration (filter=lfs).\n' >&2
        errors=$((errors + 1))
    fi
fi

# Check 4: Unresolved merge conflict markers.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    [ ! -f "$path" ] && continue
    case "$path" in
        *.cs|*.md|*.yml|*.yaml|*.json|*.unity|*.prefab|*.asset|*.mat)
            if grep -nEq '^(<<<<<<< |>>>>>>> )' "$path"; then
                printf 'ERROR: Unresolved merge conflict markers found in "%s"\n' "$path" >&2
                errors=$((errors + 1))
            fi
            ;;
    esac
done < "$all_tracked"

if [ "$errors" -gt 0 ]; then
    printf 'CI repository check FAILED with %d error(s).\n' "$errors" >&2
    exit 1
fi

printf 'CI repository check passed.\n'
exit 0
