module Tests

open System
open Xunit
open Xunit.Abstractions
open libtplot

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
                Assert.Equal(' ', cvs.[row, col])

    [<Fact>]
    let ``Canvas.SetCell sets character at correct position`` () =
        let cvs = 
            Canvas.New 10 10
            |> Canvas.SetCell {Row = 5; Col = 3} 'X'
        Assert.Equal('X', cvs.[5, 3])

    [<Fact>]
    let ``Canvas.Blit copies source to destination`` () =
        let src =
            Canvas.New 2 2
            |> Canvas.SetCell {Row = 0; Col = 0} 'A'
            |> Canvas.SetCell {Row = 0; Col = 1} 'B'
            |> Canvas.SetCell {Row = 1; Col = 0} 'C'
            |> Canvas.SetCell {Row = 1; Col = 1} 'D'
        
        let dest = 
            Canvas.New 5 5
            |> Canvas.Blit src {Row = 1; Col = 2}
        
        Assert.Equal('A', dest.[1, 2])
        Assert.Equal('B', dest.[1, 3])
        Assert.Equal('C', dest.[2, 2])
        Assert.Equal('D', dest.[2, 3])

    [<Fact>]
    let ``Canvas.Blit handles partial overlap at boundaries`` () =
        let src = 
            Canvas.New 3 3
            |> Canvas.SetCell {Row = 0; Col = 0} 'X'
        
        let dest = 
            Canvas.New 5 5
            |> Canvas.Blit src {Row = 4; Col = 4} // only 1x1 should fit
        
        Assert.Equal('X', dest.[4, 4])

    [<Fact>]
    let ``Canvas.SetSubCells with single Quad subcell`` () =
        let subCells = [
            { Pixel = {Col = 2; Row = 2}; SubX = 0; SubY = 0 } // top-left of quad
        ]
        let cvs = 
            Canvas.New 5 5
            |> Canvas.SetSubCells subCells Quad
        Assert.NotEqual(' ', cvs.[2, 2])

    [<Fact>]
    let ``Canvas.SetSubCells with multiple overlapping Quad subcells`` () =
        let subCells = [
            { Pixel = {Col = 2; Row = 2}; SubX = 0; SubY = 0 } // top-left
            { Pixel = {Col = 2; Row = 2}; SubX = 1; SubY = 1 } // bottom-right
        ]
        let cvs =
            Canvas.New 5 5
            |> Canvas.SetSubCells subCells Quad
        // Should create a diagonal pattern (▚)
        Assert.Equal('▚', cvs.[2, 2])

    [<Fact>]
    let ``Canvas.SetSubCells with Braille creates valid character`` () =
        let subCells = [
            { Pixel = {Col = 1; Row = 1}; SubX = 0; SubY = 0 }
            { Pixel = {Col = 1; Row = 1}; SubX = 1; SubY = 0 }
        ]
        let cvs = 
            Canvas.New 5 5
            |> Canvas.SetSubCells subCells Braille
        // Should be a braille character (not space)
        Assert.NotEqual(' ', cvs.[1, 1])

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
        let ops = Drawing.Box 5 5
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
        let ops = Drawing.Box 5 5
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
        let ops = Drawing.Line 10 10 {Row = 0; Col = 0} {Row = 5; Col = 5} 'X'
        let opsMap =
            ops
            |> List.map (fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
        Assert.Equal('X', opsMap.[0, 0])
        Assert.Equal('X', opsMap.[5, 5])

    [<Fact>]
    let ``Drawing.SparkLine creates correct characters`` () =
        let values = [| 1.; 2.; 3.; 4.; 5. |]
        let ops = Drawing.SparkLine values 5
        let opsMap =
            ops
            |> List.map(fun o -> (o.Pixel.Row, o.Pixel.Col), o.Char)
            |> Map.ofList
        let chars = [| '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]
        for col in 0 .. 4 do
            Assert.Contains(opsMap.[0,col], chars)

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
        
        let yAxisWidth = 6 // 5 for "1E+02" from G1 format + 1 for space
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
