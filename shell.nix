{
  pkgs ? (
    let
      lock = builtins.fromJSON (builtins.readFile ./flake.lock);
    in
    import (fetchTarball {
      url = "https://github.com/NixOS/nixpkgs/archive/${lock.nodes.nixpkgs.locked.rev}.tar.gz";
      sha256 = lock.nodes.nixpkgs.locked.narHash;
    }) { }
  ),
}:

let
  inherit (pkgs) lib stdenv;

  # Packages that work on every supported platform (Linux and macOS).
  commonDependencies = with pkgs; [
    dotnet-sdk_10
    icu
    glfw
    openal
    freetype
    fontconfig
    fluidsynth
    soundfont-fluid
    zlib
    expat
    python3
    pre-commit # Trauma
    nixfmt
  ];

  # Linux-only: X11/Wayland, Mesa/DRM, ALSA/PipeWire, D-Bus and the GTK/Chromium stack.
  linuxDependencies = with pkgs; [
    libGL
    gtk3
    pango
    cairo
    atk
    glib
    gdk-pixbuf
    nss
    nspr
    at-spi2-atk
    at-spi2-core
    libdrm
    libxkbcommon
    libxcb
    libX11
    libXcomposite
    libXdamage
    libXext
    libXfixes
    libXrandr
    libxshmfence
    mesa
    alsa-lib
    pipewire
    dbus
    cups
    wayland
  ];

  dependencies = commonDependencies ++ lib.optionals stdenv.hostPlatform.isLinux linuxDependencies;
in
pkgs.mkShell {
  name = "space-station-14-devshell";
  buildInputs = lib.optionals stdenv.hostPlatform.isLinux [ pkgs.gtk3 ];
  packages = dependencies;
  shellHook = ''
    export ROBUST_SOUNDFONT_OVERRIDE=${pkgs.soundfont-fluid}/share/soundfonts/FluidR3_GM2-2.sf2
    export DOTNET_ROOT=${pkgs.dotnet-sdk_10}/share/dotnet
    export DOTNET_ROOT_X64=${pkgs.dotnet-sdk_10}/share/dotnet
  ''
  + lib.optionalString stdenv.hostPlatform.isLinux ''
    export GLIBC_TUNABLES=glibc.rtld.dynamic_sort=1
    export XDG_DATA_DIRS=$GSETTINGS_SCHEMAS_PATH
    export LD_LIBRARY_PATH=${lib.makeLibraryPath dependencies}
  ''
  + lib.optionalString stdenv.hostPlatform.isDarwin ''
    export DYLD_FALLBACK_LIBRARY_PATH=${lib.makeLibraryPath dependencies}''${DYLD_FALLBACK_LIBRARY_PATH:+:$DYLD_FALLBACK_LIBRARY_PATH}
  '';
}
