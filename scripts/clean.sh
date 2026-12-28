#!/usr/bin/env bash
# Reclaim disk space consumed by this repo's scratch areas (.local/, .cache/).
#
# Removes:
#   - git worktree admin data for worktrees whose directory is already gone
#   - .local/releases/ tarball sets older than the newest KEEP_RELEASES
#     (tarball + .sha256 + evidence + manifest + acceptance, grouped per build)
#   - regenerable outputs: .local/export/ (rebuilt by export-public.py),
#     .local/tmp/, and .cache/dotnet-sdk-*.tar.gz installers
#   - .local/ scratch directories untouched for SCRATCH_DAYS or more
#
# Never touches: .local/host-client (SHA-pinned), saves, save-backups,
# saves-schema5, secrets, releases/, archive, history-backup, git LFS
# objects, and the .cache/ toolchains (dotnet, playwright, nuget-packages).
#
# Usage: scripts/clean.sh [--dry-run]
set -euo pipefail
cd "$(dirname "$0")/.."

KEEP_RELEASES=2
SCRATCH_DAYS=30

DRY_RUN=0
if [[ "${1:-}" == "--dry-run" ]]; then
  DRY_RUN=1
  shift
fi

run() {
  if (( DRY_RUN )); then
    printf 'dry-run: %s\n' "$*"
  else
    "$@"
  fi
}

echo '== stale git worktree admin data'
run git worktree prune -v

if [[ -d .local/releases ]]; then
  echo "== .local/releases (keeping newest $KEEP_RELEASES tarball sets)"
  while IFS= read -r tarball; do
    base="${tarball%.tar.gz}"
    for ext in '.tar.gz' '.tar.gz.sha256' '.evidence.tar.gz' '.manifest.json' '.acceptance.json'; do
      if [[ -e "$base$ext" ]]; then
        run rm -fv "$base$ext"
      fi
    done
  done < <(find .local/releases -maxdepth 1 -name '*.tar.gz' ! -name '*.evidence.tar.gz' -printf '%T@ %p\n' \
    | sort -rn | tail -n +$((KEEP_RELEASES + 1)) | cut -d' ' -f2-)
fi

echo '== regenerable caches'
if [[ -d .local/export ]]; then
  echo '  .local/export/ (rebuilt by scripts/export-public.py)'
  run rm -rf .local/export
fi
if [[ -d .local/tmp ]]; then
  echo '  .local/tmp/'
  run rm -rf .local/tmp
fi
while IFS= read -r installer; do
  run rm -fv "$installer"
done < <(find .cache -maxdepth 1 -name 'dotnet-sdk-*.tar.gz' 2>/dev/null)

echo "== .local scratch directories older than $SCRATCH_DAYS days"
if [[ -d .local ]]; then
  while IFS= read -r dir; do
    name="$(basename "$dir")"
    case "$name" in
      host-client|saves|save-backups|saves-schema5|secrets|releases|archive|history-backup) continue ;;
    esac
    echo "  removing $name/"
    run rm -rf "$dir"
  done < <(find .local -mindepth 1 -maxdepth 1 -type d -mtime "+$SCRATCH_DAYS")
fi

echo
df -h . | tail -1
