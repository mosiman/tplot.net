# tplot.net

`tplot.net` is an F# plotting library for rendering charts directly in the terminal. The current focus is dense, information-heavy output for quantitative and time-series data, with support for stacked layouts, shared axes, candlesticks, scatter plots, lines, and column highlights.

It is still an early-stage project, but the codebase already demonstrates a clean rendering pipeline:

1. Convert typed series data into plot/layout descriptions.
2. Compute shared scales and terminal regions.
3. Render draw operations into a canvas.
4. Emit ANSI text for display in a terminal UI or console app.

![Example output showing two vertically stacked plots sharing an x-axis](screenshots/example.png)

## Features

- Terminal-native chart rendering in F#
- Candlestick, scatter, line, volume, and column-highlight series
- Vertical plot stacking with weighted layout splits
- Shared x-axis support across stacked plots
- ANSI canvas output for direct console rendering
- Sample integration with [Terminal.Gui](https://github.com/gui-cs/Terminal.Gui)

## Example

```fsharp
open libtplot

Layout.VStack {
    Plots = [
        Layout.Plot (
            Plot.New ()
            |> Plot.asTimeSeries
            |> Plot.withCandlesticks candles
            |> Plot.withScatter movingAverage (Some Colors.cyan)
        )
        Layout.Plot (
            Plot.New ()
            |> Plot.asTimeSeries
            |> Plot.withLines signal (Some Colors.yellow)
        )
    ]
    Weights = [0.75; 0.25]
    ShareXAxis = true
}
|> Layout.Render 40 120
|> Canvas.Paint (Canvas.New 40 120)
|> Canvas.RenderAnsi
|> printfn "%s"
```

## Repository Layout

- `libtplot/`: core F# library
- `libtplot.tests/`: xUnit test project
- `examples/terminalgui/`: interactive sample app
- `data/`: sample market data used for local experimentation
- `screenshots/`: example output for documentation

## Development

Prerequisites:

- .NET 10 SDK
- Optional: Nix with flakes enabled for the provided dev shell

Useful commands:

```bash
dotnet test tplot.net.sln -nodeReuse:false -maxcpucount:1
dotnet run --project examples/terminalgui/terminalgui.csproj
```

The solution also includes a `flake.nix` development environment with the SDK, formatters, and supporting tools used during development.

## Current Status

This is a personal project under active iteration. The public API is not stable yet, but the repo is intended to show:

- functional-first modeling in F#
- terminal graphics/layout work
- test coverage around rendering behavior
- a small but coherent multi-project .NET codebase

## Roadmap

- Improve the `Terminal.Gui` example into a more usable chart explorer
- Add titles and legends
- Add histogram and heatmap support
- Refine axis formatting and labeling
- Explore a friendlier C# API surface
