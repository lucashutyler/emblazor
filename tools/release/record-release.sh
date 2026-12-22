#!/usr/bin/env bash
# Adds a release to CHANGELOG.md and, for a stable version, marks its analyzer rules as shipped.
# Usage: tools/release/record-release.sh <version> <file with the release notes>
set -euo pipefail

version=${1:?usage: record-release.sh <version> <notes file>}
notes=${2:?usage: record-release.sh <version> <notes file>}

# Newest first: the entry goes above the first release already listed.
entry=$(mktemp)
{
    printf '## %s (%s)\n\n' "$version" "$(date -u +%Y-%m-%d)"
    # The notes' own headings move under the version's.
    tr -d '\r' <"$notes" | sed 's/^## /### /'
    printf '\n'
} >"$entry"
awk -v entry="$entry" '
    function add() { while ((getline line < entry) > 0) print line; added = 1 }
    /^## / && !added { add() }
    { print }
    END { if (!added) { print ""; add() } }
' CHANGELOG.md >CHANGELOG.md.new
mv CHANGELOG.md.new CHANGELOG.md
rm -f "$entry"

# Release tracking takes only numeric versions, so a preview's rules stay unshipped.
[[ $version != *-* ]] || exit 0

shipped=src/Emblazor.Analyzers/AnalyzerReleases.Shipped.md
unshipped=src/Emblazor.Analyzers/AnalyzerReleases.Unshipped.md
grep -qv -e '^;' -e '^[[:space:]]*$' "$unshipped" || exit 0

{
    printf '\n## Release %s\n\n' "$version"
    grep -v '^;' "$unshipped" | sed '/./,$!d'
} >>"$shipped"
grep '^;' "$unshipped" >"$unshipped.new"
mv "$unshipped.new" "$unshipped"
