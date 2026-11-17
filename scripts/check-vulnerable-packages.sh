#!/usr/bin/env bash
# Fails if any NuGet package (direct or transitive) has a known vulnerability.
#
# Why a script: "dotnet list package --vulnerable" returns exit code 0 even when
# it finds vulnerable packages. So we must read its output ourselves.

# -e: stop on the first failing command. -u: unknown variable is an error.
# -o pipefail: a failure inside a pipe is not hidden.
set -euo pipefail

# Force English output, so the text we search for below is always the same.
# This only affects this script's own process.
export DOTNET_CLI_UI_LANGUAGE=en

# The command runs its own restore first (SDK 10). If it fails (no network,
# a failed restore), set -e stops the script here with a non-zero exit code.
# That is "fail closed".
report=$(dotnet list AgentTells.slnx package --vulnerable --include-transitive)

echo "$report"

# We give the text to grep with "<<<" instead of "echo ... |". With a pipe,
# grep -q stops reading at the first match, echo can get SIGPIPE, and with
# pipefail the whole check would count as failed. "<<<" has no pipe.

# Red: at least one project lists vulnerable packages.
if grep -q "has the following vulnerable packages" <<< "$report"; then
    echo "FAIL: vulnerable packages found (see the list above)."
    exit 1
fi

# Also fail closed: if we cannot see the normal "no vulnerable packages" line,
# the output is not what we expect, so we do not trust it.
if ! grep -q "has no vulnerable packages" <<< "$report"; then
    echo "FAIL: could not confirm that there are no vulnerable packages."
    exit 1
fi

echo "OK: no vulnerable packages."
