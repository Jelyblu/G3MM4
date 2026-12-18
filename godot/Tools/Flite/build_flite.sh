#!/usr/bin/env bash
# Builds libg3mm4_flite.so (Flite + the game's voices + the g3mm4_flite.c shim) for the
# platforms the game speaks with Flite on, into godot/Tools/Flite/bin/<platform>/. The outputs are
# not committed (like the LiteRT-LM AAR): run this after a clone, and again after changing the
# shim or FLITE_COMMIT. Documented in documentacion/Systems/speech.md, «Librería nativa».
#
#   godot/Tools/Flite/build_flite.sh                 # linux-x86_64 and android-arm64
#   godot/Tools/Flite/build_flite.sh linux-x86_64    # one platform
#
# Env: G3MM4_FLITE_WORK (default ~/.cache/g3mm4/flite-build) holds the Flite checkout and the
# object files; ANDROID_NDK_HOME (default: the newest ~/Android/Sdk/ndk/*) for android-arm64.
set -euo pipefail

# festvox/flite master of 2022-05-16 (2.2 plus fixes): the build the author's voice demos used.
FLITE_REPO=https://github.com/festvox/flite.git
FLITE_COMMIT=6c9f20dc915b17f5619340069889db0aa007fcdc
# Keep in step with the voices[] table of g3mm4_flite.c.
VOICES=(cmu_us_slt cmu_us_rms cmu_us_awb cmu_us_kal16)
ANDROID_API=24

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORK="${G3MM4_FLITE_WORK:-$HOME/.cache/g3mm4/flite-build}"
PLATFORMS=("$@")
[ ${#PLATFORMS[@]} -eq 0 ] && PLATFORMS=(linux-x86_64 android-arm64)

fetch_flite() {
    if [ ! -d "$WORK/src/.git" ]; then
        mkdir -p "$WORK"
        git clone --quiet "$FLITE_REPO" "$WORK/src"
    fi
    git -C "$WORK/src" cat-file -e "$FLITE_COMMIT^{commit}" 2>/dev/null || git -C "$WORK/src" fetch --quiet origin
}

find_ndk() {
    if [ -n "${ANDROID_NDK_HOME:-}" ]; then echo "$ANDROID_NDK_HOME"; return; fi
    local sdk="${ANDROID_HOME:-${ANDROID_SDK_ROOT:-$HOME/Android/Sdk}}"
    ls -d "$sdk"/ndk/*/ 2>/dev/null | sort -V | tail -1 | sed 's:/$::'
}

build() {
    local platform="$1" tree="$WORK/$1" cc strip host=()
    case "$platform" in
        linux-x86_64)
            cc=${CC:-cc}; strip=strip ;;
        android-arm64)
            local ndk; ndk="$(find_ndk || true)"
            [ -d "$ndk" ] || { echo "No Android NDK: install one (sdkmanager \"ndk;29.0.14206865\") or set ANDROID_NDK_HOME." >&2; exit 1; }
            local tc="$ndk/toolchains/llvm/prebuilt/linux-x86_64/bin"
            cc="$tc/aarch64-linux-android$ANDROID_API-clang"; strip="$tc/llvm-strip"
            # Flite's configure only knows the gcc-era NDK; a plain aarch64 Linux host with the NDK's clang builds the libraries.
            host=(--host=aarch64-linux-gnu AR="$tc/llvm-ar" RANLIB="$tc/llvm-ranlib") ;;
        *) echo "Unknown platform $platform (linux-x86_64, android-arm64)" >&2; exit 1 ;;
    esac

    echo "== $platform: Flite $FLITE_COMMIT in $tree"
    rm -rf "$tree"
    git -C "$WORK/src" worktree prune
    git -C "$WORK/src" worktree add --quiet --detach "$tree" "$FLITE_COMMIT"
    (
        cd "$tree"
        CC="$cc" CFLAGS="-O2 -fPIC" ./configure --quiet --with-audio=none "${host[@]}" > configure.log
        # Serial make: Flite's makefiles break under -j. Only the libraries the shim links.
        make -C include > build.log
        make -C src >> build.log
        for dir in usenglish cmulex "${VOICES[@]}"; do make -C "lang/$dir" >> build.log; done
    )

    local lib; lib="$(ls -d "$tree"/build/*/lib)"
    local out="$HERE/bin/$platform"
    mkdir -p "$out"
    local archives=()
    for v in "${VOICES[@]}"; do archives+=("$lib/libflite_$v.a"); done
    # --exclude-libs keeps Flite's own symbols private: only the g3mm4_flite_* calls are exported.
    "$cc" -shared -fPIC -O2 -fvisibility=hidden -I "$tree/include" \
        -o "$out/libg3mm4_flite.so" "$HERE/g3mm4_flite.c" \
        "${archives[@]}" "$lib/libflite_usenglish.a" "$lib/libflite_cmulex.a" "$lib/libflite.a" \
        -lm -Wl,--exclude-libs,ALL -Wl,-soname,libg3mm4_flite.so -Wl,-z,max-page-size=16384
    "$strip" --strip-unneeded "$out/libg3mm4_flite.so"
    echo "   $out/libg3mm4_flite.so ($(du -h "$out/libg3mm4_flite.so" | cut -f1))"
}

fetch_flite
for p in "${PLATFORMS[@]}"; do build "$p"; done
