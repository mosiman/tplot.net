namespace libtplot

open System;

[<RequireQualifiedAccess>]
module Drawing =
    // Returns a canvas of specified height and width with a box drawn along the borders.
    // let BoxOld (height: int) (width: int): Canvas =
    //     let boxCvs = Canvas.New height width
    //     Canvas.SetCell {Row = 0; Col = 0} UnicodeMarkers.BoxCornerTL boxCvs
    //     Canvas.SetCell {Row = 0; Col = width - 1} UnicodeMarkers.BoxCornerTR boxCvs
    //     Canvas.SetCell {Row = height - 1; Col = 0} UnicodeMarkers.BoxCornerBL boxCvs
    //     Canvas.SetCell {Row = height - 1; Col = width - 1} UnicodeMarkers.BoxCornerBR boxCvs

    //     // Draw the top/bottom edges
    //     for col in 1 .. (width - 2) do
    //         Canvas.SetCell {Row = 0; Col = col} UnicodeMarkers.BoxH boxCvs
    //         Canvas.SetCell {Row = height - 1; Col = col} UnicodeMarkers.BoxH boxCvs

    //     // Draw the left/right edges
    //     for row in 1 .. (height - 2) do
    //         Canvas.SetCell {Row = row; Col = 0} UnicodeMarkers.BoxV boxCvs
    //         Canvas.SetCell {Row = row; Col = width - 1} UnicodeMarkers.BoxV boxCvs
    //     boxCvs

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
            
