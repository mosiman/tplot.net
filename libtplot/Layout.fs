namespace libtplot

open System;

type Layout =
    | Plot of Plot
    | VStack of {| Plots: Layout list; Weights: float list; ShareXAxis: bool |}

module Layout =
    // Calculates the layout for a single plot
    let plotLayout (height: int) (width: int) (ywidth: int) (xheight: int): PlotRegion =
        let yAxisRegion = {
            Row = 0
            Col = 0
            Width = ywidth - 1
            Height = height - xheight - 1
        }

        // We're gonna let the X-axis handle rendering the bottom corner of the axis (where the y-axis and x-axis intersect)
        // Also note that the x-axis region does not extend to the left of the y-axis (below the y-axis): nothing handles that area
        let xAxisRegion = {
            Row = height - xheight
            Col = ywidth - 1
            Width = width - ywidth
            Height = xheight
        }

        let dataRegion = {
            Row = 0
            Col = ywidth
            Height = height - xheight
            Width = width - ywidth
        }

        { 
            Total = { Row = 0; Col = 0; Height = height; Width = width }
            YAxis = yAxisRegion
            XAxis = xAxisRegion
            Data = dataRegion
        }

    let plotScaleConfigs (plot: Plot): {| xsc: ScaleConfig; ysc: ScaleConfig |} =
        let allXY = 
            plot.Series
            |> List.map(fun s ->
                // Candlestick timestamps need to be converted to floats
                match s with
                | Candlestick (dat, config) -> 
                    {| 
                        XMax = Some (float (List.maxBy (fun c -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        XMin = Some (float (List.minBy (fun c -> float c.Timestamp.Ticks) dat).Timestamp.Ticks)
                        YMax = Some ((List.maxBy (fun c -> c.High) dat).High)
                        YMin = Some ((List.minBy (fun c -> c.Low) dat).Low)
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

        {| xsc = xsc; ysc = ysc |}

    type LayoutMeasurement =
        | PlotMeasurement of {| Plot: Plot; SharedXsc: ScaleConfig option; YAxisWidth: int |}
        | VStackMeasurement of {| Children: LayoutMeasurement list; Weights: float list; YAxisWidth: int |}

    let rec measureLayout (layout: Layout): LayoutMeasurement =
        match layout with
        | Plot p ->
            // Get scaleconfigs
            // Calculate y-axis width
            let sc = plotScaleConfigs p
            let yAxisWidth = (p.YAxis.TickFormatter sc.ysc).MaxChars
            PlotMeasurement {| Plot = p; YAxisWidth = yAxisWidth |}
        | VStack vs ->
            // measurelayout on all children, and then get max
            let measurements =
                vs.Plots
                |> List.map(fun p -> measureLayout p)
            let maxYAxisWidth =
                measurements
                |> List.map(fun m ->
                    match m with
                    | PlotMeasurement x -> x.YAxisWidth
                    | VStackMeasurement x -> x.YAxisWidth
                )
                |> List.max
            VStackMeasurement {| Children = measurements; Weights = vs.Weights; YAxisWidth = maxYAxisWidth |}

    let splitHeight (h: int) (weights: float list): int list =
        let normalizedWeights = 
            let total = List.sum weights
            if total = 0.0 then List.map (fun _ -> 1.0 / float weights.Length) weights
            else List.map (fun w -> w / total) weights
        
        let exact = normalizedWeights |> List.map (fun w -> float h * w)
        let floors = exact |> List.map int
        let remainder = h - (List.sum floors)
        
        if remainder = 0 then floors
        else
            exact
            |> List.mapi (fun i e -> (i, e - float floors.[i]))
            |> List.sortByDescending snd
            |> List.take remainder
            |> List.fold (fun (acc: int[]) (i, _) -> acc.[i] <- acc.[i] + 1; acc) (Array.ofList floors)
            |> Array.toList

    let rec renderLayout (height: int) (width: int) (lm: LayoutMeasurement): DrawOp list =
        match lm with
        | PlotMeasurement m ->
            let p = m.Plot
            let w = m.YAxisWidth + 1 // m.YAxisWidth is the max width of the tick label, + 1 for the axis itself
            let sc = plotScaleConfigs p
            let region = plotLayout height width w 2 // hardcode xaxis height to 2 for now

            Plot.Render p region sc.xsc sc.ysc
        | VStackMeasurement m ->
            let heights = splitHeight height m.Weights
            let drawOps = [ 
                for idx in 0 .. m.Children.Length - 1 do
                    let ops = renderLayout (heights[idx]) width (m.Children[idx])
                    let hSoFar = heights[0 .. (idx - 1)]
                    match hSoFar with
                    | [] -> yield! ops // first doesn't need to be translated downwards
                    | _ -> yield! Canvas.TranslateDrawOps (List.sum hSoFar) 0 ops
            ]

            drawOps

    let Render (height: int) (width: int) (layout: Layout): DrawOp list =
        // Rendering will take a two-pass approach
        // 1. Get measurements, so that we can determine the appropriate shared values amongst all plots
        // 2. Actually render

        let lm = measureLayout layout
        let ops = renderLayout height width lm
        ops
