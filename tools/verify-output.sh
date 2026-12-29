#!/usr/bin/env bash
set -eu

if [ "$#" -lt 1 ] || [ "$#" -gt 2 ]; then
  echo "Usage: $0 <output-directory> [legacy|modern]" >&2
  exit 2
fi

out="$1"
profile="${2:-legacy}"
repo_root="$(cd "$(dirname "$0")/.." && pwd)"
manifest="$repo_root/4thof4th/content-manifest.txt"

if [ "$profile" != "legacy" ] && [ "$profile" != "modern" ]; then
  echo "Unknown profile: $profile (expected legacy or modern)" >&2
  exit 2
fi

if [ ! -d "$out" ]; then
  echo "Output directory not found: $out" >&2
  exit 1
fi

is_allowed() {
  local rel="$1"
  case "$profile" in
    legacy)
      case "$rel" in
        4thof4th.exe|4thof4th.exe.mdb|4thof4th.pdb) return 0 ;;
        UsagiEngine.Core.dll|UsagiEngine.Core.dll.mdb|UsagiEngine.Core.pdb) return 0 ;;
        UsagiEngine.Platform.dll|UsagiEngine.Platform.pdb) return 0 ;;
        Hardware.Info.dll|Hardware.Info.Core.dll) return 0 ;;
        Microsoft.Bcl.AsyncInterfaces.dll|Microsoft.Extensions.DependencyInjection.Abstractions.dll) return 0 ;;
        Microsoft.Extensions.Logging.Abstractions.dll|Microsoft.Win32.Registry.dll) return 0 ;;
        System.Buffers.dll|System.CodeDom.dll|System.Diagnostics.PerformanceCounter.dll) return 0 ;;
        System.Memory.dll|System.Numerics.Vectors.dll|System.Runtime.CompilerServices.Unsafe.dll) return 0 ;;
        System.Security.AccessControl.dll|System.Security.Principal.Windows.dll) return 0 ;;
        System.Threading.Tasks.Extensions.dll) return 0 ;;
        MonoGame.Framework.dll|MonoGame.Framework.dll.config) return 0 ;;
        maps/scenetest.ubm) return 0 ;;
        libSDL2-2.0.0.dylib|libopenal.1.dylib) return 0 ;;
        x86/SDL2.dll|x86/soft_oal.dll|x86/libSDL2-2.0.so.0|x86/libopenal.so.1) return 0 ;;
        x64/SDL2.dll|x64/soft_oal.dll|x64/libSDL2-2.0.so.0|x64/libopenal.so.1) return 0 ;;
      esac
      ;;
    modern)
      case "$rel" in
        4thof4th|4thof4th.exe|4thof4th.dll|4thof4th.pdb|4thof4th.deps.json|4thof4th.runtimeconfig.json|4thof4th.runtimeconfig.dev.json) return 0 ;;
        MonoGame.Framework.dll|NVorbis.dll) return 0 ;;
        UsagiEngine.Core.dll|UsagiEngine.Core.pdb) return 0 ;;
        UsagiEngine.Platform.dll|UsagiEngine.Platform.pdb) return 0 ;;
        Hardware.Info.dll|Hardware.Info.Core.dll) return 0 ;;
        Microsoft.Extensions.DependencyInjection.Abstractions.dll|Microsoft.Extensions.Logging.Abstractions.dll) return 0 ;;
        System.CodeDom.dll|System.Configuration.ConfigurationManager.dll) return 0 ;;
        System.Diagnostics.EventLog.dll|System.Diagnostics.PerformanceCounter.dll) return 0 ;;
        System.Management.dll|System.Security.Cryptography.ProtectedData.dll) return 0 ;;
        maps/scenetest.ubm) return 0 ;;
        runtimes/android-*/native/libopenal.so) return 0 ;;
        runtimes/ios*/native/libopenal.a) return 0 ;;
        runtimes/linux-*/native/libSDL2-2.0.so.0|runtimes/linux-*/native/libopenal.so) return 0 ;;
        runtimes/osx/native/libSDL2-2.0.0.dylib|runtimes/osx/native/libopenal.dylib) return 0 ;;
        runtimes/win-*/native/SDL2.dll|runtimes/win-*/native/openal.dll) return 0 ;;
        runtimes/win/lib/net8.0/System.Diagnostics.EventLog.Messages.dll) return 0 ;;
        runtimes/win/lib/net8.0/System.Diagnostics.EventLog.dll) return 0 ;;
        runtimes/win/lib/net8.0/System.Diagnostics.PerformanceCounter.dll) return 0 ;;
        runtimes/win/lib/net8.0/System.Management.dll) return 0 ;;
      esac
      ;;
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

if [ "$profile" = "legacy" ]; then
  if [ ! -f "$out/4thof4th.exe" ] || [ ! -f "$out/UsagiEngine.Core.dll" ] \
    || [ ! -f "$out/UsagiEngine.Platform.dll" ] || [ ! -f "$out/Hardware.Info.dll" ] \
    || [ ! -f "$out/MonoGame.Framework.dll" ]; then
    echo "Missing core legacy runtime assemblies in $out" >&2
    missing=1
  fi
else
  if [ ! -f "$out/4thof4th.dll" ] || [ ! -f "$out/4thof4th.deps.json" ] || [ ! -f "$out/4thof4th.runtimeconfig.json" ] \
    || [ ! -f "$out/UsagiEngine.Core.dll" ] || [ ! -f "$out/UsagiEngine.Platform.dll" ] \
    || [ ! -f "$out/Hardware.Info.dll" ] || [ ! -f "$out/MonoGame.Framework.dll" ]; then
    echo "Missing core modern runtime assemblies in $out" >&2
    missing=1
  fi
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

echo "Output allowlist verified ($profile): $out"
