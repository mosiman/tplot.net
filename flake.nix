{ description = "A flake to develop and build a dotnet project";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-25.05";
    flake-utils.url = "github:numtide/flake-utils";
  };

  outputs = { self, nixpkgs, flake-utils }:
    flake-utils.lib.eachDefaultSystem (system:
      let
        pkgs = import nixpkgs { inherit system; };

        # Simple derivation that builds fflat from source
        fflat = pkgs.stdenv.mkDerivation rec {
          pname = "fflat";
          version = "2.0.7";

          src = pkgs.fetchFromGitHub {
            owner = "ieviev";
            repo = "fflat";
            rev = "main"; # or specific commit/tag
            sha256 = "sha256-0000000000000000000000000000000000000000000000000000"; # replace with actual hash
          };

          nativeBuildInputs = [ pkgs.dotnet-sdk_9 ];

          buildPhase = ''
            dotnet publish src/fflat -c Release -o $out/bin --nologo
          '';

          installPhase = ''
            mkdir -p $out/bin
            cp -r bin/* $out/bin/
          '';

          meta = with pkgs.lib; {
            description = "F# native script compiler";
            homepage = "https://github.com/ieviev/fflat";
            platforms = platforms.linux;
          };
        };
      in
      {
         devShell = pkgs.mkShell {
           buildInputs = [
             pkgs.dotnet-sdk_9
             pkgs.fsautocomplete
             pkgs.fantomas
             fflat
           ];
           shellHook = ''
             # Set up environment variables to play nice with per-project
             # dotnet tools and dotnet packages.
             # For example, install fsautocomplete with
             # `dotnet tool install fsautocomplete --tool-path=$TOOLPATH `
             # (fsautocomplete is not in nixpkgs)
             # Note that the only way to specify where tools are installed is
             # with the `--tool-path` option.

             export TOOLPATH="$(pwd)/.dotnet"
             export NUGET_PACKAGES="$(pwd)/.nuget"
             export PATH="$TOOLPATH:${fflat}/bin:${pkgs.dotnet-sdk_9}/bin:$PATH"
             export DOTNET_ROOT="${pkgs.dotnet-sdk_9}" # if you can't find libhostfxr.so, might help
           '';
         };
      });
}
