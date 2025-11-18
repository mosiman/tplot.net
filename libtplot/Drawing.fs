namespace libtplot

open System;


[<RequireQualifiedAccess>]
module Drawing =

    let applyColor (ops: DrawOp list) (color: Color option): DrawOp list =
        // It's kinda doodoo that we generate ops and then have to do another pass to apply color,
        // but I was too lazy to change all the DrawOp.New calls to include |> WithForeground ...
        // This is low hanging fruit for when we need to eek out some more performance.

        match color with
        | Some _ -> ops |> List.map(fun op -> op |> DrawOp.WithForeground color)
        | None -> ops

    // Returns a drawing with points contained within height/width
    let Box (height: int) (width: int) (color: Color option): DrawOp list =
        // Create all the cell operations and apply them in one fold
        let operations = [
            // Corners
            DrawOp.New {Row = 0; Col = 0} UnicodeMarkers.BoxCornerTL
            DrawOp.New {Row = 0; Col = width - 1} UnicodeMarkers.BoxCornerTR
            DrawOp.New {Row = height - 1; Col = 0} UnicodeMarkers.BoxCornerBL
            DrawOp.New {Row = height - 1; Col = width - 1} UnicodeMarkers.BoxCornerBR
            
            // Top and bottom edges
            for col in 1 .. (width - 2) do
                DrawOp.New {Row = 0; Col = col} UnicodeMarkers.BoxH
                DrawOp.New {Row = height - 1; Col = col} UnicodeMarkers.BoxH
            
            // Left and right edges  
            for row in 1 .. (height - 2) do
                DrawOp.New {Row = row; Col = 0} UnicodeMarkers.BoxV
                DrawOp.New {Row = row; Col = width - 1} UnicodeMarkers.BoxV
        ]

        applyColor operations color

    // Returns a drawing of specified height and width, with a line drawn inside the given rectangle
    // with the coordinates as specified (with "Canvas" coordinate system: y increases downwards, starting 0,0).
    // Will probably complain if you try to draw outside the canvas.
    let Line (height: int) (width: int) (p0: Pixel) (p1: Pixel) (c: char) (color: Color option): DrawOp list =
        let points = Geometry.Bresenham p0 p1
        let operations =
            points
            |> List.map (fun p ->
                DrawOp.New p c
            )

        applyColor operations color

    let SparkLine (height: int) (width: int) (color: Color option) (values: float[]): DrawOp list =
        match values with
        | [||] -> []
        | _ ->
            let cvs = Canvas.New 1 width
            let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]

            // First, bucket values into width buckets
            // If width > values.Length then there are only values.Length buckets
            let buckets = List.splitInto width (List.ofArray values)

            // For now, assume we can use the average of each to represent each bucket
            let bucketRepresentatives = List.map (fun vals -> List.average vals) buckets

            let bucketMax = List.max bucketRepresentatives
            let bucketMin = List.min bucketRepresentatives

            // Scale each value between max and min, such that the smallest value gets 0 and the largest value gets (height * 8) - 1 (corresponding to indexes in chars)
            let maxValIdx = float ((height * chars.Length) - 1)
            let scaledBucketReps = List.map (fun v -> maxValIdx  * ((v - bucketMin) / (bucketMax - bucketMin))) bucketRepresentatives

            // plot each char, rounding the scaledBucketReps such that they map to an index of chars
            let operations = 
                [0 .. buckets.Length - 1]
                |> List.map (fun xi ->
                    let charsIdx = int(Math.Round(scaledBucketReps[xi]))
                    let fullBlocks = charsIdx / chars.Length
                    let partialBlocks = charsIdx % chars.Length

                    let drawOps = [
                        // Draw the full blocks
                        for i in (height - fullBlocks) .. (height - 1)  do
                            yield DrawOp.New {Row = i; Col = xi} chars[chars.Length - 1]
                        // Draw the partial block
                        // In the case where partialBlocks = 0:
                        // If there were no full blocks, use chars[0] because I don't like the look of an empty column.
                        // But if there was a full block, then use ' '
                        if partialBlocks = 0 && fullBlocks = 0 then
                            yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = xi} chars[partialBlocks]
                        else if partialBlocks = 0 && fullBlocks > 0 then
                            yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = xi} ' '
                        else
                            yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = xi} chars[partialBlocks]
                    ]

                    drawOps
                )
                |> List.concat
            applyColor operations color

    // TODO: should have a decent text-drawing function. For now, this will do.
    // place text at the given row and col, left justified.
    let drawTextLeft (row: int) (col: int) (color: Color option) (txt: string): DrawOp list =
        let chars = txt |> Seq.toArray
        let operations = 
            [ for charIdx in 0 .. (chars.Length - 1) do
                DrawOp.New {Row = row; Col = col + charIdx} chars[charIdx] ]
        applyColor operations color
    // place text at the given row and col, right justified.
    let drawTextRight (row: int) (col: int) (color: Color option) (txt: string): DrawOp list =
        let chars = txt |> Seq.toArray |> Array.rev
        let operations = 
            [ for charIdx in 0 .. (chars.Length - 1) do
                DrawOp.New {Row = row; Col = col - charIdx} chars[charIdx] ]
        applyColor operations color

    let DrawYAxis (region: Region) (ysc: ScaleConfig) (ac: AxisConfig) (color: Color option) (labelFmt: Option<float -> string>): DrawOp list =
        let yscStr = ac.TickFormatter ysc

        let operations: DrawOp list = [
            // Render the Y-axis
            for row in region.Row .. region.Height do
                yield DrawOp.New {Row = row; Col = region.Col + region.Width} UnicodeMarkers.BoxV

            // Render the Y-ticks
            yield! drawTextRight region.Row (region.Col + region.Width - 1) None yscStr.Max
            yield! drawTextRight (region.Row + region.Height) (region.Col + region.Width - 1) None yscStr.Min
        ]

        applyColor operations color

    let DrawXAxis (region: Region) (xsc: ScaleConfig) (ac: AxisConfig) (color: Color option) (labelFmt: Option<float -> string>): DrawOp list =
        // note that the x-axis drawing includes the corner where the x and y axis intersect
        let xscStr = ac.TickFormatter xsc

        let operations: DrawOp list = [
            // Render corner
            yield DrawOp.New {Row = region.Row; Col = region.Col} UnicodeMarkers.BoxCornerBL

            // Render X Axis (except for corner)
            for col in (region.Col + 1) .. (region.Col + region.Width) do // 0th index is the corner
                yield DrawOp.New {Row = region.Row; Col = col} UnicodeMarkers.BoxH
                
            // Tick rendering: Sticking to basic 2-tick system (like UnicodePlots)
            yield! drawTextLeft (region.Row + 1) (region.Col + 1) None xscStr.Min
            yield! drawTextRight (region.Row + 1) (region.Col + region.Width) None xscStr.Max
        ]

        applyColor operations color

    let DrawBar (height: int) (ysc: ScaleConfig) (color: Color option) (col: int) (y: float): DrawOp list =
        // Draws a bar at col and height y, scaled to ysx
        let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]
        let maxValIdx = float ((height * chars.Length) - 1)
        let scaledY = maxValIdx  * ((y - ysc.Min) / (ysc.Max - ysc.Min))

        let charIdx = int(Math.Round(scaledY))

        let fullBlocks = charIdx / chars.Length
        let partialBlocks = charIdx % chars.Length

        let drawOps = [
            // Draw the full blocks
            for i in (height - fullBlocks) .. (height - 1)  do
                yield DrawOp.New {Row = i; Col = col} chars[chars.Length - 1]
            // Draw the partial block
            // In the case where partialBlocks = 0:
            // If there were no full blocks, use chars[0] because I don't like the look of an empty column.
            // But if there was a full block, it should be a no-op
            if partialBlocks = 0 && fullBlocks = 0 then
                yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = col} chars[partialBlocks]
            // else if partialBlocks = 0 && fullBlocks > 0 then
                // yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = col} ' '
            else
                yield DrawOp.New {Row = (height - 1) - fullBlocks; Col = col} chars[partialBlocks]
        ]

        applyColor drawOps color

    // Pixel represents the where the candle starts from the top
    let DrawCandle (height: int) (ysc: ScaleConfig) (pixel: Pixel) (candle: OHLC): DrawOp list =
        // We will use the following characters to render a candle:
        // There exists eighth-resolution lower and upper blocks to represent the candle body at 1/8 resolution. E.g.
        //     - Upper one eighth: ▔
        //     - Lower five-eighths: ▅
        //     - Used in conjunction with the quarter / half blocks
        // Unfortunately, I can't find any vertical bars at that resolution. The best I can find is at half resolution:
        //     - Box drawings light down / up: ╷ , ╵ , in conjunction with the full │
        // Braille is a possibility for 1/4 resolution, but the elements will be offset from the center, unless we combine two brailles side by side to centre the wick.
        // Another possibility, is to use coloured eighth blocks to represent the wicks. To transition from an non-unit body element to a non-unit wick
        //    element, we will need to do some clever stuff with the background.
        // Another possibility, is to use horizontal one eighth blocks, e.g. horizontal one eighth block 4 🭸 but again it could be difficult to paint that
        //    along with the candle body if they happen to share the same pixel.

        // For now, just doing 1:1 resolution and we'll figure out the rest later
        let floatToRow (height: int) (ysc: ScaleConfig) (f: float): int =
            // For now -- resolution of 1:1
            // clamp f to [0, height - 1] linearly mapping to [ysc.Min, ysc.Max]
            let continuousIndex = float(height - 1) * ( (f - ysc.Min) / (ysc.Max - ysc.Min))
            int(float(height) - Math.Round(continuousIndex))

        let bodyTop = if candle.Open > candle.Close then candle.Open else candle.Close
        let bodyBot = if candle.Open > candle.Close then candle.Close else candle.Open

        // Range goes from top to bottom
        let highWickRange = [ candle.High; bodyTop ]
        let lowWickRange = [ bodyBot; candle.Low ]
        let bodyRange = [bodyTop; bodyBot]

        let drawOps = [
            let ftr = floatToRow height ysc
            for idx in ftr(lowWickRange[0]) .. ftr(lowWickRange[1]) do
                yield DrawOp.New {Col = pixel.Col; Row = pixel.Row + idx} UnicodeMarkers.BoxV

            for idx in ftr(highWickRange[0]) .. ftr(highWickRange[1]) do
                yield DrawOp.New {Col = pixel.Col; Row = pixel.Row + idx} UnicodeMarkers.BoxV

            // drawing body last prioritizes drawing body over wicks
            // Note that drawing full-width blocks right next to each other is pretty ugly, so trying to use heavy vertical
            // Might be worth spacing out candlestick though idk
            for idx in ftr(bodyRange[0]) .. ftr(bodyRange[1]) do
                match candle.Close - candle.Open with
                | x when x > 0 -> yield DrawOp.New {Col = pixel.Col; Row = pixel.Row + idx} UnicodeMarkers.BoxVHeavy |> DrawOp.WithForeground (Some Colors.green)
                | x when x < 0 -> yield DrawOp.New {Col = pixel.Col; Row = pixel.Row + idx} UnicodeMarkers.BoxVHeavyTripleDash |> DrawOp.WithForeground (Some Colors.red)
                | x when x = 0 -> yield DrawOp.New {Col = pixel.Col; Row = pixel.Row + idx} UnicodeMarkers.BoxHV
                | _ -> ()
        ]
        drawOps

    let bucketedOHLC (width: int) (xsc: ScaleConfig) (candles: OHLC list): (int * OHLC) list =
            candles
            |> List.groupBy(fun c ->
                // Scale the candles [0, width - 1] and return the width index index
                let timeSpan = xsc.Max - xsc.Min
                let t = float c.Timestamp.Ticks
                // If we have a "degenerate" range as the nerds would say, plot everything in the middle
                let normalized = if timeSpan <= 0.0 then float width / 2.0 else (t - xsc.Min) / timeSpan
                let scaledIndex = normalized * float width
                // Clamp index to be within [0, width - 1]
                int scaledIndex |> max 0 |> min (width - 1)
            )
            |> List.map ( fun (idx, cg) ->
                // Take the first open, last close, max high, and min low. Timestamp is on the open.
                let o = cg |> List.sortBy(fun c -> c.Timestamp) |> List.head
                let h = cg |> List.maxBy(fun c -> c.High)
                let l = cg |> List.minBy(fun c -> c.Low)
                let c = cg |> List.sortBy(fun c -> c.Timestamp) |> List.last

                idx, { Timestamp = o.Timestamp; Open = o.Open; High = h.High; Low = l.Low; Close = c.Close}
            )

    let bucketedOHLCV (width: int) (xsc: ScaleConfig) (candles: OHLCV list): (int * OHLCV) list =
            candles
            |> List.groupBy(fun c ->
                // Scale the candles [0, width - 1] and return the width index index
                let timeSpan = xsc.Max - xsc.Min
                let t = float c.Timestamp.Ticks
                // If we have a "degenerate" range as the nerds would say, plot everything in the middle
                let normalized = if timeSpan <= 0.0 then float width / 2.0 else (t - xsc.Min) / timeSpan
                let scaledIndex = normalized * float width
                // Clamp index to be within [0, width - 1]
                int scaledIndex |> max 0 |> min (width - 1)
            )
            |> List.map ( fun (idx, cg) ->
                // Take the first open, last close, max high, and min low. Timestamp is on the open.
                let o = cg |> List.sortBy(fun c -> c.Timestamp) |> List.head
                let h = cg |> List.maxBy(fun c -> c.High)
                let l = cg |> List.minBy(fun c -> c.Low)
                let c = cg |> List.sortBy(fun c -> c.Timestamp) |> List.last

                // For volume, not sure if I should be using sum instead?
                // Problem with sum is that it fucks up the y-axis scale,
                // and the actual summed volume isn't known earlier.
                // Either bodge it and overwrite the ysc in DrawVolume, or use an aggregate that
                // stays within ysc (like avg, median, etc)
                let v = cg |> List.map(fun c -> c.Volume) |> List.sum

                idx, { Timestamp = o.Timestamp; Open = o.Open; High = h.High; Low = l.Low; Close = c.Close; Volume = v}
            )
        
    let DrawCandlesticks (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (candles: OHLC list): DrawOp list =
        // NOTE: CandlestickPlot COMBINES CANDLES so that it fits within the data region.
        // TODO: make this configurable in the future (but not now, too much effort)
        //       - Dense data: (more candles than width) option to switch to lineplot of avg or close or something like that
        //       - Sparse data: (less candles than width) option to switch to braille candles that expand to the width.
        //       - Specify color for bull bar vs bear bar

        let bucketedCandles = bucketedOHLC width xsc candles

        [ for idx, c in bucketedCandles do
            yield! DrawCandle (height - 1) ysc {Row = 0; Col = idx} c ]

    let DrawVolume (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (color: Color option) (candles: OHLCV list): DrawOp List =

        let bucketedCandles = bucketedOHLCV width xsc candles

        // Since bucketedCandles sums the volume, we need to adjust the y-axis scale
        let ysc' = {
            Max = bucketedCandles |> List.map(fun (_, c) -> c.Volume) |> List.max
            Min = bucketedCandles |> List.map(fun (_, c) -> c.Volume) |> List.min
        }

        let drawOps = [
            for idx, c in bucketedCandles do
                // yield! DrawBar (height - 1) ysc' color idx c.Volume
                yield! DrawBar height ysc' color idx c.Volume
        ]

        drawOps

    let DrawScatter (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (color: Color option) (pts: (float * float) list): DrawOp list =
        // TODO refactor PointToPixel so that it doesn't take a dataregion? feels awkward
        let dr = { Height = height; Width = width; XScale = xsc; YScale = ysc }

        // Convert points to SubCells
        let subCells = 
            pts
            |> List.choose (fun (x, y) ->
                Geometry.PointToPixel dr Braille {X = x; Y = y} // TODO how to expose to user what kind of resolution?
            )

        let operations = Canvas.DrawSubCells subCells Braille

        applyColor operations color

    let DrawLines (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (color: Color option) (pts: (float * float) list): DrawOp list =
        // Draws lines between the points
        // TODO refactor PointToPixel so that it doesn't take a dataregion? feels awkward
        let dr = { Height = height; Width = width; XScale = xsc; YScale = ysc }

        // Convert points to SubCells
        let subCells = 
            pts
            |> List.choose (fun (x, y) ->
                Geometry.PointToPixel dr Braille {X = x; Y = y} // TODO how to expose to user what kind of resolution?
            )

        // Pretty sure I'm drawing the boundaries twice but whatever
        let subCellLines = 
            subCells
            |> List.windowed 2
            |> List.map(fun subcellPair ->
                let c0 = subcellPair[0]
                let c1 = subcellPair[1]
                Geometry.BresenhamSubcell Braille c0 c1
            )
            |> List.concat

        let operations = Canvas.DrawSubCells subCellLines Braille

        applyColor operations color


    let DrawHighlightColumns (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (color: Color option) (xs: float list): DrawOp list =
        // Emits DrawOps at the column corresponding with xs in the dataregion, using color as the background.
        // All rows at the specified column will be highlighted.
        [ for x in xs do
            let normalized = (x - xsc.Min) / (xsc.Max - xsc.Min)
            let scaledIndex = int(normalized * float width) |> max 0 |> min (width - 1)
            yield! [ for row in 0 .. (height - 1) do DrawOp.New {Row = row; Col = scaledIndex} ' ' |> DrawOp.WithBackground color ] ]
