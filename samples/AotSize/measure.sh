#!/usr/bin/env bash
#
# Publishes the sample apps with Native AOT, checks that they work, and reports their sizes.
# Fails if publishing produces warnings (see Directory.Build.props), if an app prints the wrong output,
# or if a MicroXml app adds more to the size of the baseline app than its limit below.
#
# Usage: measure.sh [runtime identifier, default linux-x64]
# The size table is appended to $GITHUB_STEP_SUMMARY when running in GitHub Actions.

set -euo pipefail

rid="${1:-linux-x64}"

# maximum size in KB that each MicroXml app may add to the baseline app
declare -A limits=([MicroXmlDom]=128 [MicroXmlDomNoDtd]=108 [MicroXmlReader]=72)

dir="$(cd "$(dirname "$0")" && pwd)"
out="$dir/out/$rid"
ext=""
[[ "$rid" == win-* ]] && ext=".exe"

input='<person id="1" tag="a"><name>Ann</name><age>42</age></person>'
expected='<person id="1"><name>Ann</name><age>43</age><tag>a</tag></person>'
apps=(Baseline MicroXmlDom MicroXmlDomNoDtd MicroXmlReader XDocument SystemXmlReader)
declare -A sizes

publish() {
    local app="$1"
    dotnet publish "$dir/$app" -c Release -r "$rid" -o "$out/$app" -nologo -v q -p:BuildProjectReferences=false > "$out/$app.log" 2>&1
}

# build the library once, then publish the apps in parallel (a few at a time, because the AOT compiler needs a lot of memory)
mkdir -p "$out"
dotnet build "$dir/../../src/MicroXml" -c Release -nologo -v q
declare -A pids

for app in "${apps[@]}"; do
    while (( $(jobs -rp | wc -l) >= 3 )); do sleep 0.2; done
    echo "Publishing $app for $rid"
    publish "$app" &
    pids[$app]=$!
done

for app in "${apps[@]}"; do
    if ! wait "${pids[$app]}"; then
        cat "$out/$app.log"
        echo "::error::Publishing $app failed"
        exit 1
    fi

    exe="$out/$app/$app$ext"
    actual="$("$exe" "$input" | tr -d '\r')"

    if [[ "$actual" != "$expected" ]]; then
        echo "::error::$app printed '$actual', expected '$expected'"
        exit 1
    fi

    sizes[$app]=$(wc -c < "$exe" | tr -d ' ')
done

baseline=${sizes[Baseline]}
failed=0

table="| App | Size (bytes) | Added to baseline |"$'\n'"|---|---:|---:|"
for app in "${apps[@]}"; do
    size=${sizes[$app]}
    overhead=$((size - baseline))
    table+=$'\n'"| $app | $size | $(awk "BEGIN { printf \"%.1f KB\", $overhead / 1024 }") |"

    limit=${limits[$app]:-}
    if [[ -n "$limit" && $overhead -gt $((limit * 1024)) ]]; then
        echo "::error::$app adds $overhead bytes to the baseline, more than its limit of $limit KB"
        failed=1
    fi
done

echo
echo "Native AOT size ($rid)"
echo "$table"

if [[ -n "${GITHUB_STEP_SUMMARY:-}" ]]; then
    {
        echo "### Native AOT size ($rid)"
        echo
        echo "$table"
    } >> "$GITHUB_STEP_SUMMARY"
fi

exit $failed
