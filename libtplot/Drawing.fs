namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Drawing =
    // Returns a canvas of specified height and width with a box drawn along the borders.
    let Box (height: int) (width: int): Canvas =
        let boxCvs = Canvas.New height width
        
        // Create all the cell operations and apply them in one fold
        let operations = [
            // Corners
            {Row = 0; Col = 0}, UnicodeMarkers.BoxCornerTL
            {Row = 0; Col = width - 1}, UnicodeMarkers.BoxCornerTR
            {Row = height - 1; Col = 0}, UnicodeMarkers.BoxCornerBL
            {Row = height - 1; Col = width - 1}, UnicodeMarkers.BoxCornerBR
            
            // Top and bottom edges
            for col in 1 .. (width - 2) do
                {Row = 0; Col = col}, UnicodeMarkers.BoxH
                {Row = height - 1; Col = col}, UnicodeMarkers.BoxH
            
            // Left and right edges  
            for row in 1 .. (height - 2) do
                {Row = row; Col = 0}, UnicodeMarkers.BoxV
                {Row = row; Col = width - 1}, UnicodeMarkers.BoxV
        ]
        
        operations
        |> List.fold (fun canvas (pos, char) -> 
            Canvas.SetCell pos char canvas
        ) boxCvs

    // Returns a canvas of specified height and width, with a line drawn inside the canvas
    // with the coordinates as specified (with "Canvas" coordinate system: y increases downwards, starting 0,0).
    // Will probably complain if you try to draw outside the canvas.
    let Line (height: int) (width: int) (p0: Pixel) (p1: Pixel) (c: char): Canvas =
        let lineCvs = Canvas.New height width
        let points = Geometry.Bresenham p0 p1
        points
        |> List.fold (fun canvas p ->
            Canvas.SetCell p c canvas
        ) lineCvs

    let SparkLine (values: float[]) (width: int): Canvas =
        let cvs = Canvas.New 1 width
        let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]

        // First, bucket values into width buckets
        // If width > values.Length then there are only values.Length buckets
        let buckets = List.splitInto width (List.ofArray values)

        // For now, assume we can use the average of each to represent each bucket
        let bucketRepresentatives = List.map (fun vals -> List.average vals) buckets

        let bucketMax = List.max bucketRepresentatives
        let bucketMin = List.min bucketRepresentatives

        // Scale each value between max and min, such that the smallest value gets 0 and the largest value gets 7 (corresponding to indexes in chars)
        let scaledBucketReps = List.map (fun v -> 7.  * ((v - bucketMin) / (bucketMax - bucketMin))) bucketRepresentatives

        // plot each char, rounding the scaledBucketReps such that they map to an index of chars
        [0 .. buckets.Length - 1]
        |> List.fold (fun canvas xi ->
            let charsIdx = int(Math.Round(scaledBucketReps[xi]))
            Canvas.SetCell {Row = 0; Col = xi} chars[charsIdx] canvas
        ) cvs

    // Maybe move this to its own module? module Layout
    let CalculatePlotLayout (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig): PlotRegion =
        let yscStr = FloatFormat.FromScale ysc
        let xscStr = FloatFormat.FromScale xsc

        let yAxisWidth = yscStr.MaxChars + 1 // space for tick label + axis itself
        let xAxisHeight = 2 // Assume that x-axis labels are single-line, + axis itself

        // yAxisRegion, dataRegion assuming no title on top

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
            Col = yAxisWidth + 1
            Height = height - xAxisHeight
            Width = width - yAxisWidth
        }

        { 
            Total = { Row = 0; Col = 0; Height = height; Width = width }
            YAxis = yAxisRegion
            XAxis = xAxisRegion
            Data = dataRegion
        }

    // TODO: should have a decent text-drawing function. For now, this will do.
    // place text at the given row and col, left justified.
    let drawTextLeft (row: int) (col: int) (txt: string): (Pixel * char) list =
        let chars = txt |> Seq.toArray
        [ for charIdx in 0 .. (chars.Length - 1) do
            {Row = row; Col = col + charIdx}, chars[charIdx] ]
    // place text at the given row and col, right justified.
    let drawTextRight (row: int) (col: int) (txt: string): (Pixel * char) list =
        let chars = txt |> Seq.toArray |> Array.rev
        [ for charIdx in 0 .. (chars.Length - 1) do
            {Row = row; Col = col - charIdx}, chars[charIdx] ]

    let DrawYAxis (region: Region) (ysc: ScaleConfig) (ac: AxisConfig): (Pixel * char) list =
        let yscStr = FloatFormat.FromScale ysc
        let operations: (Pixel * char) list = [
            // Render the Y-axis
            for row in region.Row .. region.Height do
                yield {Row = row; Col = region.Col + region.Width}, UnicodeMarkers.BoxV

            // Render the Y-ticks
            yield! drawTextRight region.Row (region.Col + region.Width - 1) yscStr.Max
            yield! drawTextRight (region.Row + region.Height) (region.Col + region.Width - 1) yscStr.Min
        ]

        operations

    let DrawXAxis (region: Region) (xsc: ScaleConfig) (ac: AxisConfig): (Pixel * char) list =
        // note that the x-axis drawing includes the corner where the x and y axis intersect
        let xscStr = FloatFormat.FromScale xsc
        let operations: (Pixel * char) list = [
            // Render corner
            yield {Row = region.Row; Col = region.Col}, UnicodeMarkers.BoxCornerBL

            // Render X Axis (except for corner)
            for col in (region.Col + 1) .. (region.Col + region.Width) do // 0th index is the corner
                yield {Row = region.Row; Col = col}, UnicodeMarkers.BoxH
                
            // Tick rendering: Sticking to basic 2-tick system (like UnicodePlots)
            yield! drawTextLeft (region.Row + 1) (region.Col + 1) xscStr.Min
            yield! drawTextRight (region.Row + 1) (region.Col + region.Width - 1) xscStr.Max
        ]

        operations

    let ScatterPlot (height: int) (width: int) (xs: float list) (ys: float list): Canvas =
        // First, we need to figure out the amount of space we can allocate for the data region.

        let pts = List.zip xs ys

        // If biggggg lists, then maybe we'd want to calculate min/max in one pass
        let xsc: ScaleConfig = { Min = List.min xs; Max = List.max xs }
        let ysc: ScaleConfig = { Min = List.min ys; Max = List.max ys }

        let plotRegions = CalculatePlotLayout height width xsc ysc

        // TODO if the axis size doesn't give some minimum amount of space for the data region,
        // (either larger than height/width scatter or doesn't leave at least 10x10 or something)
        // then display a box with the error?

        // TODO somehow allow user to pass config for axis, ticks, etc?
        let ac: AxisConfig = { Show = true }

        let axisDrawOps = [
            yield! DrawYAxis plotRegions.YAxis ysc ac
            yield! DrawXAxis plotRegions.XAxis xsc ac
        ]
        // Kinda weird: mixing draw-ops with blitting, but blitting will be phased out ... eventually.
        let cvs = 
            axisDrawOps
            |> List.fold (fun canvas (pixel, char) ->
                Canvas.SetCell pixel char canvas
            ) (Canvas.New height width)

        let dr: DataRegion = { Height = plotRegions.Data.Height; Width = plotRegions.Data.Width; XScale = xsc; YScale = ysc }

        // Convert points to SubCells
        let subCells = 
            pts
            |> List.choose (fun (x, y) ->
                Chart.PointToPixel dr Braille {X = x; Y = y} // TODO how to expose to user what kind of resolution?
            )

        let scattercvs =
            Canvas.New dr.Height dr.Width
            |> Canvas.SetSubCells subCells Braille

        //  Blit scattercvs onto the main canvas

        cvs
        |> Canvas.Blit scattercvs {Row = plotRegions.Data.Row; Col = plotRegions.Data.Col}
