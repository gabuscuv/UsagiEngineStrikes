#!/usr/bin/env bash
# Usage: tools/package-release.sh [--skip-build] [--allow-untagged] [--output-dir DIR] [--os windows|linux|macos|all]
set -eu

repo_root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$repo_root"

skip_build=0
allow_untagged=0
output_dir="dist"
target_os="windows linux"

while [ "$#" -gt 0 ]; do
  case "$1" in
    --skip-build) skip_build=1 ;;
    --allow-untagged) allow_untagged=1 ;;
    --output-dir)
      shift
      if [ "$#" -eq 0 ]; then echo "--output-dir requires a value" >&2; exit 2; fi
      output_dir="$1"
      ;;
    --os)
      shift
      if [ "$#" -eq 0 ]; then echo "--os requires a value" >&2; exit 2; fi
      case "$1" in
        windows|linux|macos) target_os="$1" ;;
        all) target_os="windows linux macos" ;;
        *) echo "Unsupported --os value: $1 (expected windows, linux, macos or all)" >&2; exit 2 ;;
      esac
      ;;
    -h|--help)
      sed -n '1,80p' "$0" | sed -n '/^# Usage:/,/^$/p'
      exit 0
      ;;
    *) echo "Unknown argument: $1" >&2; exit 2 ;;
  esac
  shift
done

read_prop() {
  sed -n "s:.*<$1>\([^<]*\)</$1>.*:\1:p" Version.props | head -n 1
}

version="$(read_prop Version)"
assembly_version="$(read_prop AssemblyVersion)"
file_version="$(read_prop FileVersion)"

if [ -z "$version" ] || [ -z "$assembly_version" ] || [ -z "$file_version" ]; then
  echo "Version.props must define Version, AssemblyVersion and FileVersion" >&2
  exit 1
fi
case "$version" in
  *[!0-9A-Za-z.-]*|"")
    echo "Version is not a supported SemVer value: $version" >&2
    exit 1
    ;;
esac

core="${version%%-*}"
expected_assembly="$core.0"
if [ "$assembly_version" != "$expected_assembly" ] || [ "$file_version" != "$expected_assembly" ]; then
  echo "Version.props mismatch: Version=$version expects AssemblyVersion/FileVersion=$expected_assembly (got $assembly_version / $file_version)" >&2
  exit 1
fi

if [ "$allow_untagged" -eq 0 ] && [ -n "$(git status --porcelain)" ]; then
  echo "Working tree is not clean; commit/stash changes before packaging (or use --allow-untagged for local verification)." >&2
  exit 1
fi

commit="$(git rev-parse HEAD)"
tag="v$version"
tag_commit="$(git rev-parse -q --verify "refs/tags/$tag^{commit}" 2>/dev/null || true)"
tag_label="$tag"
if [ -z "$tag_commit" ]; then
  if [ "$allow_untagged" -eq 0 ]; then
    echo "Release tag $tag not found. Create it on HEAD or pass --allow-untagged for local verification." >&2
    exit 1
  fi
  tag_label="untagged"
elif [ "$tag_commit" != "$commit" ]; then
  if [ "$allow_untagged" -eq 0 ]; then
    echo "Release tag $tag points to $tag_commit, not HEAD $commit." >&2
    exit 1
  fi
  tag_label="untagged (tag $tag points to $tag_commit)"
fi

if [ "$skip_build" -eq 0 ]; then
  dotnet build UsagiEngine.Core/UsagiEngine.Core.csproj -c Release --nologo -v:q >/dev/null
  dotnet build UsagiEngine.Platform/UsagiEngine.Platform.csproj -c Release --nologo -v:q >/dev/null
  xbuild 4thof4th.sln /nologo /verbosity:minimal /p:Configuration=Release "/p:Platform=Any CPU" >/dev/null
fi

legacy_out="4thof4th/bin/DesktopGL/AnyCPU/Release"
bash tools/verify-output.sh "$legacy_out" legacy

if ! command -v monodis >/dev/null 2>&1; then
  echo "monodis is required to validate assembly versions" >&2
  exit 1
fi

assembly_version_of() {
  monodis --assembly "$1" | awk '/^Version:/{print $2; exit}'
}
custom_attr_value() {
  monodis --customattr "$1" 2>/dev/null \
    | grep "$2" \
    | grep -o '\["[^"]*"\]' \
    | head -n 1 \
    | sed 's/^\["//; s/"\]$//'
}

check_assembly() {
  file="$1"
  expected_assembly="$2"
  actual_assembly="$(assembly_version_of "$file")"
  actual_file="$(custom_attr_value "$file" AssemblyFileVersionAttribute)"
  actual_info="$(custom_attr_value "$file" AssemblyInformationalVersionAttribute)"
  if [ "$actual_assembly" != "$expected_assembly" ]; then
    echo "Unexpected AssemblyVersion for $file: expected $expected_assembly, got $actual_assembly" >&2
    exit 1
  fi
  if [ "$actual_file" != "$file_version" ]; then
    echo "Unexpected FileVersion for $file: expected $file_version, got $actual_file" >&2
    exit 1
  fi
  if [ "$actual_info" != "$version" ]; then
    echo "Unexpected InformationalVersion for $file: expected $version, got $actual_info" >&2
    exit 1
  fi
}

check_assembly "$legacy_out/4thof4th.exe" "$assembly_version"
check_assembly "$legacy_out/UsagiEngine.Core.dll" "$assembly_version"
check_assembly "$legacy_out/UsagiEngine.Platform.dll" "$assembly_version"

modern_rid_for_os() {
  case "$1" in
    windows) echo "win-x64" ;;
    linux) echo "linux-x64" ;;
    macos) echo "osx-x64" ;;
    *) echo "Unsupported OS: $1" >&2; exit 2 ;;
  esac
}

modern_publish_dir() {
  os="$1"
  rid="$(modern_rid_for_os "$os")"
  echo "4thof4th.Modern/bin/Release/net10.0/$rid/publish"
}

for os in $target_os; do
  rid="$(modern_rid_for_os "$os")"
  publish_dir="$(modern_publish_dir "$os")"
  if [ "$skip_build" -eq 0 ]; then
    dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r "$rid" \
      --self-contained false --nologo -v:q >/dev/null
  fi
  if [ ! -d "$publish_dir" ]; then
    echo "Missing modern publish output for $os ($publish_dir). Build it with: dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r $rid --self-contained false" >&2
    exit 1
  fi
  bash tools/verify-output.sh "$publish_dir" "modern-$os"
  check_assembly "$publish_dir/4thof4th.dll" "$assembly_version"
  check_assembly "$publish_dir/UsagiEngine.Platform.dll" "$assembly_version"
  check_assembly "$publish_dir/UsagiEngine.Fm.Nuked.dll" "$assembly_version"
done

mkdir -p "$output_dir"
output_dir="$(cd "$output_dir" && pwd)"
archives=()

copy_optional() {
  src="$1"
  dst="$2"
  if [ -f "$src" ]; then cp "$src" "$dst"; fi
}

copy_legal_and_build_info() {
  stage="$1"
  host_label="$2"
  runtime_label="$3"
  os="$4"
  include_nuked="$5"
  cp LICENSE NOTICE THIRD_PARTY_NOTICES.md README.md "$stage/"
  mkdir -p "$stage/LICENSES"
  for license in \
    Hardware.Info-MIT.txt \
    Microsoft-MIT.txt \
    MonoGame-3.6-LICENSE.txt \
    OpenAL-Soft-LGPL-2.0.txt \
    SDL2-zlib-LICENSE.txt; do
    cp "LICENSES/$license" "$stage/LICENSES/$license"
  done
  if [ "$include_nuked" = "1" ]; then
    cp LICENSES/LGPL-2.1.txt "$stage/LICENSES/LGPL-2.1.txt"
    cp RELINKING.md "$stage/RELINKING.md"
    cp -R third_party "$stage/third_party"
  fi
  cat > "$stage/BUILD-INFO.txt" <<EOF
Product: 4thof4th
Version: $version
AssemblyVersion: $assembly_version
CoreAssemblyVersion: $assembly_version
FileVersion: $file_version
Configuration: Release
Host: $host_label
Runtime: $runtime_label
TargetOS: $os
SourceCommit: $commit
SourceTag: $tag_label
Signed: false (unsigned prototype release; ClickOnce/manifest signing removed 2026-12-26)
EOF
}

archive_stage() {
  stage_root="$1"
  folder="$2"
  os="$3"
  if [ "$os" = "windows" ]; then
    archive="$output_dir/${folder}.zip"
    python3 - "$stage_root" "$folder" "$archive" <<'PY'
import os, sys, zipfile
root, folder, archive = sys.argv[1:4]
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as zf:
    for dirpath, dirnames, filenames in os.walk(os.path.join(root, folder)):
        dirnames.sort()
        filenames.sort()
        for name in filenames:
            full = os.path.join(dirpath, name)
            rel = os.path.relpath(full, root)
            zf.write(full, rel)
PY
  else
    archive="$output_dir/${folder}.tar.gz"
    tar -czf "$archive" -C "$stage_root" "$folder"
  fi
  archives+=("$(basename "$archive")")
}

package_modern_os() {
  os="$1"
  rid="$(modern_rid_for_os "$os")"
  publish_dir="$(modern_publish_dir "$os")"
  folder="4thof4th-${version}-${os}"
  stage_root="$(mktemp -d)"
  stage="$stage_root/$folder"
  mkdir -p "$stage"
  cp -R "$publish_dir/." "$stage/"
  copy_legal_and_build_info "$stage" \
    "modern net10.0 + MonoGame 3.8.6.1" \
    "$rid framework-dependent (requires .NET 10 runtime)" \
    "$os" \
    "1"
  archive_stage "$stage_root" "$folder" "$os"
  rm -rf "$stage_root"
}

package_legacy_os() {
  os="$1"
  folder="4thof4th-${version}-legacy-${os}"
  stage_root="$(mktemp -d)"
  stage="$stage_root/$folder"
  mkdir -p "$stage"

  for f in \
    4thof4th.exe \
    UsagiEngine.Core.dll \
    UsagiEngine.Platform.dll \
    Hardware.Info.dll \
    Hardware.Info.Core.dll \
    Microsoft.Bcl.AsyncInterfaces.dll \
    Microsoft.Extensions.DependencyInjection.Abstractions.dll \
    Microsoft.Extensions.Logging.Abstractions.dll \
    Microsoft.Win32.Registry.dll \
    System.Buffers.dll \
    System.CodeDom.dll \
    System.Diagnostics.PerformanceCounter.dll \
    System.Memory.dll \
    System.Numerics.Vectors.dll \
    System.Runtime.CompilerServices.Unsafe.dll \
    System.Security.AccessControl.dll \
    System.Security.Principal.Windows.dll \
    System.Threading.Tasks.Extensions.dll \
    MonoGame.Framework.dll \
    MonoGame.Framework.dll.config; do
    cp "$legacy_out/$f" "$stage/$f"
  done
  copy_optional "$legacy_out/4thof4th.exe.mdb" "$stage/4thof4th.exe.mdb"
  copy_optional "$legacy_out/UsagiEngine.Core.dll.mdb" "$stage/UsagiEngine.Core.dll.mdb"
  copy_optional "$legacy_out/4thof4th.exe.pdb" "$stage/4thof4th.exe.pdb"
  copy_optional "$legacy_out/UsagiEngine.Core.pdb" "$stage/UsagiEngine.Core.pdb"
  copy_optional "$legacy_out/UsagiEngine.Platform.pdb" "$stage/UsagiEngine.Platform.pdb"
  cp -R "$legacy_out/Content" "$stage/Content"
  cp -R "$legacy_out/maps" "$stage/maps"

  case "$os" in
    windows)
      mkdir -p "$stage/x86" "$stage/x64"
      for dir in x86 x64; do
        cp "$legacy_out/$dir/SDL2.dll" "$stage/$dir/SDL2.dll"
        cp "$legacy_out/$dir/soft_oal.dll" "$stage/$dir/soft_oal.dll"
      done
      ;;
    linux)
      mkdir -p "$stage/x86" "$stage/x64"
      for dir in x86 x64; do
        cp "$legacy_out/$dir/libSDL2-2.0.so.0" "$stage/$dir/libSDL2-2.0.so.0"
        cp "$legacy_out/$dir/libopenal.so.1" "$stage/$dir/libopenal.so.1"
      done
      ;;
    macos)
      cp "$legacy_out/libSDL2-2.0.0.dylib" "$stage/libSDL2-2.0.0.dylib"
      cp "$legacy_out/libopenal.1.dylib" "$stage/libopenal.1.dylib"
      ;;
  esac

  copy_legal_and_build_info "$stage" \
    "legacy net48 + MonoGame 3.6 (time-boxed parity/rollback)" \
    "Mono on Linux/macOS or .NET Framework 4.8 on Windows" \
    "$os" \
    "0"
  archive_stage "$stage_root" "$folder" "$os"
  rm -rf "$stage_root"
}

for os in $target_os; do
  package_modern_os "$os"
  package_legacy_os "$os"
done

(
  cd "$output_dir"
  rm -f SHA256SUMS
  sha256sum "${archives[@]}" > SHA256SUMS
)

echo "Packaged release $version (source $commit, tag: $tag_label):"
for os in $target_os; do
  echo "  $output_dir/4thof4th-${version}-${os}.*"
  echo "  $output_dir/4thof4th-${version}-legacy-${os}.*"
done
echo "  $output_dir/SHA256SUMS"
