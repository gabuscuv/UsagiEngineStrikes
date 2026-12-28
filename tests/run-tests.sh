#!/usr/bin/env sh
set -eu
cd "$(dirname "$0")/.."
xbuild tests/CharacterizationTests/CharacterizationTests.csproj /nologo /verbosity:minimal
mono tests/CharacterizationTests/bin/Debug/CharacterizationTests.exe "$@"
