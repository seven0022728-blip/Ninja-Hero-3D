#!/usr/bin/env bash
set +x
set -euo pipefail

: "${DEVOPS_ENV:?Unity Build Automation precisa disponibilizar DEVOPS_ENV}"
: "${HERO10_ARCHIVE_URL:?Configure HERO10_ARCHIVE_URL para o ZIP privado da fase 40}"
if [[ "$HERO10_ARCHIVE_URL" == *$'\n'* || "$HERO10_ARCHIVE_URL" == *$'\r'* ]]; then
    printf '%s\n' 'Hero10 fase 40: HERO10_ARCHIVE_URL deve ocupar uma única linha.' >&2
    exit 1
fi
# Diretiva do Unity para mascarar o valor em logs.
printf '::mask-value::%s\n' "$HERO10_ARCHIVE_URL"

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
data_dir="$(python3 "$script_dir/stage_data.py")"
printf 'HERO10_DATA_DIR=%s\n' "$data_dir" >> "$DEVOPS_ENV"
printf '%s\n' 'Hero10 fase 40: NinjaData verificada e disponível para a pré-exportação.'
