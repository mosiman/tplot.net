namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Drawing =
    // Returns a canvas of specified height and width with a box drawn along the borders.
    let Box (height: int) (width: int): Canvas =
        let boxCvs = Canvas.New height width
        Canvas.SetCell 0 0 UnicodeMarkers.BoxCornerTL boxCvs
        Canvas.SetCell 0 (width - 1) UnicodeMarkers.BoxCornerTR boxCvs
        Canvas.SetCell (height - 1) 0 UnicodeMarkers.BoxCornerBL boxCvs
        Canvas.SetCell (height - 1) (width - 1) UnicodeMarkers.BoxCornerBR boxCvs

        // Draw the top/bottom edges
        for col in 1 .. (width - 2) do
            Canvas.SetCell 0 col UnicodeMarkers.BoxH boxCvs
            Canvas.SetCell (height - 1) col UnicodeMarkers.BoxH boxCvs

        // Draw the left/right edges
        for row in 1 .. (height - 2) do
            Canvas.SetCell row 0 UnicodeMarkers.BoxV boxCvs
            Canvas.SetCell row (width - 1) UnicodeMarkers.BoxV boxCvs
        boxCvs

    // Returns a canvas of specified height and width, with a line drawn inside the canvas
    // with the coordinates as specified (with "Canvas" coordinate system: y increases downwards, starting 0,0).
    // Will probably complain if you try to draw outside the canvas.
    let Line (height: int) (width: int) (x0: int) (y0: int) (x1: int) (y1: int) (c: char): Canvas =
        let lineCvs = Canvas.New height width
        let points = Geometry.Bresenham x0 y0 x1 y1
        points
        |> List.iter (fun (x,y) ->
            Canvas.SetCell y x c lineCvs
        )
        lineCvs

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
        for xi in 0 .. buckets.Length - 1 do
            let charsIdx = int(Math.Round(scaledBucketReps[xi]))
            Canvas.SetCell 0 xi chars[charsIdx] cvs
        cvs
