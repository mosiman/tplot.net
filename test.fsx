

// GOAL: Canvas with basic rendering

open System;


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

type Canvas = char[,]

type PlotBounds = {
    MinX: float
    MaxX: float
    MinY: float
    MaxY: float
    Width: int   // terminal columns
    Height: int  // terminal rows
}

// Plot the data

// Canvas Length1 is height, Length2 is width
let createCanvas (height: int) (width: int): Canvas =
    Array2D.create height width ' '

let setCell (row: int) (col: int) (c: char) (cvs: Canvas) =
    cvs[row,col] <- c

let drawBox (x: int) (y: int) (height: int) (width: int) (cvs: Canvas) =
    let boxCvs = createCanvas height width
    // Draw the box on boxCvx, then blit it on to the main canvas
    // Draw the corners first
    setCell 0 0 UnicodeMarkers.BoxCornerTL boxCvs
    setCell 0 (width - 1) UnicodeMarkers.BoxCornerTR boxCvs
    setCell (height - 1) 0 UnicodeMarkers.BoxCornerBL boxCvs
    setCell (height - 1) (width - 1) UnicodeMarkers.BoxCornerBR boxCvs

    // Draw the top/bottom edges
    for col in 1 .. (width - 2) do
        setCell 0 col UnicodeMarkers.BoxH boxCvs
        setCell (height - 1) col UnicodeMarkers.BoxH boxCvs

    // Draw the left/right edges
    for row in 1 .. (height - 2) do
        setCell row 0 UnicodeMarkers.BoxV boxCvs
        setCell row (width - 1) UnicodeMarkers.BoxV boxCvs

    Array2D.blit boxCvs 0 0 cvs x y height width


let uglyBresenham (x0: int) (y0: int) (x1: int) (y1: int): (int*int) list =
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

let drawLine (x0: int) (y0: int) (x1: int) (y1: int) (char: Char) (cvs: Canvas) =
    let points = uglyBresenham x0 y0 x1 y1
    for x,y in points do
        setCell y x char cvs

let cvs = createCanvas 10 10
drawBox 0 0 10 10 cvs
drawBox 2 2 3 3 cvs

drawLine 6 3 0 1 '█' cvs

let plotCanvas(c: Canvas) = 
    Console.WriteLine " 01234567890123456789"
    for row in 0 .. Array2D.length1 c - 1 do
        Console.Write $"{row % 10}"
        for col in 0 .. Array2D.length2 c - 1 do
            Console.Write $"{c[row,col]}"
        Console.Write "\n"
    Console.WriteLine " 01234567890123456789"
    ()


// Always 1 block high for now
type SparkLine = {
    Values: float[]
    Width: int
}

// Renders a sparkline onto a canvas of height 1 and width sl.Width
// Note that if the width is longer than the number of values, then
// the sparkline is only generated with sl.Values.Length columns,
// and it is left-justified. The canvas width remains as sl.Width
let RenderSparkLine (sl: SparkLine): Canvas =
    let cvs = createCanvas 1 sl.Width
    let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]

    // First, bucket values into sl.Width buckets
    // If sl.Width > sl.Values.Length then there are only sl.Values.Length buckets
    let buckets = List.splitInto sl.Width (List.ofArray sl.Values)

    // For now, assume we can use the average of each to represent each bucket
    let bucketRepresentatives = List.map (fun vals -> List.average vals) buckets

    let bucketMax = List.max bucketRepresentatives
    let bucketMin = List.min bucketRepresentatives

    // Scale each value between max and min, such that the smallest value gets 0 and the largest value gets 7 (corresponding to indexes in chars)
    let scaledBucketReps = List.map (fun v -> 7.  * ((v - bucketMin) / (bucketMax - bucketMin))) bucketRepresentatives

    // plot each char, rounding the scaledBucketReps such that they map to an index of chars
    for xi in 0 .. buckets.Length - 1 do
        let charsIdx = int(Math.Round(scaledBucketReps[xi]))
        setCell 0 xi chars[charsIdx] cvs
    cvs

let blitCanvas (source: Canvas) (destRow: int) (destCol: int) (dest: Canvas) =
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

let bresenhamDemo() =
    let octantTestCases = [
        [0; 0; 5; 3], "Octant 1";
        [0; 0; 3; 5], "Octant 2";
        [0; 0; -3; 5], "Octant 3";
        [0; 0; -5; 3], "Octant 4";
        [0; 0; -5; -3], "Octant 5";
        [0; 0; -3; -5], "Octant 6";
        [0; 0; 3; -5], "Octant 7";
        [0; 0; 5; -3], "Octant 8";
    ]

    for coords,testname in octantTestCases do
        // Translate everything over (10,10) so that it is in the middle of the box

        let x0 = coords[0] + 10
        let y0 = coords[1] + 10
        let x1 = coords[2] + 10
        let y1 = coords[3] + 10

        Console.WriteLine $"Test (ugly bresenham): {testname}. ({x0},{y0}) to ({x1},{y1})"
        let cvs3 = createCanvas 20 20
        drawBox 0 0 20 20 cvs3
        let bp = uglyBresenham x0 y0 x1 y1
        bp
        |> List.iter (fun (x,y) ->
            setCell x y '█' cvs3
        )
        plotCanvas cvs3

        Console.WriteLine "================================"


let sparklineDemo() =
    Console.WriteLine "----- SPARKLINE AND BLITTING DEMO -----"
    let sl: SparkLine = {
        Values = [| 10.0; 15.0; 12.0; 20.0; 8.0; 10.0; 15.0; 12.0 |]
        Width = 10
    }
    let sparkLineCvs = RenderSparkLine sl

    let cvs = createCanvas 20 40
    drawBox 0 0 20 40 cvs
    blitCanvas sparkLineCvs 1 1 cvs
    plotCanvas cvs

sparklineDemo()
