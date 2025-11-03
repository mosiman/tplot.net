namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Drawing =
    // Returns a drawing with points contained within height/width
    let Box (height: int) (width: int): DrawOp list =
        // Create all the cell operations and apply them in one fold
        let operations = [
            // Corners
            {Pixel = {Row = 0; Col = 0}; Char = UnicodeMarkers.BoxCornerTL; Foreground = None; Background = None}
            {Pixel = {Row = 0; Col = width - 1}; Char = UnicodeMarkers.BoxCornerTR; Foreground = None; Background = None}
            {Pixel = {Row = height - 1; Col = 0}; Char = UnicodeMarkers.BoxCornerBL; Foreground = None; Background = None}
            {Pixel = {Row = height - 1; Col = width - 1}; Char = UnicodeMarkers.BoxCornerBR; Foreground = None; Background = None}
            
            // Top and bottom edges
            for col in 1 .. (width - 2) do
                {Pixel = {Row = 0; Col = col}; Char = UnicodeMarkers.BoxH; Foreground = None; Background = None}
                {Pixel = {Row = height - 1; Col = col}; Char = UnicodeMarkers.BoxH; Foreground = None; Background = None}
            
            // Left and right edges  
            for row in 1 .. (height - 2) do
                {Pixel = {Row = row; Col = 0}; Char = UnicodeMarkers.BoxV; Foreground = None; Background = None}
                {Pixel = {Row = row; Col = width - 1}; Char = UnicodeMarkers.BoxV; Foreground = None; Background = None}
        ]
        
        operations

    // Returns a drawing of specified height and width, with a line drawn inside the given rectangle
    // with the coordinates as specified (with "Canvas" coordinate system: y increases downwards, starting 0,0).
    // Will probably complain if you try to draw outside the canvas.
    let Line (height: int) (width: int) (p0: Pixel) (p1: Pixel) (c: char): DrawOp list =
        let points = Geometry.Bresenham p0 p1
        points
        |> List.map (fun p ->
            {Pixel = p; Char = c; Foreground = None; Background = None}
        )

    let SparkLine (values: float[]) (width: int): DrawOp list =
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
        |> List.map (fun xi ->
            let charsIdx = int(Math.Round(scaledBucketReps[xi]))
            { Pixel = {Row = 0; Col = xi}; Char = chars[charsIdx]; Foreground = None; Background = None}
        )

    // TODO: should have a decent text-drawing function. For now, this will do.
    // place text at the given row and col, left justified.
    let drawTextLeft (row: int) (col: int) (txt: string): DrawOp list =
        let chars = txt |> Seq.toArray
        [ for charIdx in 0 .. (chars.Length - 1) do
            {Pixel = {Row = row; Col = col + charIdx}; Char = chars[charIdx]; Foreground = None; Background = None} ]
    // place text at the given row and col, right justified.
    let drawTextRight (row: int) (col: int) (txt: string): DrawOp list =
        let chars = txt |> Seq.toArray |> Array.rev
        [ for charIdx in 0 .. (chars.Length - 1) do
            {Pixel = {Row = row; Col = col - charIdx}; Char = chars[charIdx]; Foreground = None; Background = None} ]

    let DrawYAxis (region: Region) (ysc: ScaleConfig) (ac: AxisConfig) (labelFmt: Option<float -> string>): DrawOp list =
        let yscStr = 
            match labelFmt with
            | None -> FloatFormat.FromScale ysc
            | Some f -> 
                let max = f ysc.Max
                let min = f ysc.Min
                let maxChars = [max; min] |> List.map (fun s -> s.Length) |> List.max
                {| Max = max; Min = min; MaxChars = maxChars |}


        let operations: DrawOp list = [
            // Render the Y-axis
            for row in region.Row .. region.Height do
                yield {Pixel = {Row = row; Col = region.Col + region.Width}; Char = UnicodeMarkers.BoxV; Foreground = None; Background = None}

            // Render the Y-ticks
            yield! drawTextRight region.Row (region.Col + region.Width - 1) yscStr.Max
            yield! drawTextRight (region.Row + region.Height) (region.Col + region.Width - 1) yscStr.Min
        ]

        operations

    let DrawXAxis (region: Region) (xsc: ScaleConfig) (ac: AxisConfig) (labelFmt: Option<float -> string>): DrawOp list =
        // note that the x-axis drawing includes the corner where the x and y axis intersect
        let xscStr = FloatFormat.FromScale xsc
        let xscStr = 
            match labelFmt with
            | None -> FloatFormat.FromScale xsc
            | Some f -> 
                let max = f xsc.Max
                let min = f xsc.Min
                let maxChars = [max; min] |> List.map (fun s -> s.Length) |> List.max
                {| Max = max; Min = min; MaxChars = maxChars |}
        let operations: DrawOp list = [
            // Render corner
            yield {Pixel = {Row = region.Row; Col = region.Col}; Char = UnicodeMarkers.BoxCornerBL; Foreground = None; Background = None}

            // Render X Axis (except for corner)
            for col in (region.Col + 1) .. (region.Col + region.Width) do // 0th index is the corner
                yield {Pixel = {Row = region.Row; Col = col}; Char = UnicodeMarkers.BoxH; Foreground = None; Background = None}
                
            // Tick rendering: Sticking to basic 2-tick system (like UnicodePlots)
            yield! drawTextLeft (region.Row + 1) (region.Col + 1) xscStr.Min
            yield! drawTextRight (region.Row + 1) (region.Col + region.Width) xscStr.Max
        ]

        operations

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
                yield {Pixel = {Col = pixel.Col; Row = pixel.Row + idx}; Char = UnicodeMarkers.BoxV; Foreground = None; Background = None}

            for idx in ftr(highWickRange[0]) .. ftr(highWickRange[1]) do
                yield {Pixel = {Col = pixel.Col; Row = pixel.Row + idx}; Char = UnicodeMarkers.BoxV; Foreground = None; Background = None}

            // drawing body last prioritizes drawing body over wicks
            // Note that drawing full-width blocks right next to each other is pretty ugly, so trying to use heavy vertical
            // Might be worth spacing out candlestick though idk
            for idx in ftr(bodyRange[0]) .. ftr(bodyRange[1]) do
                match candle.Close - candle.Open with
                | x when x > 0 -> yield {Pixel = {Col = pixel.Col; Row = pixel.Row + idx}; Char = UnicodeMarkers.BoxVHeavy; Foreground = None; Background = None} // "Green" candle (bull)
                | x when x < 0 -> yield {Pixel = {Col = pixel.Col; Row = pixel.Row + idx}; Char = UnicodeMarkers.BoxVHeavyTripleDash; Foreground = None; Background = None} // "Red" candle (bear)
                | x when x = 0 -> yield {Pixel = {Col = pixel.Col; Row = pixel.Row + idx}; Char = UnicodeMarkers.BoxHV; Foreground = None; Background = None}
                | _ -> ()
        ]
        drawOps

    let DrawCandlesticks (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (candles: OHLC list): DrawOp list =
        // NOTE: CandlestickPlot COMBINES CANDLES so that it fits within the data region.
        // TODO: make this configurable in the future (but not now, too much effort)
        //       - Dense data: (more candles than width) option to switch to lineplot of avg or close or something like that
        //       - Sparse data: (less candles than width) option to switch to braille candles that expand to the width.

        let bucketedCandles =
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

        [ for idx, c in bucketedCandles do
            yield! DrawCandle (height - 1) ysc {Row = 0; Col = idx} c ]


    let DrawScatter (height: int) (width: int) (xsc: ScaleConfig) (ysc: ScaleConfig) (pts: (float * float) list): DrawOp list =
        // TODO refactor PointToPixel so that it doesn't take a dataregion? feels awkward
        let dr = { Height = height; Width = width; XScale = xsc; YScale = ysc }

        // Convert points to SubCells
        let subCells = 
            pts
            |> List.choose (fun (x, y) ->
                Geometry.PointToPixel dr Braille {X = x; Y = y} // TODO how to expose to user what kind of resolution?
            )

        Canvas.DrawSubCells subCells Braille
