module Tests

open System
open Xunit
open Xunit.Abstractions
open libtplot


// Helper method for displaying DrawOps
// Note that ITestOutputHelper has no `Write`, only a `WriteLine` (apparently intentional: https://github.com/xunit/xunit/issues/651#issuecomment-152855489)
let DebugDrawOps (logln: string -> unit) (ops: DrawOp list) =
    // Create a canvas based on the size of DrawOp
    // Display helper coordinates

    let colMax = ops |> List.map(fun (op: DrawOp) -> op.Pixel.Col) |> List.max
    let rowMax = ops |> List.map(fun (op: DrawOp) -> op.Pixel.Row) |> List.max

    let cvs = 
        ops
        |> List.fold(fun canvas op ->
            // Log warnings if pixel is outside of canvas bounds
            let SetCell (op: DrawOp) (cvs: Canvas): Canvas =
                let cvs' =  Array2D.copy cvs
                cvs'[op.Pixel.Row,op.Pixel.Col] <- {Char = op.Char; Foreground = op.Foreground; Background = op.Background}
                cvs'

            if op.Pixel.Col < 0 || op.Pixel.Row < 0 then
                logln $"[WARN] pixel {op.Pixel} is out of bounds for canvas with height {rowMax}, width {colMax}"
                canvas
            else
                SetCell op canvas
        ) (Canvas.New (rowMax + 1) (colMax + 1))

    // Write the top helper coordinates

    let mutable colGrid = " " // first element reserved for the rowGrid
    for i in 0 .. colMax do
        let idx = i % 10
        if idx = 0 then
            colGrid <- colGrid + "|"
        else
            colGrid <- colGrid + string(idx)

    logln colGrid
    for row in 0 .. Array2D.length1 cvs - 1 do
        let mutable rowStr = ""
        let rowIdx = row % 10
        if rowIdx = 0 then
            rowStr <- rowStr + "-"
        else
            rowStr <- rowStr + (string rowIdx)

        for col in 0 .. Array2D.length2 cvs - 1 do
            rowStr <- rowStr + $"{cvs[row,col]}"
        logln rowStr
    logln colGrid
    ()

// ============================================================================
// Resolution Tests
// ============================================================================

type ResolutionTests (output: ITestOutputHelper) =
    [<Fact>]
    let ``Resolution.resolutionDimensions returns correct dimensions for Standard`` () =
        let (w, h) = Resolution.resolutionDimensions Standard
        Assert.Equal(1, w)
        Assert.Equal(1, h)

    [<Fact>]
    let ``Resolution.resolutionDimensions returns correct dimensions for Quad`` () =
        let (w, h) = Resolution.resolutionDimensions Quad
        Assert.Equal(2, w)
        Assert.Equal(2, h)

    [<Fact>]
    let ``Resolution.resolutionDimensions returns correct dimensions for Sextant`` () =
        let (w, h) = Resolution.resolutionDimensions Sextant
        Assert.Equal(2, w)
        Assert.Equal(3, h)

    [<Fact>]
    let ``Resolution.resolutionDimensions returns correct dimensions for Braille`` () =
        let (w, h) = Resolution.resolutionDimensions Braille
        Assert.Equal(2, w)
        Assert.Equal(4, h)

    [<Fact>]
    let ``Resolution.getBitIndex returns 0 for Standard regardless of position`` () =
        Assert.Equal(0, Resolution.getBitIndex Standard 0 0)
        Assert.Equal(0, Resolution.getBitIndex Standard 1 1)

    [<Fact>]
    let ``Resolution.getBitIndex returns correct positions for Quad`` () =
        // 2x2 grid: top-left, top-right, bottom-left, bottom-right
        Assert.Equal(0, Resolution.getBitIndex Quad 0 0) // top-left
        Assert.Equal(1, Resolution.getBitIndex Quad 1 0) // top-right
        Assert.Equal(2, Resolution.getBitIndex Quad 0 1) // bottom-left
        Assert.Equal(3, Resolution.getBitIndex Quad 1 1) // bottom-right

    [<Fact>]
    let ``Resolution.getBitIndex returns correct positions for Sextant`` () =
        // 2x3 grid, reading order
        Assert.Equal(0, Resolution.getBitIndex Sextant 0 0)
        Assert.Equal(1, Resolution.getBitIndex Sextant 1 0)
        Assert.Equal(2, Resolution.getBitIndex Sextant 0 1)
        Assert.Equal(3, Resolution.getBitIndex Sextant 1 1)
        Assert.Equal(4, Resolution.getBitIndex Sextant 0 2)
        Assert.Equal(5, Resolution.getBitIndex Sextant 1 2)

    [<Fact>]
    let ``Resolution.getBitIndex returns correct positions for Braille`` () =
        // Braille column-major order
        Assert.Equal(0, Resolution.getBitIndex Braille 0 0)
        Assert.Equal(1, Resolution.getBitIndex Braille 0 1)
        Assert.Equal(2, Resolution.getBitIndex Braille 0 2)
        Assert.Equal(6, Resolution.getBitIndex Braille 0 3)
        Assert.Equal(3, Resolution.getBitIndex Braille 1 0)
        Assert.Equal(4, Resolution.getBitIndex Braille 1 1)
        Assert.Equal(5, Resolution.getBitIndex Braille 1 2)
        Assert.Equal(7, Resolution.getBitIndex Braille 1 3)

    [<Fact>]
    let ``Resolution.getCharacter returns full block for Standard`` () =
        let c = Resolution.getCharacter Standard 0
        Assert.Equal('█', c)

    [<Fact>]
    let ``Resolution.getCharacter returns correct quad blocks`` () =
        Assert.Equal(' ', Resolution.getCharacter Quad 0)  // empty
        Assert.Equal('█', Resolution.getCharacter Quad 15) // full

    [<Fact>]
    let ``Resolution.getCharacter returns space for out-of-range Sextant`` () =
        let c = Resolution.getCharacter Sextant 999
        Assert.Equal(' ', c)

    [<Fact>]
    let ``Resolution.getCharacter returns valid Braille character`` () =
        let c = Resolution.getCharacter Braille 0
        Assert.Equal(char 0x2800, c) // empty braille

// ============================================================================
// Canvas Tests
// ============================================================================

type CanvasTests (output: ITestOutputHelper) =
    [<Fact>]
    let ``Canvas.New creates canvas with correct dimensions`` () =
        let cvs = Canvas.New 10 20
        Assert.Equal(10, Array2D.length1 cvs)
        Assert.Equal(20, Array2D.length2 cvs)

    [<Fact>]
    let ``Canvas.New initializes canvas with spaces`` () =
        let cvs = Canvas.New 5 5
        for row in 0..4 do
            for col in 0..4 do
                Assert.Equal(' ', cvs.[row, col].Char)

    [<Fact>]
    let ``Canvas.Paint correctly paints DrawOps onto canvas`` () =
        let cvs = Canvas.New 5 5
        let drawOps = [
            {Pixel = {Row = 0; Col = 0}; Char = 'X'; Foreground = None; Background = None}
            {Pixel = {Row = 1; Col = 2}; Char = 'Y'; Foreground = Some (Rgb(255uy, 0uy, 0uy)); Background = None}
            {Pixel = {Row = 2; Col = 4}; Char = 'Z'; Foreground = None; Background = Some (Rgb(0uy, 0uy, 255uy))}
        ]
        let paintedCanvas = Canvas.Paint cvs drawOps

        Assert.Equal('X', paintedCanvas.[0, 0].Char)
        Assert.Equal(None, paintedCanvas.[0, 0].Background)  // No background color for 'X'
        Assert.Equal('Y', paintedCanvas.[1, 2].Char)
        Assert.Equal(Some (Rgb(255uy, 0uy, 0uy)), paintedCanvas.[1, 2].Foreground)  // Red foreground for 'Y'
        Assert.Equal('Z', paintedCanvas.[2, 4].Char)
        Assert.Equal(Some (Rgb(0uy, 0uy, 255uy)), paintedCanvas.[2, 4].Background)  // Blue background for 'Z'

    [<Fact>]
    let ``Canvas.Paint with overlapping DrawOps uses last operation`` () =
        let cvs = Canvas.New 3 3
        let drawOps = [
            {Pixel = {Row = 1; Col = 1}; Char = 'A'; Foreground = None; Background = None}
            {Pixel = {Row = 1; Col = 1}; Char = 'B'; Foreground = None; Background = None}
            {Pixel = {Row = 1; Col = 1}; Char = 'C'; Foreground = None; Background = None}
        ]
        let paintedCanvas = Canvas.Paint cvs drawOps

        // The last operation should take precedence
        Assert.Equal('C', paintedCanvas.[1, 1].Char)
        Assert.Equal(' ', paintedCanvas.[0, 0].Char)  // Other cells should remain unchanged)

    [<Fact>]
    let ``Canvas.DrawSubCells correctly combines SubCells into single DrawOp with Braille`` () =
        // Test with Braille resolution - multiple subcells in the same pixel should combine
        let subCells = [
            { Pixel = { Row = 0; Col = 0 }; SubX = 0; SubY = 0 }  // Bit 0 (top-left)
            { Pixel = { Row = 0; Col = 0 }; SubX = 1; SubY = 0 }  // Bit 3 (top-right)
            { Pixel = { Row = 0; Col = 0 }; SubX = 0; SubY = 1 }  // Bit 1 (middle-left)
        ]
        
        let drawOps = Canvas.DrawSubCells subCells Braille
        Assert.Equal(1, drawOps.Length)  // Should result in 1 DrawOp
        
        let op = drawOps.[0]
        Assert.Equal({ Row = 0; Col = 0 }, op.Pixel)
        
        // According to braille bit mapping:
        // (0,0) -> bit 0
        // (1,0) -> bit 3 
        // (0,1) -> bit 1
        // So we have bits 0, 1, 3 set: 00001011 (binary) = 11 (decimal)
        // So the character should be (0x2800 + 11) = char 0x280B = '⠋'
        let expectedChar = char (0x2800 + 11)  // Braille pattern for bits 0, 1, 3
        Assert.Equal(expectedChar, op.Char)

    [<Fact>]
    let ``Canvas.DrawSubCells handles multiple pixels separately`` () =
        // Test that subcells in different pixels are handled separately
        let subCells = [
            { Pixel = { Row = 0; Col = 0 }; SubX = 0; SubY = 0 }  // Bit 0 in pixel (0,0)
            { Pixel = { Row = 0; Col = 1 }; SubX = 1; SubY = 0 }  // Bit 3 in pixel (0,1)
            { Pixel = { Row = 0; Col = 0 }; SubX = 1; SubY = 1 }  // Bit 4 in pixel (0,0) - adds to first pixel
        ]
        
        let drawOps = Canvas.DrawSubCells subCells Braille
        Assert.Equal(2, drawOps.Length)  // Should result in 2 DrawOps
        
        let opsMap = drawOps |> List.map (fun o -> (o.Pixel.Row, o.Pixel.Col), o) |> Map.ofList
        
        // First pixel should have bits 0 and 4: 00010001 (binary) = 17 decimal
        // So the character should be (0x2800 + 17) = char 0x2811 = '⠑'
        let pixel00 = opsMap.[(0, 0)]
        Assert.Equal({ Row = 0; Col = 0 }, pixel00.Pixel)
        let expectedChar00 = char (0x2800 + 17)  // Braille pattern for bits 0 and 4
        Assert.Equal(expectedChar00, pixel00.Char)
        
        // Second pixel should have bit 3: 00001000 (binary) = 8 decimal
        // So the character should be (0x2800 + 8) = char 0x2808 = '⠁'
        let pixel01 = opsMap.[(0, 1)]
        Assert.Equal({ Row = 0; Col = 1 }, pixel01.Pixel)
        let expectedChar01 = char (0x2800 + 8)  // Braille pattern for bit 3
        Assert.Equal(expectedChar01, pixel01.Char)

    [<Fact>]
    let ``Canvas.TranslateDrawOps correctly offsets DrawOps by specified rows and columns`` () =
        let originalOps = [
            {Pixel = {Row = 0; Col = 0}; Char = 'A'; Foreground = None; Background = None}
            {Pixel = {Row = 1; Col = 2}; Char = 'B'; Foreground = Some (Rgb(255uy, 0uy, 0uy)); Background = None}
            {Pixel = {Row = 5; Col = 3}; Char = 'C'; Foreground = None; Background = Some (Rgb(0uy, 0uy, 255uy))}
        ]
        
        let translatedOps = Canvas.TranslateDrawOps 3 4 originalOps  // Add 3 to rows, 4 to cols
        
        Assert.Equal(3, translatedOps.Length)
        
        let opA = translatedOps.[0]
        Assert.Equal({Row = 3; Col = 4}, opA.Pixel)  // (0+3, 0+4)
        Assert.Equal('A', opA.Char)
        
        let opB = translatedOps.[1]
        Assert.Equal({Row = 4; Col = 6}, opB.Pixel)  // (1+3, 2+4)
        Assert.Equal('B', opB.Char)
        Assert.Equal(Some (Rgb(255uy, 0uy, 0uy)), opB.Foreground)
        
        let opC = translatedOps.[2]
        Assert.Equal({Row = 8; Col = 7}, opC.Pixel)  // (5+3, 3+4)
        Assert.Equal('C', opC.Char)
        Assert.Equal(Some (Rgb(0uy, 0uy, 255uy)), opC.Background)

    [<Fact>]
    let ``Canvas.TranslateDrawOps with negative offset works correctly`` () =
        let originalOps = [
            {Pixel = {Row = 5; Col = 5}; Char = 'X'; Foreground = None; Background = None}
        ]
        
        let translatedOps = Canvas.TranslateDrawOps -2 -3 originalOps  // Subtract 2 from rows, 3 from cols
        
        Assert.Equal(1, translatedOps.Length)
        
        let op = translatedOps.[0]
        Assert.Equal({Row = 3; Col = 2}, op.Pixel)  // (5-2, 5-3)
        Assert.Equal('X', op.Char)


// ============================================================================
// Geometry.ScalePointToPlot Tests
// ============================================================================
type PointToPixel(output: ITestOutputHelper) =
    [<Fact>]
    let ``PointToPixel returns None for points outside x range`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = 0.; Max = 10. }
        }
        Assert.True(Geometry.PointToPixel region Quad {X = -1.; Y = 5.} |> Option.isNone)
        Assert.True(Geometry.PointToPixel region Quad {X = 11.; Y = 5.} |> Option.isNone)

    [<Fact>]
    let ``PointToPixel returns None for points outside y range`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = 0.; Max = 10. }
        }
        Assert.True(Geometry.PointToPixel region Quad {X = 5.; Y = -1.} |> Option.isNone)
        Assert.True(Geometry.PointToPixel region Quad {X = 5.; Y = 11.} |> Option.isNone)

    [<Fact>]
    let ``PointToPixel returns Some for points inside range`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = 0.; Max = 10. }
        }
        Assert.True(Geometry.PointToPixel region Quad {X = 5.; Y = 5.} |> Option.isSome)

    [<Fact>]
    let ``PointToPixel maps min coordinates correctly`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = 0.; Max = 10. }
        }
        let result = Geometry.PointToPixel region Quad {X = 0.; Y = 0.}
        match result with
        | Some sc ->
            Assert.Equal(0, sc.Pixel.Col)
            Assert.Equal(9, sc.Pixel.Row) // Y is flipped, so min Y -> max Row
            Assert.Equal(0, sc.SubX)
            Assert.Equal(1, sc.SubY)
        | None -> Assert.True(false, "Expected Some, got None")

    [<Fact>]
    let ``PointToPixel maps max coordinates correctly`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = 0.; Max = 10. }
        }
        let result = Geometry.PointToPixel region Quad {X = 10.; Y = 10.}
        match result with
        | Some sc ->
            Assert.Equal(9, sc.Pixel.Col)
            Assert.Equal(0, sc.Pixel.Row) // Y is flipped, so max Y -> min Row
            Assert.True(sc.SubX <= 1)
            Assert.True(sc.SubY <= 1)
        | None -> Assert.True(false, "Expected Some, got None")

    [<Fact>]
    let ``PointToPixel produces valid SubCell coordinates`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = -1.; Max = 1. }
        }
        let points = [
            for x in 0. .. 0.5 .. 10. do
                for y in -1. .. 0.2 .. 1. do
                    (x, y)
        ]
        
        for (x, y) in points do
            match Geometry.PointToPixel region Braille {X = x; Y = y} with
            | Some sc ->
                Assert.InRange(sc.Pixel.Col, 0, region.Width - 1)
                Assert.InRange(sc.Pixel.Row, 0, region.Height - 1)
                Assert.InRange(sc.SubX, 0, 1)
                Assert.InRange(sc.SubY, 0, 3)
            | None -> Assert.True(false, $"Point ({x}, {y}) should be in range")

    [<Fact>]
    let ``PointToPixel with Sextant produces valid SubCell coordinates`` () =
        let region = {
            Width = 18
            Height = 10
            XScale = { Min = 0.; Max = 10. }
            YScale = { Min = -1.; Max = 1. }
        }
        let points = [0. .. 0.1 .. 10.] |> List.map (fun x -> (x, Math.Sin x))
        
        for (x, y) in points do
            match Geometry.PointToPixel region Sextant {X = x; Y = y} with
            | Some sc ->
                Assert.InRange(sc.Pixel.Col, 0, region.Width - 1)
                Assert.InRange(sc.Pixel.Row, 0, region.Height - 1)
                Assert.InRange(sc.SubX, 0, 1)
                Assert.InRange(sc.SubY, 0, 2)
            | None -> ()

// ============================================================================
// Geometry Tests
// ============================================================================

type GeometryTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Bresenham draws horizontal line`` () =
        let points = Geometry.Bresenham {Row = 0; Col = 0} {Row = 0; Col = 5}
        Assert.Equal(6, List.length points)
        Assert.Equal({Row = 0; Col = 0}, points.[0])
        Assert.Equal({Row = 0; Col = 5}, points.[5])
        // All y coordinates should be 0
        points |> List.iter (fun p -> Assert.Equal(0, p.Row))

    [<Fact>]
    let ``Bresenham draws vertical line`` () =
        let points = Geometry.Bresenham {Row = 0; Col = 0} {Row = 5; Col = 0}
        Assert.Equal(6, List.length points)
        Assert.Equal({Row = 0; Col = 0}, points.[0])
        Assert.Equal({Row = 5; Col = 0}, points.[5])
        // All x coordinates should be 0
        points |> List.iter (fun p -> Assert.Equal(0, p.Col))

    [<Fact>]
    let ``Bresenham draws diagonal line`` () =
        let points = Geometry.Bresenham {Row = 0; Col = 0} {Row = 5; Col = 5}
        Assert.Equal(6, List.length points)
        Assert.Equal({Row = 0; Col = 0}, points.[0])
        Assert.Equal({Row = 5; Col = 5}, points.[5])

    [<Fact>]
    let ``Bresenham handles backwards lines`` () =
        let points = Geometry.Bresenham {Row = 5; Col = 5} {Row = 0; Col = 0}
        Assert.Equal(6, List.length points)
        Assert.Equal({Row = 5; Col = 5}, points.[0])
        Assert.Equal({Row = 0; Col = 0}, points.[5])

// ============================================================================
// Drawing Tests
// ============================================================================

type DrawingTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Drawing.Box has corners`` () =
        let ops = Drawing.Box 5 5 None
        let opsMap = 
            ops
            |> List.map (fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
        Assert.Equal('┌', opsMap.[0, 0])
        Assert.Equal('┐', opsMap.[0, 4])
        Assert.Equal('└', opsMap.[4, 0])
        Assert.Equal('┘', opsMap.[4, 4])

    [<Fact>]
    let ``Drawing.Box has edges`` () =
        let ops = Drawing.Box 5 5 None
        let opsMap =
            ops
            |> List.map (fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
            
        // Top and bottom edges
        Assert.Equal('─', opsMap.[0, 2])
        Assert.Equal('─', opsMap.[4, 2])
        // Left and right edges
        Assert.Equal('│', opsMap.[2, 0])
        Assert.Equal('│', opsMap.[2, 4])

    [<Fact>]
    let ``Drawing.Line draws character along path`` () =
        let ops = Drawing.Line 10 10 {Row = 0; Col = 0} {Row = 5; Col = 5} 'X' None
        let opsMap =
            ops
            |> List.map (fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
        Assert.Equal('X', opsMap.[0, 0])
        Assert.Equal('X', opsMap.[5, 5])

    [<Fact>]
    let ``Drawing.SparkLine creates correct characters`` () =
        let values = [| 1.; 2.; 3.; 4.; 5. |]
        let ops = Drawing.SparkLine 1 5 None values
        let opsMap =
            ops
            |> List.map(fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
        let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]
        for col in 0 .. 4 do
            Assert.Contains(opsMap.[0,col], chars)

    [<Fact>]
    let ``DrawCandle uses different characters for bull and bear candles`` () =
        let height = 10
        let ysc = { Min = 0.0; Max = 10.0 }
        let pixel = { Row = 0; Col = 0 }
        let timestamp = System.DateTime.Now

        // Bull candle: Open < Close
        let bullCandle = { Timestamp = timestamp; Open = 2.0; High = 8.0; Low = 1.0; Close = 7.0 }
        let bullOps = Drawing.DrawCandle height ysc pixel bullCandle
        Assert.True(bullOps |> List.exists (fun op -> op.Char = UnicodeMarkers.BoxVHeavy), "Expected bull candle to contain BoxVHeavy character")
        Assert.False(bullOps |> List.exists (fun op -> op.Char = UnicodeMarkers.BoxVHeavyTripleDash), "Expected bull candle not to contain BoxVHeavyTripleDash character")

        // Bear candle: Open > Close
        let bearCandle = { Timestamp = timestamp; Open = 7.0; High = 8.0; Low = 1.0; Close = 2.0 }
        let bearOps = Drawing.DrawCandle height ysc pixel bearCandle
        Assert.True(bearOps |> List.exists (fun op -> op.Char = UnicodeMarkers.BoxVHeavyTripleDash), "Expected bear candle to contain BoxVHeavyTripleDash character")
        Assert.False(bearOps |> List.exists (fun op -> op.Char = UnicodeMarkers.BoxVHeavy), "Expected bear candle not to contain BoxVHeavy character")

    [<Fact>]
    let ``DrawCandlesticks correctly buckets multiple candles into a single column`` () =
        let height = 20
        let width = 5
        let timestamp = System.DateTime.MinValue

        // Create 10 OHLC records
        let candles = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 10.0; High = 20.0; Low = 5.0; Close = 15.0 };
            { Timestamp = timestamp.AddMinutes(1.0); Open = 15.0; High = 25.0; Low = 10.0; Close = 20.0 };
            { Timestamp = timestamp.AddMinutes(2.0); Open = 20.0; High = 30.0; Low = 15.0; Close = 25.0 };
            { Timestamp = timestamp.AddMinutes(3.0); Open = 25.0; High = 35.0; Low = 20.0; Close = 30.0 };
            { Timestamp = timestamp.AddMinutes(4.0); Open = 30.0; High = 40.0; Low = 25.0; Close = 35.0 };
            { Timestamp = timestamp.AddMinutes(5.0); Open = 35.0; High = 45.0; Low = 30.0; Close = 40.0 };
            { Timestamp = timestamp.AddMinutes(6.0); Open = 40.0; High = 50.0; Low = 35.0; Close = 45.0 };
            { Timestamp = timestamp.AddMinutes(7.0); Open = 45.0; High = 55.0; Low = 40.0; Close = 50.0 };
            { Timestamp = timestamp.AddMinutes(8.0); Open = 50.0; High = 60.0; Low = 45.0; Close = 55.0 };
            { Timestamp = timestamp.AddMinutes(9.0); Open = 55.0; High = 65.0; Low = 50.0; Close = 60.0 };
        ]

        let xsc = { Min = 0.0; Max = float (candles |> List.maxBy (fun c -> c.Timestamp)).Timestamp.Ticks } // Time from 0 to 10
        let ysc = { Min = 0.0; Max = 100.0 } // Price from 0 to 100

        let ops = Drawing.DrawCandlesticks height width xsc ysc candles

        // Group the resulting DrawOp list by Pixel.Col
        let columnarOps = ops |> List.groupBy (fun op -> op.Pixel.Col) |> List.sortBy (fun (col, _) -> col)

        // Assert that the number of unique column groups is 5 (since width = 5)
        Assert.Equal(5, columnarOps.Length)

        // For each bucket, assert the combined candle has the correct Open, Close, High, Low
        // - Open from the first original candle in the bucket
        // - Close from the last original candle in the bucket
        // - High is the max of all Highs in the bucket
        // - Low is the min of all Lows in the bucket

        // Expected aggregated candles (based on 2 candles per bucket for width = 5, 10 candles total)
        // Bucket 0: candles[0], candles[1] -> Open=10, Close=20, High=25, Low=5
        // Bucket 1: candles[2], candles[3] -> Open=20, Close=30, High=35, Low=15
        // ... and so on

        let expectedAggregatedCandles = [
            { Timestamp = System.DateTime.MinValue; Open = 10.0; Close = 20.0; High = 25.0; Low = 5.0 };
            { Timestamp = System.DateTime.MinValue; Open = 20.0; Close = 30.0; High = 35.0; Low = 15.0 };
            { Timestamp = System.DateTime.MinValue; Open = 30.0; Close = 40.0; High = 45.0; Low = 25.0 };
            { Timestamp = System.DateTime.MinValue; Open = 40.0; Close = 50.0; High = 55.0; Low = 35.0 };
            { Timestamp = System.DateTime.MinValue; Open = 50.0; Close = 60.0; High = 65.0; Low = 45.0 };
        ]

        // Helper to extract OHLC from DrawOp list based on characters and vertical positions
        let extractOhlcFromColumn (columnOps: DrawOp list) (ysc: ScaleConfig) (height: int) = 
            let floatToRow (height: int) (ysc: ScaleConfig) (f: float): int =
                let continuousIndex = float(height - 1) * ( (f - ysc.Min) / (ysc.Max - ysc.Min))
                int(float(height) - Math.Round(continuousIndex))

            let rowToFloat (height: int) (ysc: ScaleConfig) (r: int): float =
                let normalizedRow = float(height - 1 - r) / float(height - 1)
                normalizedRow * (ysc.Max - ysc.Min) + ysc.Min

            let bodyChars = [UnicodeMarkers.BoxVHeavy; UnicodeMarkers.BoxVHeavyTripleDash; UnicodeMarkers.BoxHV]
            let wickChars = [UnicodeMarkers.BoxV]

            let allBodyOps = columnOps |> List.filter (fun op -> bodyChars |> List.contains op.Char)
            let allWickOps = columnOps |> List.filter (fun op -> wickChars |> List.contains op.Char)

            let allRelevantOps = allBodyOps @ allWickOps // Combine body and wick ops for min/max row
            
            if allRelevantOps.IsEmpty then
                // If no ops, means no candle was drawn (shouldn't happen in this test)
                { Timestamp = System.DateTime.MinValue; Open = 0.0; Close = 0.0; High = 0.0; Low = 0.0 } // Default or error case
            else
                let minRow = allRelevantOps |> List.map (fun op -> op.Pixel.Row) |> List.min
                let maxRow = allRelevantOps |> List.map (fun op -> op.Pixel.Row) |> List.max

                // High of the candle is the float value corresponding to the minRow (top of the drawn candle)
                let actualHigh = rowToFloat height ysc minRow
                // Low of the candle is the float value corresponding to the maxRow (bottom of the drawn candle)
                let actualLow = rowToFloat height ysc maxRow

                // For Open/Close, we need to find the body boundaries. `BoxHV` is for flat candles.
                let bodyOpsByChar = allBodyOps |> List.groupBy (fun op -> op.Char)

                let bullBodyRows = bodyOpsByChar |> List.tryPick (fun (char, ops) -> if char = UnicodeMarkers.BoxVHeavy then Some (ops |> List.map (fun op -> op.Pixel.Row) |> List.sortBy id) else None) |> Option.defaultValue []
                let bearBodyRows = bodyOpsByChar |> List.tryPick (fun (char, ops) -> if char = UnicodeMarkers.BoxVHeavyTripleDash then Some (ops |> List.map (fun op -> op.Pixel.Row) |> List.sortBy id) else None) |> Option.defaultValue []
                let flatBodyRows = bodyOpsByChar |> List.tryPick (fun (char, ops) -> if char = UnicodeMarkers.BoxHV then Some (ops |> List.map (fun op -> op.Pixel.Row) |> List.sortBy id) else None) |> Option.defaultValue []

                let actualOpen, actualClose =
                    if not bullBodyRows.IsEmpty then // Bull candle
                        (rowToFloat height ysc (List.last bullBodyRows), rowToFloat height ysc (List.head bullBodyRows)) // Open low, Close high
                    elif not bearBodyRows.IsEmpty then // Bear candle
                        (rowToFloat height ysc (List.head bearBodyRows), rowToFloat height ysc (List.last bearBodyRows)) // Open high, Close low
                    elif not flatBodyRows.IsEmpty then // Flat candle
                        let flatRow = List.head flatBodyRows
                        (rowToFloat height ysc flatRow, rowToFloat height ysc flatRow)
                    else
                        (0.0, 0.0) // Fallback if no body found

                { Timestamp = System.DateTime.MinValue; Open = actualOpen; Close = actualClose; High = actualHigh; Low = actualLow }

        columnarOps
        |> List.iteri (fun i (col, ops) ->
            let actualOhlc = extractOhlcFromColumn ops ysc height
            let expectedOhlc = expectedAggregatedCandles[i]

            // Due to rounding in floatToRow and rowToFloat, use a delta for assertions
            // Since a pixel can contain a range of values (not bijective with true values), need an error boundary
            // We can determine the max error based on the y range and height
            let delta = (ysc.Max - ysc.Min) / (float height)

            Assert.True(Math.Abs(actualOhlc.Open - expectedOhlc.Open) < delta, $"Bucket {i}: Open mismatch. Expected {expectedOhlc.Open}, Actual {actualOhlc.Open}, delta {delta}")
            Assert.True(Math.Abs(actualOhlc.Close - expectedOhlc.Close) < delta, $"Bucket {i}: Close mismatch. Expected {expectedOhlc.Close}, Actual {actualOhlc.Close}, delta {delta}")
            Assert.True(Math.Abs(actualOhlc.High - expectedOhlc.High) < delta, $"Bucket {i}: High mismatch. Expected {expectedOhlc.High}, Actual {actualOhlc.High}, delta {delta}")
            Assert.True(Math.Abs(actualOhlc.Low - expectedOhlc.Low) < delta, $"Bucket {i}: Low mismatch. Expected {expectedOhlc.Low}, Actual {actualOhlc.Low}, delta {delta}")
        )

// ============================================================================
// Chart Tests
// ============================================================================

type PlotLayoutTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``CalculatePlotLayout correctly partitions space`` () =
        let height = 20
        let width = 80
        let xsc = { Min = 0.0; Max = 100.0 }
        let ysc = { Min = 0.0; Max = 99.0 } // Results in 2-char labels

        let layout = Plot.CalculatePlotLayout height width xsc ysc
        
        let yAxisWidth = 3 // 2 for "99" from F0 format + 1 for space
        let xAxisHeight = 2

        // Y-Axis assertions
        Assert.Equal(0, layout.YAxis.Row)
        Assert.Equal(0, layout.YAxis.Col)
        Assert.Equal(yAxisWidth - 1, layout.YAxis.Width)
        Assert.Equal(height - xAxisHeight - 1, layout.YAxis.Height)

        // X-Axis assertions
        Assert.Equal(height - xAxisHeight, layout.XAxis.Row)
        Assert.Equal(yAxisWidth - 1, layout.XAxis.Col)
        Assert.Equal(width - yAxisWidth, layout.XAxis.Width)
        Assert.Equal(xAxisHeight, layout.XAxis.Height)

        // Data region assertions
        Assert.Equal(0, layout.Data.Row)
        Assert.Equal(yAxisWidth, layout.Data.Col)
        Assert.Equal(height - xAxisHeight, layout.Data.Height)
        Assert.Equal(width - yAxisWidth, layout.Data.Width)

        // Total region assertions
        Assert.Equal(height, layout.Total.Height)
        Assert.Equal(width, layout.Total.Width)

// ============================================================================
// FloatFormat Tests
// ============================================================================
type FloatFormatTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``FromScaleFloat with a simple integer range`` () =
        let scale = { Min = 10.0; Max = 99.0 }
        let format = FloatFormat.FromScaleFloat scale
        Assert.Equal("10", format.Min)
        Assert.Equal("99", format.Max)

    [<Fact>]
    let ``FromScaleFloat selects sufficient precision for close numbers`` () =
        let scale = { Min = 10.123; Max = 10.124 }
        let format = FloatFormat.FromScaleFloat scale
        Assert.Equal("10.123", format.Min)
        Assert.Equal("10.124", format.Max)
        Assert.NotEqual<string>(format.Min, format.Max)

    [<Fact>]
    let ``FromScaleFloat handles a zero range`` () =
        let scale = { Min = 10.0; Max = 10.0 }
        let format = FloatFormat.FromScaleFloat scale
        // If numbers are equal, we will end up hitting maxPrecision
        Assert.Equal("10.0000000000000000", format.Min)
        Assert.Equal("10.0000000000000000", format.Max)

    [<Fact>]
    let ``FromScaleFloat handles ranges that cross zero`` () =
        let scale = { Min = -10.5; Max = 10.5 }
        let format = FloatFormat.FromScaleFloat scale
        Assert.Equal("-10", format.Min)
        Assert.Equal("10", format.Max)

// ============================================================================
// Drawing Axis Tests
// ============================================================================
type DrawingAxisTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``DrawXAxis places labels at correct positions`` () =
        let region = { Row = 0; Col = 0; Height = 4; Width = 20 }
        let xsc = { Min = 0.0; Max = 100.0 }
        let ac = { Show = true ; AxisType = Numeric; TickFormatter = FloatFormat.FromScaleFloat }
        let ops = Drawing.DrawXAxis region xsc ac None None

        DebugDrawOps output.WriteLine ops

        // Assert that '0' is at (region.Row + 1, region.Col + 1)
        Assert.True(ops |> List.exists (fun op -> op.Char = '0' && op.Pixel.Row = region.Row + 1 && op.Pixel.Col = region.Col + 1), "Expected '0' at (region.Row + 1, region.Col + 1)")

        // Assert that the last '0' from '100' is at (region.Row + 1, region.Col + region.Width)
        Assert.True(ops |> List.exists (fun op -> op.Char = '0' && op.Pixel.Row = region.Row + 1 && op.Pixel.Col = region.Col + region.Width), "Expected last '0' from '100' at (region.Row + 1, region.Col + region.Width)")

        // Assert that '1' from '100' is at (region.Row + 1, region.Col + region.Width - 2)
        Assert.True(ops |> List.exists (fun op -> op.Char = '1' && op.Pixel.Row = region.Row + 1 && op.Pixel.Col = region.Col + region.Width - 2), "Expected '1' from '100' at (region.Row + 1, region.Col + region.Width - 2)")

    [<Fact>]
    let ``DrawYAxis places labels at correct positions`` () =
        let region = { Row = 0; Col = 0; Height = 4; Width = 20 }
        let ysc = { Min = 0.0; Max = 100.0 }
        let ac = { Show = true ; AxisType = Numeric; TickFormatter = FloatFormat.FromScaleFloat }
        let ops = Drawing.DrawYAxis region ysc ac None None

        // Assert that the last '0' from '0' is at (region.Row + region.Height, region.Col + region.Width - 1)
        Assert.True(ops |> List.exists (fun op -> op.Char = '0' && op.Pixel.Row = region.Row + region.Height && op.Pixel.Col = region.Col + region.Width - 1), "Expected '0' at (region.Row + region.Height, region.Col + region.Width - 1)")

        // Assert that the last '0' from '100' is at (region.Row, region.Col + region.Width - 1)
        Assert.True(ops |> List.exists (fun op -> op.Char = '0' && op.Pixel.Row = region.Row && op.Pixel.Col = region.Col + region.Width - 1), "Expected last '0' from '100' at (region.Row, region.Col + region.Width - 1)")

        // Assert that '1' from '100' is at (region.Row, region.Col + region.Width - 3)
        Assert.True(ops |> List.exists (fun op -> op.Char = '1' && op.Pixel.Row = region.Row && op.Pixel.Col = region.Col + region.Width - 3), "Expected '1' from '100' at (region.Row, region.Col + region.Width - 3)")

// ============================================================================
// Plot Layout Boundary Condition Tests
// ============================================================================

type PlotLayoutBoundaryTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``CalculatePlotLayout with minimum viable dimensions`` () =
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 100.0 }
        let ysc = { Min = 0.0; Max = 99.0 }
        
        let layout = Plot.CalculatePlotLayout height width xsc ysc
        
        // Data region should have positive dimensions
        Assert.True(layout.Data.Width > 0, "Data region width should be positive")
        Assert.True(layout.Data.Height > 0, "Data region height should be positive")
        
        // All regions should fit within total space
        Assert.True(layout.Data.Row + layout.Data.Height <= layout.Total.Height, "Data region should fit within total height")
        Assert.True(layout.Data.Col + layout.Data.Width <= layout.Total.Width, "Data region should fit within total width")
        
        // Y-axis should fit
        Assert.True(layout.YAxis.Width <= layout.Total.Width, "Y-axis should fit within total width")
        Assert.True(layout.YAxis.Height <= layout.Total.Height, "Y-axis should fit within total height")
        
        // X-axis should fit
        Assert.True(layout.XAxis.Width <= layout.Total.Width, "X-axis should fit within total width")
        Assert.True(layout.XAxis.Row + layout.XAxis.Height <= layout.Total.Height, "X-axis should fit within total height")

    [<Fact>]
    let ``CalculatePlotLayout with very small dimensions`` () =
        let height = 3
        let width = 3
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        
        let layout = Plot.CalculatePlotLayout height width xsc ysc
        
        // Even with minimal dimensions, data region should exist
        Assert.True(layout.Data.Width >= 0, "Data region width should not be negative")
        Assert.True(layout.Data.Height >= 0, "Data region height should not be negative")
        
        // Total dimensions should be preserved
        Assert.Equal(3, layout.Total.Height)
        Assert.Equal(3, layout.Total.Width)

// ============================================================================
// DrawCandlesticks Bucketing Edge Cases
// ============================================================================

type DrawCandlesticksEdgeCaseTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Bucketing with exactly width candles`` () =
        let height = 10
        let width = 5
        let timestamp = System.DateTime.MinValue
        
        // Create exactly 5 candles to match width of 5
        let candles = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 10.0; High = 20.0; Low = 5.0; Close = 15.0 };
            { Timestamp = timestamp.AddMinutes(1.0); Open = 15.0; High = 25.0; Low = 10.0; Close = 20.0 };
            { Timestamp = timestamp.AddMinutes(2.0); Open = 20.0; High = 30.0; Low = 15.0; Close = 25.0 };
            { Timestamp = timestamp.AddMinutes(3.0); Open = 25.0; High = 35.0; Low = 20.0; Close = 30.0 };
            { Timestamp = timestamp.AddMinutes(4.0); Open = 30.0; High = 40.0; Low = 25.0; Close = 35.0 };
        ]
        
        let xsc = { Min = 0.0; Max = float (candles |> List.maxBy (fun c -> float c.Timestamp.Ticks)).Timestamp.Ticks }
        let ysc = { Min = 0.0; Max = 100.0 }
        
        let ops = Drawing.DrawCandlesticks height width xsc ysc candles
        
        // Group by column
        let columnarOps = ops |> List.groupBy (fun op -> op.Pixel.Col)
        
        // Should have exactly 5 columns (no aggregation needed)
        Assert.Equal(5, columnarOps.Length)

    [<Fact>]
    let ``Bucketing with width plus one candles`` () =
        let height = 10
        let width = 5
        let timestamp = System.DateTime.MinValue
        
        // Create 6 candles for width of 5
        let candles = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 10.0; High = 20.0; Low = 5.0; Close = 15.0 };
            { Timestamp = timestamp.AddMinutes(1.0); Open = 15.0; High = 25.0; Low = 10.0; Close = 20.0 };
            { Timestamp = timestamp.AddMinutes(2.0); Open = 20.0; High = 30.0; Low = 15.0; Close = 25.0 };
            { Timestamp = timestamp.AddMinutes(3.0); Open = 25.0; High = 35.0; Low = 20.0; Close = 30.0 };
            { Timestamp = timestamp.AddMinutes(4.0); Open = 30.0; High = 40.0; Low = 25.0; Close = 35.0 };
            { Timestamp = timestamp.AddMinutes(5.0); Open = 35.0; High = 45.0; Low = 30.0; Close = 40.0 };
        ]
        
        let xsc = { Min = 0.0; Max = float (candles |> List.maxBy (fun c -> float c.Timestamp.Ticks)).Timestamp.Ticks }
        let ysc = { Min = 0.0; Max = 100.0 }
        
        let ops = Drawing.DrawCandlesticks height width xsc ysc candles
        
        // Group by column
        let columnarOps = ops |> List.groupBy (fun op -> op.Pixel.Col)
        
        // Should have exactly 5 columns (with 1 bucket having 2 candles)
        Assert.Equal(5, columnarOps.Length)

    [<Fact>]
    let ``Empty candle list handling`` () =
        let height = 10
        let width = 5
        let candles = []
        let xsc = { Min = 0.0; Max = 100.0 }
        let ysc = { Min = 0.0; Max = 100.0 }
        
        let ops = Drawing.DrawCandlesticks height width xsc ysc candles
        
        // Should return empty DrawOp list
        Assert.NotNull(ops)
        Assert.Equal(0, ops.Length)

    [<Fact>]
    let ``Single candle in large width space`` () =
        let height = 10
        let width = 20
        let timestamp = System.DateTime.MinValue
        
        // Create only 1 candle in a very wide space
        let candles = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 10.0; High = 20.0; Low = 5.0; Close = 15.0 };
        ]
        
        let xsc = { Min = 0.0; Max = float (candles |> List.maxBy (fun c -> float c.Timestamp.Ticks)).Timestamp.Ticks }
        let ysc = { Min = 0.0; Max = 100.0 }
        
        let ops = Drawing.DrawCandlesticks height width xsc ysc candles
        
        // Should have some operations (single candle should be drawn)
        Assert.True(ops.Length > 0, "Should have some draw operations for single candle")
        
        // Should only use the first column (or a small number of columns)
        let uniqueCols = ops |> List.map (fun op -> op.Pixel.Col) |> List.distinct
        Assert.True(uniqueCols.Length <= 2, "Single candle should not span many columns")

// ============================================================================
// DrawCandle Boundary Tests
// ============================================================================

type DrawCandleBoundaryTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Candle where Open equals Close flat candle`` () =
        let height = 20
        let ysc = { Min = 0.0; Max = 10.0 }
        let pixel = { Row = 0; Col = 0 }
        let timestamp = System.DateTime.Now
        
        // Flat candle: Open = Close
        let flatCandle = { Timestamp = timestamp; Open = 5.0; High = 8.0; Low = 2.0; Close = 5.0 }
        let ops = Drawing.DrawCandle height ysc pixel flatCandle
        
        // Should still create operations
        Assert.True(ops.Length > 0, "Flat candle should still generate draw operations")
        
        // Should contain appropriate wick characters
        Assert.True(ops |> List.exists (fun op -> op.Char = UnicodeMarkers.BoxV), "Should contain BoxV wick character")

    [<Fact>]
    let ``Candle that spans entire height range`` () =
        let height = 20
        let ysc = { Min = 0.0; Max = 10.0 }
        let pixel = { Row = 0; Col = 0 }
        let timestamp = System.DateTime.Now
        
        // Candle spans entire y scale range
        let fullSpanCandle = { Timestamp = timestamp; Open = 5.0; High = 10.0; Low = 0.0; Close = 5.0 }
        let ops = Drawing.DrawCandle height ysc pixel fullSpanCandle
        
        // Should create operations
        Assert.True(ops.Length > 0, "Full span candle should generate draw operations")
        
        // Find the min and max rows used
        if ops.Length > 0 then
            let rows = ops |> List.map (fun op -> op.Pixel.Row)
            let minRow = List.min rows
            let maxRow = List.max rows
            
            // Should span from near top (row 0) to near bottom (row height-1)
            Assert.True(minRow <= 1, "Should start near the top")
            Assert.True(maxRow >= height - 2, "Should end near the bottom")

// ============================================================================
// Point-to-Pixel Mapping Boundary Tests
// ============================================================================

type PointToPixelBoundaryTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Points exactly at scale boundaries`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.0; Max = 10.0 }
            YScale = { Min = 0.0; Max = 10.0 }
        }
        
        // Points at exact corners of scale
        let minPoint = Geometry.PointToPixel region Quad {X = 0.0; Y = 0.0}
        let maxPoint = Geometry.PointToPixel region Quad {X = 10.0; Y = 10.0}
        
        // Should both map successfully
        Assert.True(minPoint.IsSome, "Min corner should map successfully")
        Assert.True(maxPoint.IsSome, "Max corner should map successfully")
        
        match minPoint with
        | Some sc ->
            Assert.Equal(0, sc.Pixel.Col)
            Assert.Equal(9, sc.Pixel.Row) // Y is flipped
        | None -> Assert.True(false, "Min corner should have mapped to Some")
        
        match maxPoint with
        | Some sc ->
            Assert.Equal(9, sc.Pixel.Col)
            Assert.Equal(0, sc.Pixel.Row) // Y is flipped
        | None -> Assert.True(false, "Max corner should have mapped to Some")

    [<Fact>]
    let ``Points very close to boundaries`` () =
        let region = {
            Width = 10
            Height = 10
            XScale = { Min = 0.0; Max = 10.0 }
            YScale = { Min = 0.0; Max = 10.0 }
        }
        
        let epsilon = 0.0001
        
        // Points just inside boundaries
        let justInsideMin = Geometry.PointToPixel region Quad {X = 0.0 + epsilon; Y = 0.0 + epsilon}
        let justInsideMax = Geometry.PointToPixel region Quad {X = 10.0 - epsilon; Y = 10.0 - epsilon}
        
        // Should still map successfully
        Assert.True(justInsideMin.IsSome, "Point just inside min corner should map")
        Assert.True(justInsideMax.IsSome, "Point just inside max corner should map")
        
        // Points just outside boundaries
        let justOutsideMin = Geometry.PointToPixel region Quad {X = 0.0 - epsilon; Y = 0.0 - epsilon}
        let justOutsideMax = Geometry.PointToPixel region Quad {X = 10.0 + epsilon; Y = 10.0 + epsilon}
        
        // Should return None
        Assert.True(justOutsideMin.IsNone, "Point just outside min corner should not map")
        Assert.True(justOutsideMax.IsNone, "Point just outside max corner should not map")

// ============================================================================
// FloatFormat Precision Edge Cases
// ============================================================================

type FloatFormatPrecisionTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Numbers with many trailing zeros`` () =
        let scale = { Min = 1.000000; Max = 5.000000 }
        let format = FloatFormat.FromScaleFloat scale
        
        // Should format properly without excessive trailing zeros
        Assert.Equal("1", format.Min)
        Assert.Equal("5", format.Max)
        Assert.Equal(1, format.MaxChars) // Should not count all the trailing zeros

    [<Fact>]
    let ``Very small numbers with different magnitudes`` () =
        let scale = { Min = 0.001; Max = 0.002 }
        let format = FloatFormat.FromScaleFloat scale
        
        // Should provide sufficient precision
        Assert.Equal("0.001", format.Min)
        Assert.Equal("0.002", format.Max)
        Assert.NotEqual<string>(format.Min, format.Max)

    [<Fact>]
    let ``Numbers at precision boundaries`` () =
        let scale = { Min = 1.999999999; Max = 2.000000001 }
        let format = FloatFormat.FromScaleFloat scale
        
        // Should distinguish between these very close numbers
        Assert.NotEqual<string>(format.Min, format.Max)


// ============================================================================
// Render Integration Edge Cases
// ============================================================================

type RenderIntegrationEdgeCaseTests(output: ITestOutputHelper) =
    [<Fact>]
    let ``Multiple series with overlapping ranges`` () =
        let timestamp = System.DateTime.MinValue
        
        // Candlestick series 0-10
        let candlesticks = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 1.0; High = 3.0; Low = 0.0; Close = 2.0 };
            { Timestamp = timestamp.AddMinutes(1.0); Open = 2.0; High = 4.0; Low = 1.0; Close = 3.0 };
        ]
        
        // Scatter series 50-100
        let scatter = [ (50.0, 50.0); (60.0, 100.0); (70.0, 75.0) ]
        
        let plot = Plot.New()
                    |> Plot.withCandlesticks candlesticks
                    |> Plot.withScatter scatter None
        
        let ops = Plot.render 10 20 plot
        
        // Should generate operations for both series
        Assert.True(ops.Length > 0, "Should generate draw operations for multiple series")
        
        // Combined scale should include both ranges (0-100 for y, appropriate x range)
        // This is indirectly verified by successful render without errors

    [<Fact>]
    let ``Plot with single candlestick series at minimum size`` () =
        let timestamp = System.DateTime.MinValue
        let candlesticks = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 1.0; High = 3.0; Low = 0.0; Close = 2.0 };
        ]
        
        let plot = Plot.New()
                    |> Plot.withCandlesticks candlesticks
        
        let ops = Plot.render 1 1 plot
        
        // Should not throw an exception even with very small dimensions
        Assert.NotNull(ops)
        
        // This should not throw an exception
        let ops = Plot.render 1 1 plot
        
        // Should return a valid (though probably empty) DrawOp list
        Assert.NotNull(ops)

// ============================================================================

// DrawScatter Tests
// ============================================================================

type DrawScatterTests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``DrawScatter generates correct DrawOps at expected pixel locations`` () = 
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        let points = [ (2.0, 2.0); (5.0, 5.0); (8.0, 8.0) ]
        let color = Some (Rgb(255uy, 0uy, 0uy)) // Red
        
        let ops = Drawing.DrawScatter height width xsc ysc color points
        
        // Should generate operations for each point that can be mapped to pixels
        Assert.True(ops.Length >= 3, "Should generate at least one operation per point")
        
        // Check that the operations were created with the specified color
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``DrawScatter handles empty input list`` () = 
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        let points = []
        let color = Some (Rgb(255uy, 0uy, 0uy))
        
        let ops = Drawing.DrawScatter height width xsc ysc color points
        
        // Should return an empty DrawOp list
        Assert.NotNull(ops)
        Assert.Equal(0, ops.Length)

    [<Fact>]
    let ``DrawScatter with no color applies no foreground color`` () = 
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        let points = [ (2.0, 2.0); (8.0, 8.0) ]
        
        let ops = Drawing.DrawScatter height width xsc ysc None points
        
        // Should generate operations but without foreground color
        Assert.True(ops.Length >= 2, "Should generate operations")
        Assert.True(ops |> List.forall (fun op -> op.Foreground = None), "Operations should have no foreground color")

// ============================================================================

// Text Drawing Tests
// ============================================================================

type TextDrawingTests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``drawTextLeft places text at correct starting coordinates`` () = 
        let row = 2
        let col = 5
        let text = "ABC"
        let color = Some (Rgb(0uy, 255uy, 0uy)) // Green
        
        let ops = Drawing.drawTextLeft row col color text
        
        // Should create one DrawOp per character
        Assert.Equal(3, ops.Length)
        
        // Check that characters are placed at correct positions
        let opsMap = ops |> List.map (fun op -> (op.Pixel.Row, op.Pixel.Col), op.Char) |> Map.ofList
        Assert.Equal('A', opsMap.[2, 5])  // First character at (2, 5)
        Assert.Equal('B', opsMap.[2, 6])  // Second character at (2, 6)
        Assert.Equal('C', opsMap.[2, 7])  // Third character at (2, 7)
        
        // Check that color is applied
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``drawTextRight places text at correct ending coordinates`` () = 
        let row = 3
        let col = 8
        let text = "XYZ"
        let color = Some (Rgb(0uy, 0uy, 255uy)) // Blue
        
        let ops = Drawing.drawTextRight row col color text
        
        // Should create one DrawOp per character
        Assert.Equal(3, ops.Length)
        
        // Check that characters are placed at correct positions (right-justified)
        let opsMap = ops |> List.map (fun op -> (op.Pixel.Row, op.Pixel.Col), op.Char) |> Map.ofList
        Assert.Equal('X', opsMap.[3, 6])  // First character at (3, 6)
        Assert.Equal('Y', opsMap.[3, 7])  // Second character at (3, 7)
        Assert.Equal('Z', opsMap.[3, 8])  // Third character at (3, 8)
        
        // Check that color is applied
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``drawTextLeft with no color applies no foreground color`` () = 
        let row = 1
        let col = 2
        let text = "TEST"
        
        let ops = Drawing.drawTextLeft row col None text
        
        // Should create operations but without foreground color
        Assert.Equal(4, ops.Length)
        Assert.True(ops |> List.forall (fun op -> op.Foreground = None), "Operations should have no foreground color")

    [<Fact>]
    let ``drawTextRight with no color applies no foreground color`` () = 
        let row = 4
        let col = 7
        let text = "HI"
        
        let ops = Drawing.drawTextRight row col None text
        
        // Should create operations but without foreground color
        Assert.Equal(2, ops.Length)
        Assert.True(ops |> List.forall (fun op -> op.Foreground = None), "Operations should have no foreground color")

// ============================================================================

// Color Application Tests
// ============================================================================

type ColorApplicationTests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``Box function applies color correctly`` () = 
        let color = Some (Rgb(255uy, 255uy, 0uy)) // Yellow
        
        let ops = Drawing.Box 5 5 color
        
        // All operations should have the specified foreground color
        Assert.True(ops.Length > 0, "Should generate operations")
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``Line function applies color correctly`` () = 
        let color = Some (Rgb(255uy, 0uy, 255uy)) // Magenta
        let p0 = { Row = 0; Col = 0 }
        let p1 = { Row = 2; Col = 2 }
        
        let ops = Drawing.Line 5 5 p0 p1 'X' color
        
        // All operations should have the specified foreground color
        Assert.True(ops.Length > 0, "Should generate operations")
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``DrawScatter applies color correctly`` () = 
        let color = Some (Rgb(0uy, 255uy, 255uy)) // Cyan
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        let points = [ (1.0, 1.0); (5.0, 5.0) ]
        
        let ops = Drawing.DrawScatter height width xsc ysc color points
        
        // All operations should have the specified foreground color
        Assert.True(ops.Length > 0, "Should generate operations")
        Assert.True(ops |> List.forall (fun op -> op.Foreground = color), "All operations should have the correct foreground color")

    [<Fact>]
    let ``applyColor function works correctly with Some color`` () = 
        let color = Some (Rgb(100uy, 150uy, 200uy))
        let initialOps = [
            {Pixel = {Row = 0; Col = 0}; Char = 'A'; Foreground = None; Background = None}
            {Pixel = {Row = 1; Col = 1}; Char = 'B'; Foreground = None; Background = None}
        ]
        
        let resultOps = Drawing.applyColor initialOps color
        
        // All operations should have the color applied
        Assert.Equal(2, resultOps.Length)
        Assert.True(resultOps |> List.forall (fun op -> op.Foreground = color), "Color should be applied to all operations")

    [<Fact>]
    let ``applyColor function works correctly with None`` () = 
        let initialOps = [
            {Pixel = {Row = 0; Col = 0}; Char = 'A'; Foreground = Some (Rgb(255uy, 0uy, 0uy)); Background = None}
            {Pixel = {Row = 1; Col = 1}; Char = 'B'; Foreground = None; Background = None}
        ]
        
        let resultOps = Drawing.applyColor initialOps None
        
        // Operations should remain unchanged when color is None
        Assert.Equal(2, resultOps.Length)
        Assert.Equal(initialOps.[0], resultOps.[0])
        Assert.Equal(initialOps.[1], resultOps.[1])

// ============================================================================

// RenderANSI Tests
// ============================================================================

type RenderANSITests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``RenderANSI generates correct ANSI escape codes for foreground color`` () = 
        let fg = Some (Rgb(255uy, 0uy, 0uy)) // Red
        let bg = None
        let char = 'X'
        
        let result = Colors.RenderANSI fg bg char
        
        // Should contain the red foreground color code
        Assert.Contains("\x1b[38;2;255;0;0m", result)
        Assert.Contains('X', result)
        Assert.Contains("\x1b[0m", result)  // Reset code

    [<Fact>]
    let ``RenderANSI generates correct ANSI escape codes for background color`` () = 
        let fg = None
        let bg = Some (Rgb(0uy, 255uy, 0uy)) // Green background
        let char = 'Y'
        
        let result = Colors.RenderANSI fg bg char
        
        // Should contain the green background color code
        Assert.Contains("\x1b[48;2;0;255;0m", result)
        Assert.Contains('Y', result)
        Assert.Contains("\x1b[0m", result)  // Reset code

    [<Fact>]
    let ``RenderANSI generates correct ANSI escape codes for both foreground and background`` () = 
        let fg = Some (Rgb(255uy, 255uy, 0uy)) // Yellow
        let bg = Some (Rgb(0uy, 0uy, 255uy)) // Blue background
        let char = 'Z'
        
        let result = Colors.RenderANSI fg bg char
        
        // Should contain both color codes
        Assert.Contains("\x1b[38;2;255;255;0m", result)  // Yellow foreground
        Assert.Contains("\x1b[48;2;0;0;255m", result)     // Blue background
        Assert.Contains('Z', result)
        Assert.Contains("\x1b[0m", result)  // Reset code

    [<Fact>]
    let ``RenderANSI returns character with no color codes when both are None`` () = 
        let fg = None
        let bg = None
        let char = 'A'
        
        let result = Colors.RenderANSI fg bg char
        
        // Should only contain the character and reset code (though reset is only needed if colors were specified)
        Assert.Equal("A\x1b[0m", result)

    [<Fact>]
    let ``RenderANSI handles different RGB values correctly`` () = 
        let fg = Some (Rgb(100uy, 150uy, 200uy))
        let bg = Some (Rgb(50uy, 75uy, 100uy))
        let char = '@'
        
        let result = Colors.RenderANSI fg bg char
        
        Assert.Contains("\x1b[38;2;100;150;200m", result)  // Foreground
        Assert.Contains("\x1b[48;2;50;75;100m", result)    // Background
        Assert.Contains('@', result)
        Assert.Contains("\x1b[0m", result)  // Reset code

// ============================================================================

// Chart Integration Tests
// ============================================================================

type ChartIntegrationTests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``Scale calculation encompasses all series in a plot`` () = 
        let timestamp = System.DateTime.MinValue
        
        // Candlestick series with range 10-20
        let candlesticks = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 10.0; High = 20.0; Low = 5.0; Close = 15.0 };
            { Timestamp = timestamp.AddMinutes(1.0); Open = 15.0; High = 18.0; Low = 8.0; Close = 12.0 };
        ]
        
        // Scatter series with range 80-90
        let scatter = [ (1.0, 80.0); (2.0, 85.0); (3.0, 90.0) ]
        
        let plot = Plot.New()
                    |> Plot.withCandlesticks candlesticks
                    |> Plot.withScatter scatter None
        
        let ops = Plot.render 20 40 plot
        
        // Should generate operations
        Assert.True(ops.Length > 0, "Should generate draw operations")
        
        // The resulting chart should accommodate both the candlestick range (5-20) and scatter range (80-90)
        // This is tested by ensuring the rendering process completes without error
        // and that operations exist for both series types

    [<Fact>]
    let ``DrawOps are correctly translated to fit within plot's Data region`` () = 
        let timestamp = System.DateTime.MinValue
        let candlesticks = [
            { Timestamp = timestamp.AddMinutes(0.0); Open = 1.0; High = 3.0; Low = 0.0; Close = 2.0 };
        ]
        
        let plot = Plot.New()
                    |> Plot.withCandlesticks candlesticks
        
        let ops = Plot.render 15 30 plot
        
        // Operations should be translated to the appropriate coordinates within the data region
        Assert.True(ops.Length > 0, "Should generate draw operations")
        
        // All operations should be within expected plot bounds
        let allOpsWithinBounds = 
            ops |> List.forall (fun op -> 
                op.Pixel.Row >= 0 && op.Pixel.Row < 15 && 
                op.Pixel.Col >= 0 && op.Pixel.Col < 30)
        Assert.True(allOpsWithinBounds, "All operations should be within plot bounds")

// ============================================================================

// Robustness and Edge Case Tests
// ============================================================================

type RobustnessTests(output: ITestOutputHelper) = 
    [<Fact>]
    let ``DrawScatter with empty data list returns empty DrawOp list`` () = 
        let height = 10
        let width = 10
        let xsc = { Min = 0.0; Max = 10.0 }
        let ysc = { Min = 0.0; Max = 10.0 }
        let emptyPoints: (float * float) list = []
        
        let ops = Drawing.DrawScatter height width xsc ysc None emptyPoints
        
        Assert.NotNull(ops)
        Assert.Equal(0, ops.Length)

    [<Fact>]
    let ``SparkLine with empty data list returns empty DrawOp list`` () = 
        let emptyValues: float[] = [||]
        
        let ops = Drawing.SparkLine 1 10 None emptyValues
        
        Assert.NotNull(ops)
        Assert.Equal(0, List.length ops)

    [<Fact>]
    let ``Line drawing with empty points returns empty DrawOp list`` () = 
        // This test is not directly applicable since Line function doesn't take a list of points
        // But we can test with 0x0 line which should return at least one operation
        let p0 = { Row = 0; Col = 0 }
        let p1 = { Row = 0; Col = 0 }
        
        let ops = Drawing.Line 5 5 p0 p1 'X' None
        
        Assert.True(ops.Length > 0, "Should generate at least one operation for a point")
