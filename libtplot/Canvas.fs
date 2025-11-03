namespace libtplot

open System;

type Cell = {
    Char: char
    Foreground: Color option
    Background: Color option
}
type Canvas = Cell[,]

[<RequireQualifiedAccess>]
module Canvas =
    let New (height: int) (width: int): Canvas =
        Array2D.create height width {Char = ' '; Foreground = None; Background = None}

    let Paint (cvs: Canvas) (ops: DrawOp list) =
        // TODO: benchmark against mutable SetCell
        let SetCell (op: DrawOp) (cvs: Canvas): Canvas =
            let cvs' =  Array2D.copy cvs
            let current = cvs'[op.Pixel.Row,op.Pixel.Col]
            // TODO: we may need to be fancy with drawOps in the future
            // E.g. two different braille characters that can be combined? How do the colours combine?
            // E.g. if we set a background line, we need to make sure we don't overwrite the foreground chars.
            cvs'[op.Pixel.Row,op.Pixel.Col] <- {Char = op.Char; Foreground = op.Foreground; Background = op.Background}
            cvs'

        ops
        |> List.fold (fun canvas op ->
            SetCell op canvas
        ) cvs

    let TranslateDrawOps (rows: int) (cols: int) (drawOps: DrawOp list): DrawOp list =
        drawOps
        |> List.map(fun op ->
            let translatedPixel = {op.Pixel with Row = op.Pixel.Row + rows; Col = op.Pixel.Col + cols}
            { op with Pixel = translatedPixel }
        )

    let Render (cvs: Canvas) =
        Console.WriteLine " 01234567890123456789"
        for row in 0 .. Array2D.length1 cvs - 1 do
            Console.Write $"{row % 10}"
            for col in 0 .. Array2D.length2 cvs - 1 do
                let cell = cvs[row,col]
                Console.Write (Colors.RenderANSI cell.Foreground cell.Background cell.Char)
            Console.Write "\n"
        Console.WriteLine " 01234567890123456789"
        ()

    let DrawSubCells (cs: SubCell list) (res: Resolution): DrawOp list =
        // Tricky part here is that we need to group the subcells by cell, and then use some
        // bit bashing to find the correct unicode character that corresponds to the sum of the subcells
        cs
        |> List.groupBy (fun sc -> (sc.Pixel.Row, sc.Pixel.Col))
        |> List.map (fun ((row, col), cells) ->
            // Build bit mask from all cells at this position
            let mask = 
                cells
                |> List.fold (fun acc cell ->
                    let bitPos = Resolution.getBitIndex res cell.SubX cell.SubY
                    acc ||| (1 <<< bitPos)
                ) 0
            
            // Get the character and set it
            let c = Resolution.getCharacter res mask
            {Pixel = {Row = row; Col = col}; Char = c; Foreground = None; Background = None}
        )
