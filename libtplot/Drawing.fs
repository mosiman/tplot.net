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

    let DrawAxis (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (axisConfig: AxisConfig): (Pixel * char) list =
        // To display the axis, we need:
        // 1. the allocated space (height, width)
        // 2. the scale config (need to know the min and max)
        // 3. the axis config (do we show ticks? labels? etc)

        // Let's hard-code the axis space for now
        // TODO use label formatter and dynamically allocate space for the label
        let YAxisWidth = 10 + 1 // space for tick label + the axis itself
        let XAxisHeight = 1 + 1 // space for tick label + the axis itself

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

        // The right-most column of the YAxis canvas should be the axis itself being drawn.
        // The leftwards space is for ticks, labels, etc.
        let operations: (Pixel * char) list = [
            // Render Y Axis (except for corner)
            for row in 0 .. (height - XAxisHeight - 1) do // the final one should be a BoxBL element to play nice with the X axis
                yield {Row = row; Col = YAxisWidth - 1}, UnicodeMarkers.BoxV

            // Render corner
            yield {Row = height - XAxisHeight; Col = YAxisWidth - 1}, UnicodeMarkers.BoxCornerBL

            // Render X Axis (except for corner)
            for col in YAxisWidth .. (width - 1) do // 0th index is the corner
                yield {Row = height - XAxisHeight; Col = col}, UnicodeMarkers.BoxH
                
            // Tick rendering: Sticking to basic 2-tick system (like UnicodePlots)
            // (string someFloat) is often a very long string ... truncating to 4, but that's not the best way to do it. TODO stop hardcoding this.
            // Render Y-tick max, min
            yield! drawTextRight 0 (YAxisWidth - 2) (string ysc.Max).[..4]
            yield! drawTextRight (height - XAxisHeight - 1) (YAxisWidth - 2) (string ysc.Min).[..4]

            // Render X-tick min, max
            yield! drawTextLeft (height - XAxisHeight + 1) YAxisWidth (string xsc.Min).[..4]
            yield! drawTextRight (height - XAxisHeight + 1) (width - 1) (string xsc.Max).[..4]
        ]

        operations

    let ScatterPlot (height: int) (width: int) (xs: float list) (ys: float list): Canvas =
        // First, we need to figure out the amount of space we can allocate for the data region.

        let pts = List.zip xs ys

        // If biggggg lists, then maybe we'd want to calculate min/max in one pass
        let xsc: ScaleConfig = { Min = List.min xs; Max = List.max xs }
        let ysc: ScaleConfig = { Min = List.min ys; Max = List.max ys }

        let YAxisWidth = 11 // TODO stop double hard-coding this
        let XAxisHeight = 2 // Both the axis renderer and the plot renderer need the axis area, to know where to put the dataregion.

        // TODO somehow allow user to pass config for axis, ticks, etc?
        let ac: AxisConfig = { Show = true }

        let axisDrawOps = DrawAxis height width xsc ysc ac
        // Kinda weird: mixing draw-ops with blitting, but blitting will be phased out ... eventually.
        let cvs = 
            axisDrawOps
            |> List.fold (fun canvas (pixel, char) ->
                printfn "Setting cell %A with char %A" pixel char
                Canvas.SetCell pixel char canvas
            ) (Canvas.New height width)

        let dr: DataRegion = { Height = height - XAxisHeight; Width = width - YAxisWidth; XScale = xsc; YScale = ysc }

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

        printfn "cvs length1/length2: %A / %A" (Array2D.length1 cvs) (Array2D.length2 cvs)
        printfn "scattercvs length1/length2: %A / %A" (Array2D.length1 scattercvs) (Array2D.length2 scattercvs)

        cvs
        |> Canvas.Blit scattercvs {Row = 0; Col = YAxisWidth + 1}
