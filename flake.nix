{ description = "A flake to develop and build a dotnet project";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-25.05";
    flake-utils.url = "github:numtide/flake-utils";
  };

  outputs = { self, nixpkgs, flake-utils }:
    flake-utils.lib.eachDefaultSystem (system:
      let
        pkgs = import nixpkgs { inherit system; };
        
        # Package fflat as a dotnet global tool
        # Verrrrrry jank
        # Mostly LLM'd, so it feels hella duct-taped
        # https://claude.ai/chat/eb3b60eb-600a-4dd5-9433-b0ac2559835d
        # But at least it builds for now so whatever, I'll leave it in.
        # fflat still doesn't work:
        #    lld: error: unable to find library -ldl
        #    lld: error: unable to find library -lm
        #    lld: error: unable to find library -lz
        #    lld: error: unable to find library -lc
        #    lld: error: unable to find library -lrt
        #    lld: error: unable to find library -lgcc_s
        #    lld: error: unable to find library -lpthread
        fflat-unwrapped = pkgs.buildDotnetGlobalTool {
          pname = "fflat";
          version = "2.0.7";

          nugetHash = "sha256-852q1D8Om6vKaJQz6fvNsYw7UM3ZnFjeYzSVz0AQpl4=";

          dotnet-sdk = pkgs.dotnet-sdk_9;
          dotnet-runtime = pkgs.dotnet-runtime_9;

          nativeBuildInputs = [ pkgs.autoPatchelfHook ];
          buildInputs = [ 
            pkgs.stdenv.cc.cc.lib
            pkgs.zlib
            pkgs.libcxx
            pkgs.icu
            pkgs.openssl
          ];
          
          # Ignore missing dependencies - some may not be needed for core functionality
          autoPatchelfIgnoreMissingDeps = [ 
            "libc++abi.so.1"
            "libicui18n.so"
            "libicuuc.so"
            "libssl.so"
          ];

          # Keep glibc directory structure but remove conflicting libraries
          postInstall = ''
            # Remove bundled glibc libraries that conflict with system, but keep the directory
            find $out -path "*/lib/linux/*/glibc/*.so*" -type f -delete 2>/dev/null || true
            find $out -path "*/lib/linux/*/glibc/ld-linux*" -type f -delete 2>/dev/null || true
            
            # Set rpath for libobjwriter.so to find libc++abi.so.1
            if [ -f $out/lib/fflat/.store/fflat/2.0.7/fflat/2.0.7/tools/net9.0/any/libobjwriter.so ]; then
              patchelf --set-rpath "${pkgs.lib.makeLibraryPath [ pkgs.libcxx pkgs.stdenv.cc.cc.lib pkgs.zlib ]}" \
                $out/lib/fflat/.store/fflat/2.0.7/fflat/2.0.7/tools/net9.0/any/libobjwriter.so
            fi
          '';

          meta = with pkgs.lib; {
            description = "F# source code formatter";
            homepage = "https://github.com/JordanMarr/fflat";
            license = licenses.mit; # Update if different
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
            pkgs.dotnet-sdk_9
            pkgs.fsautocomplete
            pkgs.fantomas
            fflat  # Add fflat to your dev shell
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
            export PATH="$TOOLPATH:${pkgs.dotnet-sdk_9}/bin:$PATH"
            
            # Set up dotnet to find the runtime libraries
            export DOTNET_ROOT="${pkgs.dotnet-sdk_9}"
            export LD_LIBRARY_PATH="${pkgs.dotnet-sdk_9}/shared/Microsoft.NETCore.App/9.0.10:${pkgs.lib.makeLibraryPath [pkgs.stdenv.cc.cc]}''${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
          '';
        };
      });
}
