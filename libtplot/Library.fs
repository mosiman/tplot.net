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

type Resolution = 
    | Standard // (1 x 1) Full blocks: █
    | Quad // (2 x 2) Quad blocks: e.g. ▚ 
    | Sextant // (2 x 3) sextants: e.g. 🬗
    | Braille // (2 x 4) braille unicode: e.g. ⣝

type SubCell = {
    Col: int // terminal column (x)
    Row: int // terminal row (-y)
    SubX: int // Sub-position depending on the resolution: standard, dual, quad, etc
    SubY: int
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

module BlockChars =
    // Standard: just full block
    let standard = [| "█" |]
    
    // Quad blocks (2x2): indexed by binary pattern
    let quad = [|
        " "; "▘"; "▝"; "▀";  // 0000: none, 0001: TL, 0010: TR, 0011: TL+TR (top)
        "▖"; "▌"; "▞"; "▛";  // 0100: BL, 0101: TL+BL (left), 0110: TR+BL (diag), 0111: TL+TR+BL
        "▗"; "▚"; "▐"; "▜";  // 1000: BR, 1001: TL+BR (diag), 1010: TR+BR (right), 1011: TL+TR+BR
        "▄"; "▙"; "▟"; "█"   // 1100: BL+BR (bottom), 1101: TL+BL+BR, 1110: TR+BL+BR, 1111: all
    |]
    
    // Sextant blocks (2x3): indexed by binary pattern
    // Bit order (left-to-right, top-to-bottom):
    // 0 1
    // 2 3
    // 4 5
    let sextant = [|
        " "; "🬀"; "🬁"; "🬂"; "🬃"; "🬄"; "🬅"; "🬆"; 
        "🬇"; "🬈"; "🬉"; "🬊"; "🬋"; "🬌"; "🬍"; "🬎";
        "🬏"; "🬐"; "🬑"; "🬒"; "🬓"; "🬔"; "🬕"; "🬖";
        "🬗"; "🬘"; "🬙"; "🬚"; "🬛"; "🬜"; "🬝"; "🬞";
        "🬟"; "🬠"; "🬡"; "🬢"; "🬣"; "🬤"; "🬥"; "🬦";
        "🬧"; "🬨"; "🬩"; "🬪"; "🬫"; "🬬"; "🬭"; "🬮";
        "🬯"; "🬰"; "🬱"; "🬲"; "🬳"; "🬴"; "🬵"; "🬶";
        "🬷"; "🬸"; "🬹"; "🬺"; "🬻"; "🬼"; "🬽"; "🬾"; "🬿"
    |]
    
    // Braille (2x4): Braille Unicode pattern
    // Standard braille bit positions (ISO 11548-1):
    // 0 3
    // 1 4
    // 2 5
    // 6 7
    let braille (bits: int) =
        char (0x2800 + bits)

module Resolution = 
    let getBitIndex (res: Resolution) (subX: int) (subY: int) : int =
        match res with
        | Standard -> 0
        | Quad -> 
            // 2x2 grid: top-left, top-right, bottom-left, bottom-right
            subY * 2 + subX
        | Sextant -> 
            // 2x3 grid, reading order
            subY * 2 + subX
        | Braille -> 
            // Braille positions: column major order
            // Left column (x=0): bits 0,1,2,6
            // Right column (x=1): bits 3,4,5,7
            if subX = 0 then
                if subY < 3 then subY else 6
            else
                if subY < 3 then subY + 3 else 7

    let resolutionDimensions (res: Resolution) : int * int =
        match res with
        | Standard -> (1, 1)
        | Quad -> (2, 2)
        | Sextant -> (2, 3)
        | Braille -> (2, 4)

    let getCharacter (res: Resolution) (mask: int) : char =
        match res with
        | Standard -> BlockChars.standard[0][0]
        | Quad -> BlockChars.quad[mask][0]
        | Sextant -> 
            if mask < BlockChars.sextant.Length then 
                BlockChars.sextant[mask][0]
            else ' '
        | Braille -> BlockChars.braille mask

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

    let SetSubCells (cs: SubCell list) (res: Resolution) (cvs: Canvas) =
        // Group by terminal coordinates
        cs
        |> List.groupBy (fun sc -> (sc.Row, sc.Col))
        |> List.iter (fun ((row, col), cells) ->
            // Build bit mask from all cells at this position
            let mask = 
                cells
                |> List.fold (fun acc cell ->
                    let bitPos = Resolution.getBitIndex res cell.SubX cell.SubY
                    acc ||| (1 <<< bitPos)
                ) 0
            
            // Get the character and set it
            let c = Resolution.getCharacter res mask
            SetCell row col c cvs
        )
        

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

        match stepAlongX, backwardsX, backwardsY with
        | true, true, _ ->
            let pts = plotLineLow x1 y1 x0 y0
            pts.ToArray() |> Array.rev |> List.ofArray
        | true, false, _ ->
            let pts = plotLineLow x0 y0 x1 y1
            pts.ToArray() |> List.ofArray
        | false, _, true ->
            let pts = plotLineHigh x1 y1 x0 y0
            pts.ToArray() |> Array.rev |> List.ofArray
        | false, _, false ->
            let pts = plotLineHigh x0 y0 x1 y1
            pts.ToArray() |> List.ofArray
        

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

    let ScalePointToPlot (region: PlotRegion) (res: Resolution) (x: float) (y: float): SubCell option = 
        if x > region.XAxis.Max || x < region.XAxis.Min || y > region.YAxis.Max || y < region.YAxis.Min then
            None
        else
            let (subWidth, subHeight) = Resolution.resolutionDimensions res
            
            // Shift to origin
            let shiftedX = x - region.XAxis.Min
            let shiftedY = y - region.YAxis.Min

            // Total sub-pixels available
            let totalSubX = subWidth * region.Width
            let totalSubY = subHeight * region.Height

            // Scale to sub-pixel coordinates [0, total-1]
            let scaledSubX = float(totalSubX - 1) * (shiftedX / (region.XAxis.Max - region.XAxis.Min))
            let scaledSubY = float(totalSubY - 1) * (shiftedY / (region.YAxis.Max - region.YAxis.Min))

            // Convert to integer sub-pixel coords and clamp to valid range
            let subX = min (totalSubX - 1) (max 0 (int(Math.Round scaledSubX)))
            let subY = min (totalSubY - 1) (max 0 (int(Math.Round scaledSubY)))

            // Flip Y (terminal coords have Y increasing downward)
            let flippedSubY = totalSubY - 1 - subY

            // Extract terminal cell and sub-cell position
            let cellCol = subX / subWidth
            let cellRow = flippedSubY / subHeight
            let cellSubX = subX % subWidth
            let cellSubY = flippedSubY % subHeight

            Some { Col = cellCol; Row = cellRow; SubX = cellSubX; SubY = cellSubY }
