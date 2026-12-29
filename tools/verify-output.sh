#!/usr/bin/env bash
set -eu

if [ "$#" -ne 1 ]; then
  echo "Usage: $0 <output-directory>" >&2
  exit 2
fi

out="$1"
repo_root="$(cd "$(dirname "$0")/.." && pwd)"
manifest="$repo_root/4thof4th/content-manifest.txt"

if [ ! -d "$out" ]; then
  echo "Output directory not found: $out" >&2
  exit 1
fi

is_allowed() {
  local rel="$1"
  case "$rel" in
    4thof4th.exe|4thof4th.exe.mdb|4thof4th.pdb) return 0 ;;
    UsagiEngine.Core.dll|UsagiEngine.Core.dll.mdb|UsagiEngine.Core.pdb) return 0 ;;
    MonoGame.Framework.dll|MonoGame.Framework.dll.config) return 0 ;;
    maps/scenetest.ubm) return 0 ;;
    libSDL2-2.0.0.dylib|libopenal.1.dylib) return 0 ;;
    x86/SDL2.dll|x86/soft_oal.dll|x86/libSDL2-2.0.so.0|x86/libopenal.so.1) return 0 ;;
    x64/SDL2.dll|x64/soft_oal.dll|x64/libSDL2-2.0.so.0|x64/libopenal.so.1) return 0 ;;
  esac

  while IFS='|' read -r category path logical notes; do
    case "$category" in
      ""|\#*) continue ;;
      runtime-content)
        if [ "$rel" = "Content/$logical.xnb" ]; then return 0; fi
        ;;
      runtime-map)
        if [ "$rel" = "$logical" ]; then return 0; fi
        ;;
    esac
  done < "$manifest"
  return 1
}

missing=0
while IFS='|' read -r category path logical notes; do
  case "$category" in
    ""|\#*) continue ;;
    runtime-content)
      if [ ! -f "$out/Content/$logical.xnb" ]; then
        echo "Missing runtime content: Content/$logical.xnb" >&2
        missing=1
      fi
      ;;
    runtime-map)
      if [ ! -f "$out/$logical" ]; then
        echo "Missing runtime map: $logical" >&2
        missing=1
      fi
      ;;
  esac
done < "$manifest"

if [ ! -f "$out/4thof4th.exe" ] || [ ! -f "$out/UsagiEngine.Core.dll" ] || [ ! -f "$out/MonoGame.Framework.dll" ]; then
  echo "Missing core runtime assemblies in $out" >&2
  missing=1
fi

extra=0
while IFS= read -r file; do
  rel="${file#"$out"/}"
  if ! is_allowed "$rel"; then
    echo "Unexpected output file (not in allowlist): $rel" >&2
    extra=1
  fi
done < <(find "$out" -type f | sort)

if [ "$missing" -ne 0 ] || [ "$extra" -ne 0 ]; then
  exit 1
fi

echo "Output allowlist verified: $out"
