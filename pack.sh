#!/bin/bash
set +v
# HELP for this file
# --version 1.0.0 for use version

WITH_OUT_DEBUG=false
FRVERSION="2026.2.1"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --version) FRVERSION="$2"; shift 2 ;;
    *) shift ;;
  esac
done

dotnet run --project "./Pack/BuildScripts/buildScript.csproj" --target=PackOpenSource --config=Release --solution-filename=FastReport.OpenSource.sln --out-dir=fr_packages --vers=$FRVERSION