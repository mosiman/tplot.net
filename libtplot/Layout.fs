namespace libtplot

open System;


type Layout =
    | Plot of Plot
    | VStack of VStackConfig
and VStackConfig = {
    Plots: Layout list
    Weights: float list
    ShareXAxis: bool
}

module Layout =
    type AnnotatedLayout<'a> = {
        Node: Layout
        Annotation: 'a
        Children: AnnotatedLayout<'a> list
    }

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

        {| xsc = xsc; ysc = ysc |}

    // Bubble up info from children to parent, annotating each node of the layout tree
    let rec private measureLayout (layout: Layout): AnnotatedLayout<{| yAxisWidth: int; xscs: ScaleConfig list |}> =
        match layout with
        | Plot p ->
            // Get scaleconfigs
            // Calculate y-axis width
            let sc = plotScaleConfigs p
            let yAxisWidth = (p.YAxis.TickFormatter sc.ysc).MaxChars
            { Node = layout; Annotation = {| yAxisWidth = yAxisWidth; xscs = [sc.xsc] |}; Children = [] }
        | VStack vs ->
            // measurelayout on all children, and then get max yAxisWidth, collect list of xsc
            let measurements =
                vs.Plots
                |> List.map(fun p -> measureLayout p)
            let maxYAxisWidth =
                measurements
                |> List.map(fun m ->
                    m.Annotation.yAxisWidth
                )
                |> List.max
            let allXsc =
                measurements
                |> List.collect(fun m ->
                    m.Annotation.xscs
                )
            { Node = layout; Annotation = {| yAxisWidth = maxYAxisWidth; xscs = allXsc |}; Children = measurements }

    let private splitHeight (h: int) (weights: float list): int list =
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

    type private LayoutContext = {
        YAxisWidth: int
        SharedXsc: ScaleConfig option
    }

    // Render top-down, passing constraints down to children via LayoutContext
    let rec private renderLayout (height: int) (width: int) (ctx: LayoutContext) (al: AnnotatedLayout<{| yAxisWidth: int; xscs: ScaleConfig list |}>): DrawOp list =

        match al.Node with
        | Plot p ->
            // use the width from the layout context
            let w = ctx.YAxisWidth + 1 // add 1 for the axis itself
            let sc = plotScaleConfigs p
            
            // Use the shared X-axis if given, else use the one we just computed.
            let xsc =
                match ctx.SharedXsc with
                | Some sc -> sc
                | None -> sc.xsc

            let region = plotLayout height width w 2 // hardcode xaxis height to 2 for now

            Plot.Render p region xsc sc.ysc

        | VStack vs ->
            // Compute the appropriate layout context to pass down.
            let w = al.Annotation.yAxisWidth
            // If sharedXsc is given we MUST use it. Otherwise, if we are starting a new "sharing boundary", compute the scale.
            let sharedXsc =
                match ctx.SharedXsc, vs.ShareXAxis with
                | Some xsc, _ -> Some xsc
                | None,     false -> None
                | None,     true ->  // Compute the minX, maxX over all xsc
                    Some { 
                        Min = al.Annotation.xscs |> List.map(fun x -> x.Min) |> List.min
                        Max = al.Annotation.xscs |> List.map(fun x -> x.Max) |> List.max
                    }

            let ctx' = { YAxisWidth = w; SharedXsc = sharedXsc }

            let heights = splitHeight height vs.Weights
            let drawOps = [ 
                for idx in 0 .. al.Children.Length - 1 do
                    let ops = renderLayout (heights[idx]) width ctx' (al.Children[idx])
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
        let ctx = { 
            YAxisWidth = lm.Annotation.yAxisWidth
            SharedXsc = None // TODO: render takes a viewRangeX param and we pass that in?
        }
        let ops = renderLayout height width ctx lm
        ops
