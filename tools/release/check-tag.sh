#!/usr/bin/env bash
# Fails unless the release tag matches VersionPrefix and the tagged commit, which must be checked out, is on main.
# Usage: tools/release/check-tag.sh <tag>
set -euo pipefail

fail() {
    echo "::error::$*" >&2
    exit 1
}

tag=${1:?usage: check-tag.sh <tag>}
[[ $tag =~ ^v([0-9]+\.[0-9]+\.[0-9]+)(-[0-9A-Za-z.-]+)?$ ]] || fail "$tag isn't a version tag such as v1.2.3 or v1.2.3-preview.1."
tagged=${BASH_REMATCH[1]}

prefix=$(dotnet msbuild src/Emblazor/Emblazor.csproj -getProperty:VersionPrefix)
[[ $tagged == "$prefix" ]] || fail "Tag $tag doesn't match VersionPrefix $prefix in Directory.Build.props."

git merge-base --is-ancestor HEAD origin/main || fail "The commit tagged $tag isn't on main."
