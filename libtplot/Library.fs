namespace libtplot

open System;

type AxisConfig = {
    Min: float // used to scale the input data to the axis.
    Max: float
}

type PlotRegion = {
    Width: int // terminal columns
    Height: int // terminal rows
    XAxis: AxisConfig
    YAxis: AxisConfig
}

type PlotBounds = {
    MinX: float
    MaxX: float
    MinY: float
    MaxY: float
    Width: int   // terminal columns
    Height: int  // terminal rows
}

type SparkLine = {
    Values: float[]
    Width: int
}

// Maybe replace this with a struct down the line -- allows for fallback depending on terminal capabilities?
module UnicodeMarkers =
    let FBlock = '█'
    let HBlockTop = '▀'
    let HBlockBot = '▄'
    let HBlockLeft = '▌'
    let HBlockRight = '▐'
    
    let QBlockBL = '▖'
    let QBlockBR = '▗'
    let QBlockTL = '▘'
    let QBlockTR = '▝'

    // └ ┘ ├ ┤ ┬ ┴ ┼
    let BoxH = '─'
    let BoxV = '│'
    let BoxCornerTL = '┌'
    let BoxCornerTR = '┐'
    let BoxCornerBL = '└'
    let BoxCornerBR = '┘'

    let BoxVHR = '├'
    let BoxVHL = '┤'
    let BoxHVB = '┬'
    let BoxHVT = '┴'
    let BoxHV = '┼'

// Canvas represents a terminal (height and width are in terminal cells)
type Canvas = char[,]
module Canvas =
    let New (height: int) (width: int): Canvas =
        Array2D.create height width ' '

    // Not the most functional -- rethink this later?
    let SetCell (row: int) (col: int) (c: char) (cvs: Canvas) =
        cvs[row,col] <- c

    let Blit (source: Canvas) (destRow: int) (destCol: int) (dest: Canvas) =
        // Copy source onto dest at position destRow, destCol
        let sourceHeight = Array2D.length1 source
        let sourceWidth = Array2D.length2 source
        let destHeight = Array2D.length1 dest
        let destWidth = Array2D.length2 dest
        
        // Calculate how much space is available in dest
        let availableHeight = destHeight - destRow
        let availableWidth = destWidth - destCol
        
        // Take the minimum of source size and available space
        let blittedHeight = min sourceHeight availableHeight
        let blittedWidth = min sourceWidth availableWidth
        
        Array2D.blit source 0 0 dest destRow destCol blittedHeight blittedWidth

    let Render (cvs: Canvas) =
        Console.WriteLine " 01234567890123456789"
        for row in 0 .. Array2D.length1 cvs - 1 do
            Console.Write $"{row % 10}"
            for col in 0 .. Array2D.length2 cvs - 1 do
                Console.Write $"{cvs[row,col]}"
            Console.Write "\n"
        Console.WriteLine " 01234567890123456789"
        ()
        

module Geometry =
    let Bresenham (x0: int) (y0: int) (x1: int) (y1: int): (int * int) list =
        // Pretty much a copy+paste from wikipedia, mutations and all
        let plotLineLow x0 y0 x1 y1 =
            let result = ResizeArray<int*int>()
            let dx = x1 - x0
            let dy = abs (y1 - y0)
            let yi = sign (y1 - y0)
            let mutable D = 2 * dy - dx
            let mutable y = y0

            for xi in [x0 .. x1] do
                result.Add(xi, y)
                if D > 0 then
                    y <- y + yi
                    D <- D + 2 * (dy - dx)
                else
                    D <- D + 2 * dy
            result

        let plotLineHigh x0 y0 x1 y1 =
            let result = ResizeArray<int*int>()
            let dx = abs (x1 - x0)
            let dy = y1 - y0
            let xi = sign (x1 - x0)
            let mutable D = 2 * dx - dy
            let mutable x = x0

            for yi in [y0 .. y1] do
                result.Add(x, yi)
                if D > 0 then
                    x <- x + xi
                    D <- D + 2 * (dx - dy)
                else
                    D <- D + 2 * dx
            result
            
        let distX = abs (x1 - x0)
        let distY = abs (y1 - y0)
        let backwardsX = x0 > x1
        let backwardsY = y0 > y1

        let stepAlongX = distY < distX

        let result = 
            match stepAlongX, backwardsX, backwardsY with
            | true, true, _ -> plotLineLow x1 y1 x0 y0
            | true, false, _ -> plotLineLow x0 y0 x1 y1
            | false, _, true -> plotLineHigh x1 y1 x0 y0
            | false, _, false -> plotLineHigh x0 y0 x1 y1

        result.ToArray() |> List.ofArray
        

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
        
module Chart =
    // Note: x,y are in cartesian, they will be translated to terminal domain.
    // Returns None if the input coordinates fall outside the plot region
    let ScalePointToPlot (region: PlotRegion) (x: float) (y: float): (int * int) option = 
        if x > region.XAxis.Max || x < region.XAxis.Min || y > region.YAxis.Max || y < region.YAxis.Min then
            None
        else
            // Convert these into terminal coordinates
            // Note that the Y value should be "flipped"

            let shiftedX = x - region.XAxis.Min
            let shiftedY = y - region.YAxis.Min

            // scaledX should be between [0, region.Width - 1]
            // scaledY should be between [0, region.Height - 1]
            let scaledX = float(region.Width - 1) * (shiftedX / (region.XAxis.Max - region.XAxis.Min))
            let scaledY = float(region.Height - 1) * (shiftedY / (region.YAxis.Max - region.YAxis.Min))

            let scaledXPos = int(Math.Round scaledX)
            let scaledYPos = (region.Height - 1) - int(Math.Round scaledY)

            Some (scaledXPos, scaledYPos)
    





