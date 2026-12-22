#!/usr/bin/env bash
# Installs the packed Emblazor package into a fresh app and checks that it works there as a consumer would see it.
# Usage: tools/PackageSmokeTest/run.sh <directory holding the .nupkg and .snupkg>
set -euo pipefail

fail() {
    echo "Package smoke test: $*" >&2
    exit 1
}

source_dir=$(cd "$(dirname "$0")" && pwd)
packages=$(cd "${1:?usage: run.sh <package directory>}" && pwd)
nupkgs=("$packages"/Emblazor.*.nupkg)
[[ ${#nupkgs[@]} -eq 1 && -f ${nupkgs[0]} ]] || fail "expected exactly one Emblazor package in $packages"
nupkg=${nupkgs[0]}
version=$(basename "$nupkg" .nupkg)
version=${version#Emblazor.}

work=$(mktemp -d)
server=
cleanup() {
    [[ -z $server ]] || kill "$server" 2>/dev/null || true
    rm -rf "${work:?}"
}
trap cleanup EXIT

frameworks=(net10.0)
sdk=$(cd "$work" && dotnet --version)
[[ ${sdk%%.*} -lt 11 ]] || frameworks+=(net11.0)

contents=$(unzip -Z1 "$nupkg")
expected=(
    README.md
    icon.png
    analyzers/dotnet/cs/Emblazor.Analyzers.dll
    build/Emblazor.targets
    buildTransitive/Emblazor.targets
    staticwebassets/emblazor.js
    staticwebassets/emblazor.css
    staticwebassets/emblazor-tailwind.txt
    staticwebassets/themes/bootstrap.css
)
for framework in "${frameworks[@]}"; do
    expected+=("lib/$framework/Emblazor.dll" "lib/$framework/Emblazor.xml")
done
for entry in "${expected[@]}"; do
    grep -qxF "$entry" <<<"$contents" || fail "the package is missing $entry"
done
[[ -f $packages/Emblazor.$version.snupkg ]] || fail "there is no symbol package"

# nuget.org can't follow links that are relative to the repository.
relative=$(unzip -p "$nupkg" README.md | grep -oE '\]\([^)]+\)' | grep -v '](https://' || true)
[[ -z $relative ]] || fail "the package README has links that break on nuget.org: $relative"

cp -R "$source_dir/app" "$work/app"
# A package cache of its own, so an earlier build of the same version is never reused.
export NUGET_PACKAGES="$work/packages"
cat >"$work/app/nuget.config" <<CONFIG
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="packed" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="packed">
      <package pattern="Emblazor" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
CONFIG

cd "$work/app"
for framework in "${frameworks[@]}"; do
    echo "Package smoke test: $framework"
    rm -rf bin obj
    dotnet publish PackageSmoke.csproj -c Release -o "$work/$framework" \
        -p:SmokeTargetFramework="$framework" -p:EmblazorVersion="$version" | tee "$work/build.log"

    grep -q "warning EMB0001" "$work/build.log" || fail "the packaged analyzer didn't run"
    cmp -s obj/emblazor-tailwind.txt <(unzip -p "$nupkg" staticwebassets/emblazor-tailwind.txt) ||
        fail "the build didn't copy the Tailwind manifest to obj/"

    (cd "$work/$framework" && exec dotnet PackageSmoke.dll --urls http://127.0.0.1:0) >"$work/server.log" 2>&1 &
    server=$!
    url=
    for _ in $(seq 60); do
        url=$(sed -n 's/.*Now listening on: //p' "$work/server.log")
        [[ -z $url ]] || break
        sleep 0.5
    done
    [[ -n $url ]] || { cat "$work/server.log"; fail "the app didn't start"; }

    cookies="$work/cookies"
    page=$(curl -sSf -c "$cookies" "$url/")
    grep -q 'data-e="form"' <<<"$page" || fail "the page didn't render the form"

    assets=$(grep -oE '_content/Emblazor/[^"'\'' )]+\.(js|css)' <<<"$page" | sort -u)
    grep -q '\.js$' <<<"$assets" || fail "the page doesn't load the runtime"
    grep -q '\.css$' <<<"$assets" || fail "the page doesn't load the stylesheet"
    for asset in $assets; do
        curl -sSf -o /dev/null "$url/$asset" || fail "$asset isn't served"
    done

    token=$(grep -oE 'name="__RequestVerificationToken"[^>]*value="[^"]+"' <<<"$page" | head -1 | sed 's/.*value="//; s/"$//')
    [[ -n $token ]] || fail "the form has no antiforgery token"
    result=$(curl -sS -b "$cookies" -H "Emblazor-Action: 1" \
        -F "_handler=eform-smoke" -F "__RequestVerificationToken=$token" -F "Input.Name=Ada" "$url/")
    grep -q 'Hello, Ada!' <<<"$result" || fail "the action didn't run the handler: $result"
    grep -q '"ok":true' <<<"$result" || fail "the action failed: $result"

    kill "$server"
    wait "$server" 2>/dev/null || true
    server=
done

echo "Package smoke test passed for Emblazor $version (${frameworks[*]})."
