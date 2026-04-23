namespace libtplot

open System;


// TODO: series can be labelled, displayed in legend, alternate drawing characters, etc.
// Should SeriesConfig be global to all series or should there be one config per type of series?
type SeriesConfig = {
    Color: Color option
}

// If we want to eventually expose this as some sort of shared library, maybe it makes sense to use
// arrays and primitive types. But that's a later problem
type Series =
    | Candlestick of (OHLC list * SeriesConfig option)
    | Volume of (OHLCV list * SeriesConfig option)
    | Scatter of ((float * float) list * SeriesConfig option)
    | Line of ((float * float) list * SeriesConfig option)
    | ColumnHighlight of (float list * SeriesConfig option)

type Plot = {
    Series: Series list
    XAxis: AxisConfig
    YAxis: AxisConfig
}

module Plot =
    let New () =
        let defaultAxisConfig = { Show = true; AxisType = Numeric; TickFormatter = FloatFormat.FromScaleFloat }
        { Series = []; XAxis = defaultAxisConfig; YAxis = defaultAxisConfig }

    let tickToString (tickFloat: float) =
        // ticks is originally int64
        let tickInt = int64 tickFloat
        let dt = DateTime tickInt
        dt.ToString()

    let asTimeSeries (plot: Plot) =
        { plot with XAxis = {Show = true; AxisType = Time; TickFormatter = FloatFormat.FromScaleTime} }

    let withCandlesticks (candles: OHLC list) (plot: Plot) =
        { plot with Series = plot.Series @ [ Candlestick (candles, None)] }

    let withVolume (candles: OHLCV list) (plot: Plot) =
        { plot with Series = plot.Series @ [ Volume (candles, None)] }

    let withScatter (scatter: (float * float) list) (color: Color option) (plot: Plot) =
        { plot with Series = plot.Series @ [ Scatter (scatter, Some {Color = color}) ] }


    let withLines (points: (float * float) list) (color: Color option) (plot: Plot) =
        { plot with Series = plot.Series @ [ Line (points, Some {Color = color}) ] }

    let withColumnHighlight (xs: float list) (color: Color option) (plot: Plot) =
        { plot with Series = plot.Series @ [ ColumnHighlight (xs, Some {Color = color}) ] }

    // Maybe move this to its own module? module Layout
    let CalculatePlotLayout (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig): PlotRegion =
        let yscStr = FloatFormat.FromScaleFloat ysc

        let xscStr = FloatFormat.FromScaleFloat xsc

        let yAxisWidth = yscStr.MaxChars + 1 // space for tick label + axis itself
        let xAxisHeight = 2 // Assume that x-axis labels are single-line, + axis itself

        // TODO: add title region?

        let yAxisRegion = {
            Row = 0
            Col = 0
            Width = yAxisWidth - 1
            Height = height - xAxisHeight - 1
        }

        // We're gonna let the X-axis handle rendering the bottom corner of the axis (where the y-axis and x-axis intersect)
        // Also note that the x-axis region does not extend to the left of the y-axis (below the y-axis): nothing handles that area
        let xAxisRegion = {
            Row = height - xAxisHeight
            Col = yAxisWidth - 1
            Width = width - yAxisWidth
            Height = xAxisHeight
        }

        let dataRegion = {
            Row = 0
            Col = yAxisWidth
            Height = height - xAxisHeight
            Width = width - yAxisWidth
        }

        { 
            Total = { Row = 0; Col = 0; Height = height; Width = width }
            YAxis = yAxisRegion
            XAxis = xAxisRegion
            Data = dataRegion
        }

    let render (height: int) (width: int) (plot: Plot): DrawOp list =
        // 1. Compute scaleConfigs over all series
        let allXY = 
            plot.Series
            |> List.map(fun s ->
                // Candlestick timestamps need to be converted to floats
                match s with
                | Candlestick (dat, config) -> 
                    {| 
                        XMax = Some (float (List.maxBy (fun (c: OHLC) -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        XMin = Some (float (List.minBy (fun (c: OHLC) -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        YMax = Some ((List.maxBy (fun (c: OHLC) -> c.High) dat).High)
                        YMin = Some ((List.minBy (fun (c: OHLC) -> c.Low) dat).Low)
                    |}
                | Volume (dat, config) -> 
                    {| 
                        XMax = Some (float (List.maxBy (fun (c: OHLCV) -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        XMin = Some (float (List.minBy (fun (c: OHLCV) -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        YMax = Some ( dat |> List.map(fun c -> c.Volume) |> List.max )
                        YMin = Some ( dat |> List.map(fun c -> c.Volume) |> List.min )
                    |}
                | Scatter (dat, config) ->
                    {| 
                        XMax = Some (dat |> List.map(fun d -> d |> fst) |> List.max)
                        XMin = Some (dat |> List.map(fun d -> d |> fst) |> List.min)
                        YMax = Some (dat |> List.map(fun d -> d |> snd) |> List.max)
                        YMin = Some (dat |> List.map(fun d -> d |> snd) |> List.min)
                    |}
                | Line (dat, config) ->
                    {| 
                        XMax = Some (dat |> List.map(fun d -> d |> fst) |> List.max)
                        XMin = Some (dat |> List.map(fun d -> d |> fst) |> List.min)
                        YMax = Some (dat |> List.map(fun d -> d |> snd) |> List.max)
                        YMin = Some (dat |> List.map(fun d -> d |> snd) |> List.min)
                    |}
                | ColumnHighlight (dat, config) -> // only xs are specified, so there's no ymin/ymax
                    {| 
                        XMax = Some (dat |> List.max)
                        XMin = Some (dat |> List.min)
                        YMax = None
                        YMin = None
                    |}
            )

        let xsc: ScaleConfig = {
            Min = allXY |> List.choose(fun xy -> xy.XMin) |> List.min
            Max = allXY |> List.choose(fun xy -> xy.XMax) |> List.max
        }

        let ysc: ScaleConfig = {
            Min = allXY |> List.choose(fun xy -> xy.YMin) |> List.min
            Max = allXY |> List.choose(fun xy -> xy.YMax) |> List.max
        }

        // 2. Compute PlotLayout
        // TODO if the axis size doesn't give some minimum amount of space for the data region,
        // (either larger than height/width scatter or doesn't leave at least 10x10 or something)
        // then display a box with the error? similar to when btop is sized too small
        let plotRegions = CalculatePlotLayout height width xsc ysc
        let dr: DataRegion = { Height = plotRegions.Data.Height; Width = plotRegions.Data.Width; XScale = xsc; YScale = ysc }

        // 3. Compute DrawOps for each series to the dataregion in order
        let drawOps = [
            yield! Drawing.DrawYAxis plotRegions.YAxis ysc plot.YAxis None None
            yield! Drawing.DrawXAxis plotRegions.XAxis xsc plot.XAxis None None
            
            for s in plot.Series do
                let dataDrawOps = 
                    match s with
                    | Candlestick cs -> 
                        Drawing.DrawCandlesticks dr.Height dr.Width xsc ysc (cs |> fst)
                    | Volume cs -> 
                        let color = 
                            match (cs |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawVolume dr.Height dr.Width xsc ysc color (cs |> fst)
                    | Scatter pts -> 
                        let color = 
                            match (pts |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawScatter dr.Height dr.Width xsc ysc color (pts |> fst) 
                    | Line pts -> 
                        let color = 
                            match (pts |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawLines dr.Height dr.Width xsc ysc color (pts |> fst) 
                    | ColumnHighlight s ->
                        let color =
                            match (s |> snd) with
                            | Some x -> x.Color
                            | None -> None

                        let xs = s |> fst
                        Drawing.DrawHighlightColumns dr.Height dr.Width xsc ysc color xs
                yield! dataDrawOps |> Canvas.TranslateDrawOps plotRegions.Data.Row plotRegions.Data.Col
        ]

        drawOps

    let Render (plot: Plot) (plotRegions: PlotRegion) (xsc: ScaleConfig) (ysc: ScaleConfig): DrawOp list =
        let dr: DataRegion = { Height = plotRegions.Data.Height; Width = plotRegions.Data.Width; XScale = xsc; YScale = ysc }

        // 3. Compute DrawOps for each series to the dataregion in order
        let drawOps = [
            yield! Drawing.DrawYAxis plotRegions.YAxis ysc plot.YAxis None None
            yield! Drawing.DrawXAxis plotRegions.XAxis xsc plot.XAxis None None
            
            for s in plot.Series do
                let dataDrawOps = 
                    match s with
                    | Candlestick cs -> 
                        Drawing.DrawCandlesticks dr.Height dr.Width xsc ysc (cs |> fst)
                    | Volume cs ->
                        let color = 
                            match (cs |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawVolume dr.Height dr.Width xsc ysc color (cs |> fst)
                    | Scatter pts -> 
                        let color = 
                            match (pts |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawScatter dr.Height dr.Width xsc ysc color (pts |> fst) 
                    | Line pts -> 
                        let color = 
                            match (pts |> snd) with
                            | Some x -> x.Color
                            | None -> None
                        Drawing.DrawLines dr.Height dr.Width xsc ysc color (pts |> fst) 
                    | ColumnHighlight s ->
                        let color =
                            match (s |> snd) with
                            | Some x -> x.Color
                            | None -> None

                        let xs = s |> fst
                        Drawing.DrawHighlightColumns dr.Height dr.Width xsc ysc color xs
                yield! dataDrawOps |> Canvas.TranslateDrawOps plotRegions.Data.Row plotRegions.Data.Col
        ]

        drawOps

