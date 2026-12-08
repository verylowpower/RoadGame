#!/bin/sh
set -eu

repo_root=$(git rev-parse --show-toplevel)
cd "$repo_root"

tmp_dir=$(mktemp -d)
trap 'rm -rf "$tmp_dir"' EXIT INT TERM

staged_acmr="$tmp_dir/staged_acmr.txt"
staged_del="$tmp_dir/staged_del.txt"
assets_index="$tmp_dir/assets_index.txt"

git diff --cached --name-only --diff-filter=ACMR > "$staged_acmr"
git diff --cached --name-only --diff-filter=D > "$staged_del"
git ls-files --cached -- Assets/ > "$assets_index"

errors=0

has_hidden_segment() {
    case "$1" in
        .*|*/.*|*~|*~/*) return 0 ;;
        *) return 1 ;;
    esac
}

index_has_exact() {
    grep -Fxq -- "$1" "$assets_index"
}

index_has_dir_child() {
    target_prefix="$1/"
    awk -v p="$target_prefix" 'index($0, p) == 1 { found = 1; exit } END { exit !found }' "$assets_index"
}

# Check 1: Block forbidden local-only files from being committed.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    case "$path" in
        note.md|*/note.md)
            printf 'ERROR: "%s" is a local-only note file and must never be committed.\n' "$path" >&2
            errors=$((errors + 1))
            ;;
        *.vi.md)
            printf 'ERROR: "%s" is a Vietnamese local doc (*.vi.md) and must not be committed.\n' "$path" >&2
            errors=$((errors + 1))
            ;;
    esac
done < "$staged_acmr"

# Check 2: Verify Unity .meta pairing for staged additions/modifications under Assets/.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    case "$path" in
        Assets/*) ;;
        *) continue ;;
    esac

    if has_hidden_segment "$path"; then
        continue
    fi

    case "$path" in
        *.meta)
            target=${path%.meta}
            if ! index_has_exact "$target" && ! index_has_dir_child "$target"; then
                printf 'ERROR: Orphan .meta staged without target asset or folder: "%s"\n' "$path" >&2
                errors=$((errors + 1))
            fi
            ;;
        *)
            if ! index_has_exact "${path}.meta"; then
                printf 'ERROR: Staged asset missing its .meta file in index: "%s" (expected "%s.meta")\n' "$path" "$path" >&2
                errors=$((errors + 1))
            fi

            parent=${path%/*}
            while [ "$parent" != "Assets" ] && [ -n "$parent" ]; do
                if ! index_has_exact "${parent}.meta"; then
                    printf 'ERROR: Parent folder missing .meta file in index: "%s.meta" (for "%s")\n' "$parent" "$path" >&2
                    errors=$((errors + 1))
                fi
                case "$parent" in
                    */*) parent=${parent%/*} ;;
                    *) break ;;
                esac
            done
            ;;
    esac
done < "$staged_acmr"

# Check 3: Verify Unity .meta pairing for staged deletions under Assets/.
while IFS= read -r path; do
    [ -z "$path" ] && continue
    case "$path" in
        Assets/*) ;;
        *) continue ;;
    esac

    if has_hidden_segment "$path"; then
        continue
    fi

    case "$path" in
        *.meta)
            target=${path%.meta}
            if index_has_exact "$target" || index_has_dir_child "$target"; then
                printf 'ERROR: Deleted .meta while target still exists in index: "%s"\n' "$path" >&2
                errors=$((errors + 1))
            fi
            ;;
        *)
            if index_has_exact "${path}.meta" && ! index_has_dir_child "$path"; then
                printf 'ERROR: Deleted asset but left orphan .meta in index: "%s.meta"\n' "$path" >&2
                errors=$((errors + 1))
            fi
            ;;
    esac
done < "$staged_del"

if [ "$errors" -gt 0 ]; then
    printf 'RoadGame pre-commit guard FAILED with %d error(s).\n' "$errors" >&2
    exit 1
fi

printf 'RoadGame pre-commit guard passed.\n'
exit 0
