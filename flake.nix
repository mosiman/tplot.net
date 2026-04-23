{ description = "A flake to develop and build a dotnet project";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-25.05";
    unstable.url = "github:NixOS/nixpkgs/nixos-unstable";
    flake-utils.url = "github:numtide/flake-utils";
  };

  outputs = { self, nixpkgs, unstable, flake-utils }:
    flake-utils.lib.eachDefaultSystem (system:
      let
        pkgs = import nixpkgs { inherit system; };
        pkgsunstable = import unstable { inherit system; };

        sagefs = pkgs.buildDotnetGlobalTool {
          pname = "SageFs";
          version = "0.6.192";

          executables = [ "sagefs" ];

          nugetHash = "sha256-3PBWjRig8Al/SzPXx891TcUCKw52hAjhF1FgPR5Af78=";

          dotnet-sdk = pkgsunstable.dotnet-sdk_10;
          dotnet-runtime = pkgsunstable.dotnet-runtime_10;

          meta = with pkgs.lib; {
            description = "Eliminates the F# edit-build-run cycle by providing a live development server with hot reload, full project context, and live unit testing.";
            homepage = "https://github.com/willehrendreich/sagefs";
            platforms = platforms.unix;
          };
        };
        
        # Package fflat as a dotnet global tool.
        # This wrapper is a pragmatic compatibility layer for the current Nix environment.
        # https://claude.ai/chat/eb3b60eb-600a-4dd5-9433-b0ac2559835d
        # https://claude.ai/chat/630b6156-a13f-4e94-adab-967af4501b05
        fflat-unwrapped = pkgs.buildDotnetGlobalTool {
          pname = "fflat";
          version = "2.0.7";

          nugetHash = "sha256-852q1D8Om6vKaJQz6fvNsYw7UM3ZnFjeYzSVz0AQpl4=";

          dotnet-sdk = pkgs.dotnet-sdk_10;
          dotnet-runtime = pkgs.dotnet-runtime_10;

          nativeBuildInputs = [ pkgs.autoPatchelfHook ];
          buildInputs = [ 
            pkgs.stdenv.cc.cc.lib
            pkgs.zlib
            pkgs.libcxx
            pkgs.icu
            pkgs.openssl
          ];
          
          # Ignore missing dependencies - some may not be needed for core functionality
          # We'll worry about these when we need to?
          autoPatchelfIgnoreMissingDeps = [ 
            "libc++abi.so.1"
            "libicui18n.so"
            "libicuuc.so"
            "libssl.so"
          ];

          postInstall = ''
            # Find the glibc directory
            GLIBC_DIR=$(find $out -type d -path "*/lib/linux/*/glibc" | head -n1)
            
            if [ -n "$GLIBC_DIR" ]; then
              # Remove bundled libraries
              rm -f "$GLIBC_DIR"/*.so* "$GLIBC_DIR"/ld-linux*
              
              # Symlink system libraries (both versioned and unversioned)
              ln -s ${pkgs.glibc}/lib/libc.so.6 "$GLIBC_DIR/"
              ln -s ${pkgs.glibc}/lib/libc.so.6 "$GLIBC_DIR/libc.so"
              ln -s ${pkgs.glibc}/lib/libdl.so.2 "$GLIBC_DIR/"
              ln -s ${pkgs.glibc}/lib/libdl.so.2 "$GLIBC_DIR/libdl.so"
              ln -s ${pkgs.glibc}/lib/libm.so.6 "$GLIBC_DIR/"
              ln -s ${pkgs.glibc}/lib/libm.so.6 "$GLIBC_DIR/libm.so"
              ln -s ${pkgs.glibc}/lib/libpthread.so.0 "$GLIBC_DIR/"
              ln -s ${pkgs.glibc}/lib/libpthread.so.0 "$GLIBC_DIR/libpthread.so"
              ln -s ${pkgs.glibc}/lib/librt.so.1 "$GLIBC_DIR/"
              ln -s ${pkgs.glibc}/lib/librt.so.1 "$GLIBC_DIR/librt.so"
              ln -s ${pkgs.zlib}/lib/libz.so.1 "$GLIBC_DIR/"
              ln -s ${pkgs.zlib}/lib/libz.so.1 "$GLIBC_DIR/libz.so"
              ln -s ${pkgs.stdenv.cc.cc.lib}/lib/libgcc_s.so.1 "$GLIBC_DIR/"
              ln -s ${pkgs.stdenv.cc.cc.lib}/lib/libgcc_s.so.1 "$GLIBC_DIR/libgcc_s.so"
            fi
            
            # Patch libobjwriter.so
            if [ -f $out/lib/fflat/.store/fflat/2.0.7/fflat/2.0.7/tools/net9.0/any/libobjwriter.so ]; then
              patchelf --set-rpath "${pkgs.lib.makeLibraryPath [ pkgs.libcxx pkgs.stdenv.cc.cc.lib pkgs.zlib ]}" \
                $out/lib/fflat/.store/fflat/2.0.7/fflat/2.0.7/tools/net9.0/any/libobjwriter.so
            fi
          '';

          meta = with pkgs.lib; {
            description = "F# native script compiler ";
            homepage = "https://github.com/ieviev/fflat";
            platforms = platforms.unix;
          };
        };

        # Wrap fflat to ensure system libraries are available
        fflat = pkgs.runCommand "fflat-wrapped" {
          nativeBuildInputs = [ pkgs.makeWrapper ];
        } ''
          mkdir -p $out/bin
          makeWrapper ${fflat-unwrapped}/bin/fflat $out/bin/fflat \
            --prefix LD_LIBRARY_PATH : "${pkgs.lib.makeLibraryPath [ 
              pkgs.libcxx 
              pkgs.stdenv.cc.cc.lib 
              pkgs.zlib 
              pkgs.icu 
              pkgs.openssl 
            ]}"
        '';
      in
      {
        # Expose fflat as a package output
        packages.fflat = fflat;
        packages.default = fflat;


        devShell = pkgs.mkShell {
          buildInputs = [
            pkgsunstable.dotnet-sdk_10
            pkgsunstable.fsautocomplete
            pkgs.omnisharp-roslyn
            pkgs.roslyn-ls
            pkgs.csharpier
            pkgs.fantomas
            fflat  # Add fflat to your dev shell
            sagefs
            pkgs.ncurses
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
            export PATH="$TOOLPATH:${pkgsunstable.dotnet-sdk_10}/bin:$PATH"
            
            # Set up dotnet to find the runtime libraries
            export DOTNET_ROOT="${pkgsunstable.dotnet-sdk_10}"
            # export LD_LIBRARY_PATH="${pkgs.dotnet-sdk_9}/shared/Microsoft.NETCore.App/9.0.10:${pkgs.lib.makeLibraryPath [pkgs.stdenv.cc.cc]}''${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
            export LD_LIBRARY_PATH="$LD_LIBRARY_PATH:${pkgs.ncurses}/lib"
          '';
        };
      });
}
