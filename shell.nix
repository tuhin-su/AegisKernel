{ pkgs ? import <nixpkgs> {} }:

pkgs.mkShell {
  name = "dotnet-shell";

  buildInputs = [
    pkgs.dotnet-sdk_9 
    pkgs.dotnet-ef
    pkgs.icu
    pkgs.postgresql_17
    pkgs.openssl
    pkgs.zlib
  ];

  shellHook = ''
    # Point .NET to the nix-store share directory
    export DOTNET_ROOT=${pkgs.dotnet-sdk_9}/share/dotnet
    
    # Standard paths
    export PATH="$PATH:$HOME/.dotnet/tools"

    echo "✅ Stacher Stable Shell Loaded (NixOS 25.11)"
    echo "--------------------------------"
    echo "• dotnet: $(dotnet --version)"
    echo "• psql:   $(psql --version)"
    echo "--------------------------------"
  '';
}